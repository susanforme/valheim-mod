using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace Common;

public class ItemBatchLoader
{
	internal static List<ItemDefinition> resourceDefinitions = new List<ItemDefinition>();

	internal static AssetBundle Assets;

	internal static Dictionary<string, string> AddedItems = new Dictionary<string, string>();

	internal static List<string> ArcheryAmmoToAdd = new List<string>();

	public static string PrefabPathFormat = "Assets/Custom/Weapons/{0}/{1}.prefab";

	public static string IconPathFormat = "Assets/Custom/Icons/{0}.png";

	public static bool FixReferences = true;

	private static readonly List<KeyValuePair<string, Action<ItemDrop.ItemData>>> pendingWorldUpdates = new List<KeyValuePair<string, Action<ItemDrop.ItemData>>>();

	private static bool worldUpdateScheduled = false;

	internal static readonly AcceptableValueList<string> allowedModifiers = new AcceptableValueList<string>(HitData.DamageModifier.Normal.ToString(), HitData.DamageModifier.VeryWeak.ToString(), HitData.DamageModifier.Weak.ToString(), HitData.DamageModifier.Resistant.ToString(), HitData.DamageModifier.VeryResistant.ToString(), HitData.DamageModifier.Immune.ToString());

	public bool AddDefinition(ItemDefinition itemdef)
	{
		resourceDefinitions.Add(itemdef);
		return true;
	}

	public bool BatchSetup(AssetBundle assetBundle = null, bool reverse_order = true)
	{
		Assets = assetBundle ?? ModContext.AssetBundle;
		if (Assets == null)
		{
			ModLogger.LogError("No asset bundle available; items will not be registered.");
			return false;
		}
		if (reverse_order)
		{
			resourceDefinitions.Reverse();
		}
		ModContext.SaveOnSet(enabled: false);
		WireConfigDefs();
		bool flag = Utils.IsServer();
		BatchAddItems();
		if (!flag)
		{
			SetupOnChange();
			ItemManager.OnItemsRegistered += AddAmmoItemsToArcheryTarget;
			ItemManager.OnItemsRegistered += ReapplyAllRecipeConfig;
			SynchronizationManager.OnConfigurationSynchronized += OnModConfigsChanged;
		}
		ModContext.SaveOnSet(enabled: true);
		return true;
	}

	private static bool WireConfigDefs()
	{
		foreach (ItemDefinition resourceDefinition in resourceDefinitions)
		{
			if (resourceDefinition.Recipe == null)
			{
				resourceDefinition.Recipe = new RecipeDefinition();
			}
			if (resourceDefinition.Recipe.RecipeItems == null)
			{
				ModLogger.LogError("Item definition '" + resourceDefinition.Name + "' has no recipe items; it will be registered without a crafting recipe.");
				resourceDefinition.Recipe.RecipeItems = new List<RecipeIngredient>();
			}
			resourceDefinition.DisplayName = string.Join("", resourceDefinition.Name.Split((string[])null, StringSplitOptions.RemoveEmptyEntries));
			AddedItems.Add(resourceDefinition.DisplayName, resourceDefinition.Prefab);
			string category = $"{resourceDefinition.Category} - {resourceDefinition.Name}";
			resourceDefinition.CraftableCfg = ConfigBinder.BindServerConfig(category, resourceDefinition.DisplayName + "-craftable", resourceDefinition.Craftable, "Enable/Disable the crafting recipe for " + resourceDefinition.Name + ".");
			resourceDefinition.StationLVLCfg = ConfigBinder.BindServerConfig(category, resourceDefinition.DisplayName + "-stationRequiredLevel", resourceDefinition.ReqStationlevel, "Sets the required minimum crafting station level to craft " + resourceDefinition.Name, advanced: true, 1, 10);
			resourceDefinition.CraftAmountCfg = ConfigBinder.BindServerConfig(category, resourceDefinition.DisplayName + "-craftAmount", resourceDefinition.CraftAmount, "Sets the amount of " + resourceDefinition.Name + " crafted per recipe.", advanced: true, 1, 50);
			resourceDefinition.CraftedAtCfg = ConfigBinder.BindServerConfig(category, resourceDefinition.DisplayName + "-craftedAt", resourceDefinition.CraftedAt, "Sets the crafting station for " + resourceDefinition.Name + ".");
			foreach (KeyValuePair<ItemStat, ItemStatConfig> modifableStat in resourceDefinition.ModifableStats)
			{
				if (modifableStat.Value.Configurable)
				{
					if (modifableStat.Value.IsInt)
					{
						modifableStat.Value.CfgInt = ConfigBinder.BindServerConfig(category, $"{resourceDefinition.DisplayName}-{modifableStat.Key}", (int)modifableStat.Value.Default_value, $"Value for {modifableStat.Key} on {resourceDefinition.Name}", advanced: true, (int)modifableStat.Value.Min, (int)modifableStat.Value.Max);
					}
					else
					{
						modifableStat.Value.Cfg = ConfigBinder.BindServerConfig(category, $"{resourceDefinition.DisplayName}-{modifableStat.Key}", modifableStat.Value.Default_value, $"Value for {modifableStat.Key} on {resourceDefinition.Name}", advanced: true, modifableStat.Value.Min, modifableStat.Value.Max);
					}
				}
			}
			if (resourceDefinition.DamageMods != null)
			{
				foreach (KeyValuePair<HitData.DamageType, HitCustomDamageMod> damageMod in resourceDefinition.DamageMods)
				{
					damageMod.Value.DmgModCfg = ConfigBinder.BindServerConfig(category, $"{resourceDefinition.DisplayName}-{damageMod.Key}-DamageModifier", damageMod.Value.DamageModifier.ToString(), $"Damage modifier for {damageMod.Key} on {resourceDefinition.Name}", allowedModifiers, advanced: true);
				}
			}
			resourceDefinition.Recipe.RecipeConfig = ConfigBinder.BindServerConfig(category, resourceDefinition.DisplayName + "-recipe", BuildStringRecipeFromItemDef(resourceDefinition), "Recipe for " + resourceDefinition.Name + ". Should be in the format of Prefab,Amount,AmountPerLevel|Prefab,Amount,AmountPerLevel eg: Wood,12,2|Stone,2,0");
			if (!ValidateRecipeConfig(resourceDefinition))
			{
				BuildRecipeReqsFromDefault(resourceDefinition);
			}
			ItemConfigDrawer.Attach(resourceDefinition);
		}
		return true;
	}

	private bool SetupOnChange()
	{
		foreach (ItemDefinition resourceDefinition in resourceDefinitions)
		{
			ItemDefinition itemdef = resourceDefinition;
			itemdef.CraftableCfg.SettingChanged += (object _, EventArgs __) =>
			{
				ConfigChangeDebouncer.Schedule(itemdef.CraftableCfg, () =>
				{
					EnableDisableItemInDB(itemdef, itemdef.CraftableCfg.Value);
				});
			};
			itemdef.StationLVLCfg.SettingChanged += (object _, EventArgs __) =>
			{
				ConfigChangeDebouncer.Schedule(itemdef.StationLVLCfg, () =>
				{
					ModifyItemRecipeLevel(itemdef, itemdef.StationLVLCfg.Value);
				});
			};
			itemdef.CraftedAtCfg.SettingChanged += (object _, EventArgs __) =>
			{
				ConfigChangeDebouncer.Schedule(itemdef.CraftedAtCfg, () =>
				{
					ModifyItemRecipeCraftedAt(itemdef);
				});
			};
			itemdef.CraftAmountCfg.SettingChanged += (object _, EventArgs __) =>
			{
				ConfigChangeDebouncer.Schedule(itemdef.CraftAmountCfg, () =>
				{
					ModifyItemRecipeCraftAmount(itemdef, itemdef.CraftAmountCfg.Value);
				});
			};
			foreach (KeyValuePair<ItemStat, ItemStatConfig> modifableStat in itemdef.ModifableStats)
			{
				KeyValuePair<ItemStat, ItemStatConfig> stat = modifableStat;
				object statKey;
				if (stat.Value.Configurable)
				{
					statKey = (stat.Value.IsInt ? ((ConfigEntryBase)stat.Value.CfgInt) : ((ConfigEntryBase)stat.Value.Cfg));
					if (stat.Value.IsInt)
					{
						stat.Value.CfgInt.SettingChanged += UpdateFromConfig;
					}
					else
					{
						stat.Value.Cfg.SettingChanged += UpdateFromConfig;
					}
				}
				void UpdateFromConfig(object sender, EventArgs args)
				{
					ConfigChangeDebouncer.Schedule(statKey, () =>
					{
						if (!(ZNet.instance == null) && ZNet.instance.enabled)
						{
							stat.Value.Default_value = (stat.Value.IsInt ? ((float)stat.Value.CfgInt.Value) : stat.Value.Cfg.Value);
							UpdateItemInPlayerInventory(itemdef.Prefab, (ItemDrop.ItemData item) =>
							{
								ItemDataConfigModifier(stat.Key, stat.Value.Default_value, item);
							});
							EnqueueWorldUpdate(itemdef.Prefab, (ItemDrop.ItemData item) =>
							{
								ItemDataConfigModifier(stat.Key, stat.Value.Default_value, item);
							});
						}
					});
				}
			}
			itemdef.Recipe.RecipeConfig.SettingChanged += (object sender, EventArgs args) =>
			{
				ConfigChangeDebouncer.Schedule(itemdef.Recipe.RecipeConfig, () =>
				{
					if (ValidateRecipeConfig(itemdef))
					{
						ModifyItemRecipeInODB(itemdef);
					}
				});
			};
			if (itemdef.DamageMods == null)
			{
				continue;
			}
			foreach (KeyValuePair<HitData.DamageType, HitCustomDamageMod> dmgmod in itemdef.DamageMods)
			{
				dmgmod.Value.DmgModCfg.SettingChanged += (object _, EventArgs __) =>
				{
					ConfigChangeDebouncer.Schedule(dmgmod.Value.DmgModCfg, () =>
					{
						if (!(ZNet.instance == null) && ZNet.instance.enabled)
						{
							HitData.DamageModifier modifier = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), dmgmod.Value.DmgModCfg.Value);
							UpdateItemInPlayerInventory(itemdef.Prefab, (ItemDrop.ItemData item) =>
							{
								SetItemDamageModifier(modifier, dmgmod.Key, item);
							});
							EnqueueWorldUpdate(itemdef.Prefab, (ItemDrop.ItemData item) =>
							{
								SetItemDamageModifier(modifier, dmgmod.Key, item);
							});
						}
					});
				};
			}
		}
		return true;
	}

	private static void ReapplyAllRecipeConfig()
	{
		if (ObjectDB.instance == null || ObjectDB.instance.m_recipes == null)
		{
			return;
		}
		foreach (ItemDefinition resourceDefinition in resourceDefinitions)
		{
			EnsureRecipeInDB(resourceDefinition);
			if (ValidateRecipeConfig(resourceDefinition))
			{
				ModifyItemRecipeInODB(resourceDefinition);
			}
			ModifyItemRecipeLevel(resourceDefinition, resourceDefinition.StationLVLCfg.Value);
			ModifyItemRecipeCraftedAt(resourceDefinition);
			ModifyItemRecipeCraftAmount(resourceDefinition, resourceDefinition.CraftAmountCfg.Value);
			EnableDisableItemInDB(resourceDefinition, resourceDefinition.CraftableCfg.Value);
		}
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.UpdateKnownRecipesList();
		}
	}

	private static void OnModConfigsChanged(object sender, ConfigurationSynchronizationEventArgs e)
	{
		if (e.UpdatedPluginGUIDs == null || e.UpdatedPluginGUIDs.Count <= 0 || e.UpdatedPluginGUIDs.Contains(ModContext.PluginGuid))
		{
			ReapplyAllRecipeConfig();
		}
	}

	private static T LoadBundleAsset<T>(string pathFormat, string bareName, params object[] formatArgs) where T : UnityEngine.Object
	{
		if (!string.IsNullOrEmpty(pathFormat))
		{
			T val = Assets.LoadAsset<T>(string.Format(pathFormat, formatArgs));
			if (val != null)
			{
				return val;
			}
		}
		return Assets.LoadAsset<T>(bareName);
	}

	private static bool BatchAddItems()
	{
		foreach (ItemDefinition resourceDefinition in resourceDefinitions)
		{
			GameObject gameObject = LoadBundleAsset<GameObject>(PrefabPathFormat, resourceDefinition.Prefab, new object[2] { resourceDefinition.Category, resourceDefinition.Prefab });
			if (gameObject == null)
			{
				ModLogger.LogError("Could not find prefab '" + resourceDefinition.Prefab + "' for " + resourceDefinition.Name + " in the asset bundle; skipping.");
				continue;
			}
			Sprite sprite = (string.IsNullOrEmpty(resourceDefinition.Icon) ? null : LoadBundleAsset<Sprite>(IconPathFormat, resourceDefinition.Icon, new object[1] { resourceDefinition.Icon }));
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			foreach (KeyValuePair<ItemStat, ItemStatConfig> modifableStat in resourceDefinition.ModifableStats)
			{
				if (!modifableStat.Value.Configurable)
				{
					ItemDataConfigModifier(modifableStat.Key, modifableStat.Value.Default_value, component.m_itemData);
				}
				else if (modifableStat.Value.IsInt)
				{
					ItemDataConfigModifier(modifableStat.Key, modifableStat.Value.CfgInt.Value, component.m_itemData);
				}
				else
				{
					ItemDataConfigModifier(modifableStat.Key, modifableStat.Value.Cfg.Value, component.m_itemData);
				}
			}
			if (resourceDefinition.DamageMods != null)
			{
				foreach (KeyValuePair<HitData.DamageType, HitCustomDamageMod> damageMod in resourceDefinition.DamageMods)
				{
					if (damageMod.Value.Configurable && damageMod.Value.DmgModCfg != null)
					{
						SetItemDamageModifier((HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), damageMod.Value.DmgModCfg.Value), damageMod.Key, component.m_itemData);
					}
				}
			}
			if (resourceDefinition.Recipe.RecipeReqs == null || resourceDefinition.Recipe.RecipeReqs.Count == 0)
			{
				ModLogger.LogError("Item '" + resourceDefinition.Name + "' has no valid recipe requirements; registering it without a crafting recipe.");
				ItemManager.Instance.AddItem(new CustomItem(gameObject, FixReferences));
			}
			else
			{
				ItemConfig itemConfig = new ItemConfig();
				itemConfig.Amount = resourceDefinition.CraftAmountCfg.Value;
				itemConfig.CraftingStation = resourceDefinition.CraftedAtCfg.Value ?? "";
				itemConfig.MinStationLevel = resourceDefinition.StationLVLCfg.Value;
				itemConfig.Enabled = true;
				itemConfig.Icons = ((!(sprite != null)) ? null : new Sprite[1] { sprite });
				itemConfig.Requirements = resourceDefinition.Recipe.RecipeReqs.ToArray();
				ItemConfig itemConfig2 = itemConfig;
				ItemManager.Instance.AddItem(new CustomItem(gameObject, FixReferences, itemConfig2));
			}
			if (resourceDefinition.Category == ItemCategory.Arrows)
			{
				ArcheryAmmoToAdd.Add(resourceDefinition.Prefab);
			}
		}
		return true;
	}

	private static void ItemDataConfigModifier(ItemStat target_attribute, float updatedValue, ItemDrop.ItemData itemData)
	{
		if (itemData != null)
		{
			switch (target_attribute)
			{
			case ItemStat.slash:
				itemData.m_shared.m_damages.m_slash = updatedValue;
				break;
			case ItemStat.slash_per_level:
				itemData.m_shared.m_damagesPerLevel.m_slash = updatedValue;
				break;
			case ItemStat.blunt:
				itemData.m_shared.m_damages.m_blunt = updatedValue;
				break;
			case ItemStat.blunt_per_level:
				itemData.m_shared.m_damagesPerLevel.m_blunt = updatedValue;
				break;
			case ItemStat.pierce:
				itemData.m_shared.m_damages.m_pierce = updatedValue;
				break;
			case ItemStat.pierce_per_level:
				itemData.m_shared.m_damagesPerLevel.m_pierce = updatedValue;
				break;
			case ItemStat.pickaxe:
				itemData.m_shared.m_damages.m_pickaxe = updatedValue;
				break;
			case ItemStat.pickaxe_per_level:
				itemData.m_shared.m_damagesPerLevel.m_pickaxe = updatedValue;
				break;
			case ItemStat.chop:
				itemData.m_shared.m_damages.m_chop = updatedValue;
				break;
			case ItemStat.chop_per_level:
				itemData.m_shared.m_damagesPerLevel.m_chop = updatedValue;
				break;
			case ItemStat.attack_force:
				itemData.m_shared.m_attackForce = updatedValue;
				break;
			case ItemStat.secondary_attack_force_multiply:
				itemData.m_shared.m_secondaryAttack.m_forceMultiplier = updatedValue;
				break;
			case ItemStat.primary_attack_force_multiply:
				itemData.m_shared.m_attack.m_forceMultiplier = updatedValue;
				break;
			case ItemStat.fire:
				itemData.m_shared.m_damages.m_fire = updatedValue;
				break;
			case ItemStat.fire_per_level:
				itemData.m_shared.m_damagesPerLevel.m_fire = updatedValue;
				break;
			case ItemStat.lightning:
				itemData.m_shared.m_damages.m_lightning = updatedValue;
				break;
			case ItemStat.lightning_per_level:
				itemData.m_shared.m_damagesPerLevel.m_lightning = updatedValue;
				break;
			case ItemStat.frost:
				itemData.m_shared.m_damages.m_frost = updatedValue;
				break;
			case ItemStat.frost_per_level:
				itemData.m_shared.m_damagesPerLevel.m_frost = updatedValue;
				break;
			case ItemStat.poison:
				itemData.m_shared.m_damages.m_poison = updatedValue;
				break;
			case ItemStat.poison_per_level:
				itemData.m_shared.m_damagesPerLevel.m_poison = updatedValue;
				break;
			case ItemStat.spirit:
				itemData.m_shared.m_damages.m_spirit = updatedValue;
				break;
			case ItemStat.spirit_per_level:
				itemData.m_shared.m_damagesPerLevel.m_spirit = updatedValue;
				break;
			case ItemStat.block_armor:
				itemData.m_shared.m_blockPower = updatedValue;
				break;
			case ItemStat.block_armor_per_level:
				itemData.m_shared.m_blockPowerPerLevel = updatedValue;
				break;
			case ItemStat.parry:
				itemData.m_shared.m_timedBlockBonus = updatedValue;
				break;
			case ItemStat.block_force:
				itemData.m_shared.m_deflectionForce = updatedValue;
				break;
			case ItemStat.block_force_per_level:
				itemData.m_shared.m_deflectionForcePerLevel = updatedValue;
				break;
			case ItemStat.primary_attack_stamina:
				itemData.m_shared.m_attack.m_attackStamina = updatedValue;
				break;
			case ItemStat.primary_attack_eitr:
				itemData.m_shared.m_attack.m_attackEitr = updatedValue;
				break;
			case ItemStat.primary_attack_flat_health_cost:
				itemData.m_shared.m_attack.m_attackHealth = updatedValue;
				break;
			case ItemStat.primary_attack_percent_health_cost:
				itemData.m_shared.m_attack.m_attackHealthPercentage = updatedValue;
				break;
			case ItemStat.primary_attack_health_returned:
				itemData.m_shared.m_attack.m_attackHealthReturnHit = updatedValue;
				break;
			case ItemStat.primary_attack_damage_bonus_per_missing_hp:
				itemData.m_shared.m_attack.m_damageMultiplierPerMissingHP = updatedValue;
				break;
			case ItemStat.primary_attack_projectile_count:
				itemData.m_shared.m_attack.m_projectiles = (int)updatedValue;
				break;
			case ItemStat.secondary_attack_stamina:
				itemData.m_shared.m_secondaryAttack.m_attackStamina = updatedValue;
				break;
			case ItemStat.secondary_attack_eitr:
				itemData.m_shared.m_secondaryAttack.m_attackEitr = updatedValue;
				break;
			case ItemStat.secondary_attack_flat_health_cost:
				itemData.m_shared.m_secondaryAttack.m_attackHealth = updatedValue;
				break;
			case ItemStat.secondary_attack_percent_health_cost:
				itemData.m_shared.m_secondaryAttack.m_attackHealthPercentage = updatedValue;
				break;
			case ItemStat.movement_speed:
				itemData.m_shared.m_movementModifier = updatedValue;
				break;
			case ItemStat.bow_draw_speed:
				itemData.m_shared.m_attack.m_drawDurationMin = updatedValue;
				break;
			case ItemStat.crossbow_reload_speed:
				itemData.m_shared.m_attack.m_reloadTime = updatedValue;
				break;
			case ItemStat.crossbow_reload_stamina_drain:
				itemData.m_shared.m_attack.m_reloadStaminaDrain = updatedValue;
				break;
			case ItemStat.draw_stamina_drain:
				itemData.m_shared.m_attack.m_drawStaminaDrain = updatedValue;
				break;
			case ItemStat.projectile_velocity:
				itemData.m_shared.m_attack.m_projectileVel = updatedValue;
				break;
			case ItemStat.projectile_accuracy_max:
				itemData.m_shared.m_attack.m_projectileAccuracy = 100f - updatedValue;
				break;
			case ItemStat.durability:
				itemData.m_shared.m_maxDurability = updatedValue;
				break;
			case ItemStat.durability_per_level:
				itemData.m_shared.m_durabilityPerLevel = updatedValue;
				break;
			case ItemStat.max_item_level:
				itemData.m_shared.m_maxQuality = (int)updatedValue;
				break;
			case ItemStat.amount:
				itemData.m_shared.m_maxStackSize = (int)updatedValue;
				break;
			case ItemStat.tool_level:
				itemData.m_shared.m_toolTier = (int)updatedValue;
				break;
			case ItemStat.food_health:
				itemData.m_shared.m_food = updatedValue;
				break;
			case ItemStat.food_stamina:
				itemData.m_shared.m_foodStamina = updatedValue;
				break;
			case ItemStat.food_eitr:
				itemData.m_shared.m_foodEitr = updatedValue;
				break;
			case ItemStat.food_regen:
				itemData.m_shared.m_foodRegen = updatedValue;
				break;
			case ItemStat.food_duration:
				itemData.m_shared.m_foodBurnTime = updatedValue;
				break;
			default:
				ModLogger.LogWarning($"Unknown item stat {target_attribute} for {itemData.m_shared.m_name}");
				break;
			}
		}
	}

	private static bool ValidateRecipeConfig(ItemDefinition itemdef)
	{
		List<RequirementConfig> list = new List<RequirementConfig>();
		try
		{
			string[] array = itemdef.Recipe.RecipeConfig.Value.Split(new char[1] { '|' });
			foreach (string text in array)
			{
				string[] array2 = text.Split(new char[1] { ',' });
				if (array2.Length == 1)
				{
					return false;
				}
				if (array2.Length != 3)
				{
					ModLogger.LogWarning("Invalid (" + itemdef.Name + ") recipe config detected: " + text + ". Needs three entries eg: Wood,1,1");
					return false;
				}
				list.Add(new RequirementConfig
				{
					Item = array2[0],
					Amount = int.Parse(array2[1]),
					AmountPerLevel = int.Parse(array2[2])
				});
			}
			itemdef.Recipe.RecipeReqs = list;
			return true;
		}
		catch
		{
			ModLogger.LogWarning("Recipe is Invalid. Should have the format of Wood,1,1|Stone,2,0 - Prefab,cost,upgrade.");
			return false;
		}
	}

	private static void BuildRecipeReqsFromDefault(ItemDefinition itemdef)
	{
		List<RequirementConfig> list = new List<RequirementConfig>();
		foreach (RecipeIngredient recipeItem in itemdef.Recipe.RecipeItems)
		{
			list.Add(new RequirementConfig
			{
				Item = recipeItem.Prefab,
				Amount = recipeItem.Amount,
				AmountPerLevel = recipeItem.UpgradeCost
			});
		}
		itemdef.Recipe.RecipeReqs = list;
	}

	private static string BuildStringRecipeFromItemDef(ItemDefinition itemdef)
	{
		List<string> list = new List<string>();
		foreach (RecipeIngredient recipeItem in itemdef.Recipe.RecipeItems)
		{
			list.Add($"{recipeItem.Prefab},{recipeItem.Amount},{recipeItem.UpgradeCost}");
		}
		return string.Join("|", list.ToArray());
	}

	private static bool ModifyItemRecipeCraftedAt(ItemDefinition itemdef)
	{
		if (ObjectDB.instance == null || ObjectDB.instance.m_recipes == null)
		{
			return false;
		}
		int recipeIndexByPrefab = GetRecipeIndexByPrefab(itemdef.Prefab);
		if (recipeIndexByPrefab == -1)
		{
			ModLogger.LogWarning("Recipe of " + itemdef.Prefab + " not found in ObjectDB, recipe will not be modified.");
			return false;
		}
		CraftingStation craftingStation = PrefabManager.Instance.GetPrefab(itemdef.CraftedAtCfg.Value)?.GetComponent<CraftingStation>();
		if (craftingStation == null)
		{
			ModLogger.LogWarning("Crafting Station " + itemdef.CraftedAtCfg.Value + " prefab not found, or does not have a crafting station componet.");
			return false;
		}
		ObjectDB.instance.m_recipes[recipeIndexByPrefab].m_craftingStation = craftingStation;
		ObjectDB.instance.m_recipes[recipeIndexByPrefab].m_repairStation = craftingStation;
		return true;
	}

	private static void ModifyItemRecipeInODB(ItemDefinition itemdef)
	{
		if (ObjectDB.instance == null || ObjectDB.instance.m_recipes == null)
		{
			return;
		}
		int recipeIndexByPrefab = GetRecipeIndexByPrefab(itemdef.Prefab);
		if (recipeIndexByPrefab == -1)
		{
			ModLogger.LogWarning("Recipe of " + itemdef.Prefab + " not found in ObjectDB, Recipe will not be modified.");
			return;
		}
		Recipe recipe = ObjectDB.instance.m_recipes[recipeIndexByPrefab];
		Recipe recipe2 = recipe;
		List<Piece.Requirement> list = new List<Piece.Requirement>();
		foreach (RequirementConfig recipeReq in itemdef.Recipe.RecipeReqs)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(recipeReq.Item);
			if (itemPrefab == null)
			{
				ModLogger.LogWarning("Recipe for " + itemdef.Prefab + " has an invalid requirement " + recipeReq.Item + ".");
				return;
			}
			list.Add(new Piece.Requirement
			{
				m_resItem = itemPrefab.GetComponent<ItemDrop>(),
				m_amount = recipeReq.Amount,
				m_amountPerLevel = recipeReq.AmountPerLevel
			});
		}
		recipe2.m_resources = list.ToArray();
		int num = ObjectDB.instance.m_recipes.IndexOf(recipe);
		if (num > -1)
		{
			ObjectDB.instance.m_recipes[num] = recipe2;
			itemdef.Recipe.ResolvedRecipe = recipe2;
		}
		else
		{
			ModLogger.LogWarning("Recipe " + recipe.name + " not found in ObjectDB.");
		}
	}

	private static void EnsureRecipeInDB(ItemDefinition itemdef)
	{
		if (!(ObjectDB.instance == null) && ObjectDB.instance.m_recipes != null && GetRecipeIndexByPrefab(itemdef.Prefab) == -1 && itemdef.Recipe.ResolvedRecipe != null)
		{
			ObjectDB.instance.m_recipes.Add(itemdef.Recipe.ResolvedRecipe);
		}
	}

	private static void EnableDisableItemInDB(ItemDefinition itemdef, bool enable)
	{
		if (ObjectDB.instance == null || ObjectDB.instance.m_recipes == null)
		{
			return;
		}
		int recipeIndexByPrefab = GetRecipeIndexByPrefab(itemdef.Prefab);
		if (recipeIndexByPrefab == -1)
		{
			if (itemdef.Recipe.ResolvedRecipe != null)
			{
				itemdef.Recipe.ResolvedRecipe.m_enabled = enable;
				ObjectDB.instance.m_recipes.Add(itemdef.Recipe.ResolvedRecipe);
			}
			else
			{
				ModLogger.LogWarning("Recipe of " + itemdef.Prefab + " not found in ObjectDB and no cached recipe to re-add.");
			}
		}
		else
		{
			ObjectDB.instance.m_recipes[recipeIndexByPrefab].m_enabled = enable;
			itemdef.Recipe.ResolvedRecipe = ObjectDB.instance.m_recipes[recipeIndexByPrefab];
		}
	}

	private static void ModifyItemRecipeLevel(ItemDefinition itemdef, int level)
	{
		if (!(ObjectDB.instance == null) && ObjectDB.instance.m_recipes != null)
		{
			int recipeIndexByPrefab = GetRecipeIndexByPrefab(itemdef.Prefab);
			if (recipeIndexByPrefab == -1)
			{
				ModLogger.LogWarning("Recipe of " + itemdef.Prefab + " not found in ObjectDB, required level will not be modified.");
				return;
			}
			ObjectDB.instance.m_recipes[recipeIndexByPrefab].m_minStationLevel = level;
			itemdef.Recipe.ResolvedRecipe = ObjectDB.instance.m_recipes[recipeIndexByPrefab];
		}
	}

	private static void ModifyItemRecipeCraftAmount(ItemDefinition itemdef, int amount)
	{
		if (!(ObjectDB.instance == null) && ObjectDB.instance.m_recipes != null)
		{
			int recipeIndexByPrefab = GetRecipeIndexByPrefab(itemdef.Prefab);
			if (recipeIndexByPrefab == -1)
			{
				ModLogger.LogWarning("Recipe of " + itemdef.Prefab + " not found in ObjectDB, craft amount will not be modified.");
				return;
			}
			ObjectDB.instance.m_recipes[recipeIndexByPrefab].m_amount = amount;
			itemdef.Recipe.ResolvedRecipe = ObjectDB.instance.m_recipes[recipeIndexByPrefab];
		}
	}

	private static int GetRecipeIndexByPrefab(string prefab)
	{
		return ObjectDB.instance.m_recipes.FindIndex((Recipe m) => m.m_item != null && m.m_item.name == prefab);
	}

	private static void SetItemDamageModifier(HitData.DamageModifier modifier, HitData.DamageType type, ItemDrop.ItemData itemData)
	{
		List<HitData.DamageModPair> list = itemData.m_shared.m_damageModifiers.Where((HitData.DamageModPair entry) => entry.m_type != type).ToList();
		if (list.Count == 0)
		{
			itemData.m_shared.m_damageModifiers.Clear();
			itemData.m_shared.m_damageModifiers.Add(new HitData.DamageModPair
			{
				m_modifier = modifier,
				m_type = type
			});
		}
		else
		{
			list.Add(new HitData.DamageModPair
			{
				m_modifier = modifier,
				m_type = type
			});
			itemData.m_shared.m_damageModifiers = list;
		}
	}

	private static void UpdateItemInPlayerInventory(string prefab, Action<ItemDrop.ItemData> callback)
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData allItem in ((Humanoid)Player.m_localPlayer).m_inventory.GetAllItems())
		{
			if (allItem != null && !(allItem.m_dropPrefab == null) && !(allItem.m_dropPrefab.name != prefab))
			{
				callback(allItem);
			}
		}
	}

	private static void EnqueueWorldUpdate(string prefab, Action<ItemDrop.ItemData> callback)
	{
		ThreadingHelper instance = ThreadingHelper.Instance;
		if (!(instance == null))
		{
			pendingWorldUpdates.Add(new KeyValuePair<string, Action<ItemDrop.ItemData>>(prefab, callback));
			if (!worldUpdateScheduled)
			{
				worldUpdateScheduled = true;
				instance.StartCoroutine(DrainWorldUpdates());
			}
		}
	}

	private static IEnumerator DrainWorldUpdates()
	{
		yield return null;
		try
		{
			if (pendingWorldUpdates.Count <= 0)
			{
				yield break;
			}
			GameObject[] array = Resources.FindObjectsOfTypeAll<GameObject>();
			foreach (GameObject gameObject in array)
			{
				if (gameObject == null || !gameObject.TryGetComponent<ItemDrop>(out var component))
				{
					continue;
				}
				foreach (KeyValuePair<string, Action<ItemDrop.ItemData>> pendingWorldUpdate in pendingWorldUpdates)
				{
					if (gameObject.name == pendingWorldUpdate.Key || gameObject.name == pendingWorldUpdate.Key + "(Clone)")
					{
						pendingWorldUpdate.Value(component.m_itemData);
					}
				}
			}
		}
		finally
		{
			pendingWorldUpdates.Clear();
			worldUpdateScheduled = false;
		}
	}

	private static void AddAmmoItemsToArcheryTarget()
	{
		if (ArcheryAmmoToAdd.Count == 0)
		{
			return;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("piece_ArcheryTarget");
		if (prefab == null)
		{
			return;
		}
		ArcheryTarget componentInChildren = prefab.GetComponentInChildren<ArcheryTarget>(includeInactive: true);
		if (componentInChildren == null)
		{
			return;
		}
		foreach (string item in ArcheryAmmoToAdd)
		{
			ModLogger.LogDebug("Adding " + item + " to Archery Target Ammo Return.");
			ItemDrop itemDrop = PrefabManager.Instance.GetPrefab(item)?.GetComponent<ItemDrop>();
			if (itemDrop != null && !componentInChildren.m_returnAmmo.Contains(itemDrop))
			{
				componentInChildren.m_returnAmmo.Add(itemDrop);
			}
		}
	}
}
