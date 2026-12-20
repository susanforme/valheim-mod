using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Auga;
using EpicLoot.Abilities;
using EpicLoot.Biomes;
using EpicLoot.Compatibility;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Audio;

namespace EpicLoot.CraftingV2;

public class EnchantingUIController : MonoBehaviour
{
	internal enum SacrificeCategory
	{
		All,
		Equipment,
		Unidentified,
		Trophies,
		Shardstones,
		Other,
		TableStorage
	}

	internal sealed class PreparedIdentify
	{
		public InventoryManagement.Payment Payment;

		public List<ItemDrop.ItemData> Results;
	}

	private static AudioMixerGroup _uiMixerGroup;

	private const string UIMixerGroupName = "GUI";

	private static readonly List<AudioSource> UIAudioSources = new List<AudioSource>();

	internal static readonly SacrificeCategory[] SacrificeCategoryOptions = new SacrificeCategory[6]
	{
		SacrificeCategory.All,
		SacrificeCategory.Equipment,
		SacrificeCategory.Unidentified,
		SacrificeCategory.Trophies,
		SacrificeCategory.Shardstones,
		SacrificeCategory.TableStorage
	};

	internal static readonly Dictionary<SacrificeCategory, string> SacrificeCategoryLabels = new Dictionary<SacrificeCategory, string>
	{
		{
			SacrificeCategory.All,
			"$mod_epicloot_sacrifice_category_all"
		},
		{
			SacrificeCategory.Equipment,
			"$mod_epicloot_sacrifice_category_equipment"
		},
		{
			SacrificeCategory.Unidentified,
			"$mod_epicloot_sacrifice_category_unidentified"
		},
		{
			SacrificeCategory.Trophies,
			"$mod_epicloot_sacrifice_category_trophies"
		},
		{
			SacrificeCategory.Shardstones,
			"$mod_epicloot_sacrifice_category_shardstones"
		},
		{
			SacrificeCategory.TableStorage,
			"$mod_epicloot_sacrifice_category_storage"
		}
	};

	private static AudioMixerGroup GetUIMixerGroup()
	{
		if (_uiMixerGroup != null)
		{
			return _uiMixerGroup;
		}
		AudioMixer audioMixer = ((AudioMan.instance != null) ? AudioMan.instance.m_masterMixer : null);
		if (audioMixer == null)
		{
			return null;
		}
		AudioMixerGroup[] array = audioMixer.FindMatchingGroups("Master");
		foreach (AudioMixerGroup audioMixerGroup in array)
		{
			if (audioMixerGroup.name == "GUI")
			{
				_uiMixerGroup = audioMixerGroup;
				break;
			}
		}
		return _uiMixerGroup;
	}

	internal static float GetAudioLevel()
	{
		float value = ELConfig.UIAudioVolumeAdjustment.Value;
		if (!(GetUIMixerGroup() != null))
		{
			return AudioMan.GetSFXVolume() * value;
		}
		return value;
	}

	internal static void SetupUIAudioSource(AudioSource audioSource)
	{
		if (!(audioSource == null))
		{
			AudioMixerGroup uIMixerGroup = GetUIMixerGroup();
			if (uIMixerGroup != null)
			{
				audioSource.outputAudioMixerGroup = uIMixerGroup;
			}
			audioSource.volume = GetAudioLevel();
			UIAudioSources.RemoveAll((AudioSource source) => source == null);
			if (!UIAudioSources.Contains(audioSource))
			{
				UIAudioSources.Add(audioSource);
			}
		}
	}

	internal static void SetupUIAudioSources(GameObject root)
	{
		if (!(root == null))
		{
			AudioSource[] componentsInChildren = root.GetComponentsInChildren<AudioSource>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				SetupUIAudioSource(componentsInChildren[i]);
			}
		}
	}

	internal static void RefreshUIAudioLevels()
	{
		float audioLevel = GetAudioLevel();
		UIAudioSources.RemoveAll((AudioSource source) => source == null);
		foreach (AudioSource uIAudioSource in UIAudioSources)
		{
			uIAudioSource.volume = audioLevel;
		}
	}

	internal static bool UpgradesActive(EnchantingFeature feature, out bool featureActive)
	{
		EnchantingTabs enchantingTabs = EnchantingTabs.None;
		switch (feature)
		{
		case EnchantingFeature.Augment:
			enchantingTabs = EnchantingTabs.Augment;
			break;
		case EnchantingFeature.Enchant:
			enchantingTabs = EnchantingTabs.Enchant;
			break;
		case EnchantingFeature.Disenchant:
			enchantingTabs = EnchantingTabs.Disenchant;
			break;
		case EnchantingFeature.ConvertMaterials:
			enchantingTabs = EnchantingTabs.ConvertMaterials;
			break;
		case EnchantingFeature.Sacrifice:
			enchantingTabs = EnchantingTabs.Sacrifice;
			break;
		case EnchantingFeature.Rune:
			enchantingTabs = EnchantingTabs.Rune;
			break;
		case EnchantingFeature.Storage:
			enchantingTabs = EnchantingTabs.Storage;
			break;
		}
		featureActive = (enchantingTabs & ELConfig.EnchantingTableActivatedTabs.Value) != 0;
		return ELConfig.EnchantingTableUpgradesActive.Value;
	}

	internal static void TabActivation(EnchantingTableUI ui)
	{
		if (ui == null || ui.TabHandler == null)
		{
			return;
		}
		for (int i = 0; i < ui.TabHandler.transform.childCount; i++)
		{
			GameObject gameObject = ui.TabHandler.transform.GetChild(i).gameObject;
			Enum.TryParse<EnchantingTabs>(gameObject.name, out var result);
			switch (result)
			{
			case EnchantingTabs.Upgrade:
				gameObject.SetActive(ELConfig.EnchantingTableUpgradesActive.Value);
				break;
			default:
				gameObject.SetActive((ELConfig.EnchantingTableActivatedTabs.Value & result) != 0);
				break;
			case EnchantingTabs.None:
				break;
			}
		}
	}

	internal static void MakeFeatureUnlockTooltip(GameObject obj)
	{
		if (EpicLoot.HasAuga)
		{
			Auga.API.Tooltip_MakeSimpleTooltip(obj);
		}
		else
		{
			obj.GetComponent<UITooltip>().m_tooltipPrefab = InventoryGui.instance.m_playerGrid.m_elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab;
		}
	}

	internal static void SetMagicItem(MultiSelectItemListElement element, ItemDrop.ItemData item, UITooltip tooltip)
	{
		if (element.ItemIcon != null)
		{
			element.ItemIcon.sprite = item.GetIcon();
		}
		if (element.ItemName != null)
		{
			element.ItemName.text = item.GetDecoratedName();
		}
		if (element.MagicBG != null)
		{
			bool flag = item.UseMagicBackground();
			element.MagicBG.enabled = flag;
			if (flag)
			{
				element.MagicBG.color = item.GetRarityColor();
			}
		}
		if ((bool)tooltip)
		{
			tooltip.m_topic = Localization.instance.Localize(item.GetDecoratedName());
			if (EpicLoot.HasAuga)
			{
				Auga.API.Tooltip_MakeItemTooltip(tooltip.gameObject, item);
			}
			else
			{
				tooltip.m_text = Localization.instance.Localize(item.GetTooltip());
			}
		}
	}

	internal static void SetItemTooltip(ItemDrop.ItemData item, UITooltip tooltip)
	{
		if (EpicLoot.IsAllowedMagicItemType(item))
		{
			tooltip.Set(item.GetDisplayName(), item.GetTooltip());
			if (EpicLoot.HasAuga)
			{
				Auga.API.Tooltip_MakeItemTooltip(tooltip.gameObject, item);
			}
		}
		else
		{
			tooltip.Set("", "");
		}
	}

	internal static List<IListElement> SortByRarity(List<IListElement> items)
	{
		return (from x in items
			orderby (!x.GetItem().HasRarity()) ? ((ItemRarity)(-1)) : x.GetItem().GetRarity(), Localization.instance.Localize(x.GetItem().GetDecoratedName())
			select x).ToList();
	}

	internal static List<IListElement> SortByName(List<IListElement> items)
	{
		Regex richTextRegex = new Regex("<[^>]*>");
		return (from x in items
			orderby richTextRegex.Replace(Localization.instance.Localize(x.GetItem().GetDecoratedName()), string.Empty), x.GetItem().m_stack descending
			select x).ToList();
	}

	internal static List<IListElement> SortByEquipped(List<IListElement> items)
	{
		List<ItemDrop.ItemData> boundItems = InventoryManagement.Instance.GetBoundItems();
		return (from x in items
			orderby x.GetItem().m_equipped || boundItems.Contains(x.GetItem()) descending, (!x.GetItem().HasRarity()) ? ((ItemRarity)(-1)) : x.GetItem().GetRarity(), Localization.instance.Localize(x.GetItem().GetDecoratedName())
			select x).ToList();
	}

	internal static SacrificeCategory ClassifySacrificeItem(ItemDrop.ItemData item)
	{
		if (InventoryManagement.ActiveStash != null && InventoryManagement.ActiveStash.TryGetSnapshotPrefab(item, out var _))
		{
			return SacrificeCategory.TableStorage;
		}
		if (item.IsShardStone())
		{
			return SacrificeCategory.Shardstones;
		}
		if (item.IsUnidentified())
		{
			return SacrificeCategory.Unidentified;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
		{
			return SacrificeCategory.Trophies;
		}
		if (!item.IsEquipable())
		{
			return SacrificeCategory.Other;
		}
		return SacrificeCategory.Equipment;
	}

	internal static List<InventoryItemListElement> GetSacrificeItems(SacrificeCategory category = SacrificeCategory.All)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		List<ItemDrop.ItemData> boundItems = InventoryManagement.Instance.GetBoundItems();
		List<ItemDrop.ItemData> allItems = InventoryManagement.Instance.GetAllItems();
		if (allItems != null)
		{
			foreach (ItemDrop.ItemData item in allItems)
			{
				if ((ELConfig.ShowEquippedAndHotbarItemsInSacrificeTab.Value || ((item == null || !item.m_equipped) && !boundItems.Contains(item))) && !ItemFavorites.IsProtected(item))
				{
					SacrificeCategory sacrificeCategory = ClassifySacrificeItem(item);
					if (((category == SacrificeCategory.All) ? (sacrificeCategory != SacrificeCategory.TableStorage) : (sacrificeCategory == category)) && EnchantCostsHelper.GetSacrificeProducts(item) != null)
					{
						list.Add(new InventoryItemListElement
						{
							Item = item
						});
					}
				}
			}
		}
		return list;
	}

	private static void AddItemToProductSet(Dictionary<string, ItemDrop.ItemData> productSet, string itemID, int amount)
	{
		if (amount <= 0)
		{
			EpicLoot.LogWarning("Tried to add item (" + itemID + ") with zero quantity to sacrifice product");
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemID);
		if (itemPrefab == null)
		{
			EpicLoot.LogWarning("Tried to add unknown item (" + itemID + ") to sacrifice product");
			return;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			EpicLoot.LogWarning("Tried to add object with no ItemDrop (" + itemID + ") to sacrifice product");
			return;
		}
		if (productSet.TryGetValue(itemID, out var value))
		{
			value.m_stack += amount;
			return;
		}
		value = component.m_itemData.Clone();
		value.m_dropPrefab = itemPrefab;
		value.m_stack = amount;
		productSet.Add(itemID, value);
	}

	internal static List<InventoryItemListElement> GetSacrificeProducts(List<Tuple<ItemDrop.ItemData, int>> items)
	{
		Dictionary<string, ItemDrop.ItemData> dictionary = new Dictionary<string, ItemDrop.ItemData>();
		foreach (Tuple<ItemDrop.ItemData, int> item3 in items)
		{
			ItemDrop.ItemData item = item3.Item1;
			int item2 = item3.Item2;
			if (item2 <= 0)
			{
				continue;
			}
			List<ItemAmountConfig> sacrificeProducts = EnchantCostsHelper.GetSacrificeProducts(item);
			if (sacrificeProducts == null)
			{
				continue;
			}
			foreach (ItemAmountConfig item4 in sacrificeProducts)
			{
				AddItemToProductSet(dictionary, item4.Item, item4.Amount * item2);
			}
		}
		return (from x in dictionary.Values
			orderby (!x.HasRarity()) ? ((ItemRarity)(-1)) : x.GetRarity() descending, Localization.instance.Localize(x.GetDecoratedName())
			select new InventoryItemListElement
			{
				Item = x
			}).ToList();
	}

	internal static List<ConversionRecipeUnity> GetConversionRecipes(MaterialConversionType mode)
	{
		List<MaterialConversion> values = MaterialConversions.Conversions.GetValues(mode, returnEmptySet: true);
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.ConvertMaterials);
		float num = (float.IsNaN(featureCurrentValue.Item1) ? (-1f) : featureCurrentValue.Item1);
		float num2 = (float.IsNaN(featureCurrentValue.Item2) ? (-1f) : featureCurrentValue.Item2);
		List<ConversionRecipeUnity> list = new List<ConversionRecipeUnity>();
		foreach (MaterialConversion item in values)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.Product);
			if (itemPrefab == null)
			{
				EpicLoot.LogWarning("Could not find conversion product (" + item.Product + ")!");
				continue;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null)
			{
				EpicLoot.LogWarning("Conversion product (" + item.Product + ") is not an ItemDrop!");
				continue;
			}
			component.m_itemData.m_dropPrefab = itemPrefab;
			ConversionRecipeUnity conversionRecipeUnity = new ConversionRecipeUnity
			{
				Product = component.m_itemData.Clone(),
				Amount = item.Amount,
				Cost = new List<ConversionRecipeCostUnity>()
			};
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			foreach (MaterialConversionRequirement resource in item.Resources)
			{
				GameObject itemPrefab2 = ObjectDB.instance.GetItemPrefab(resource.Item);
				if (itemPrefab2 == null)
				{
					EpicLoot.LogWarning("Could not find conversion requirement (" + resource.Item + ")!");
					continue;
				}
				ItemDrop component2 = itemPrefab2.GetComponent<ItemDrop>();
				if (component2 == null)
				{
					EpicLoot.LogWarning("Conversion requirement (" + resource.Item + ") is not an ItemDrop!");
					continue;
				}
				component2.m_itemData.m_dropPrefab = itemPrefab2;
				int amount = resource.Amount;
				if (num2 > 0f && item.Type == MaterialConversionType.Upgrade && conversionRecipeUnity.Product.IsRunestone() && component2.m_itemData.IsRunestone())
				{
					amount = Mathf.CeilToInt(num2 * (float)conversionRecipeUnity.Amount);
				}
				else if (num > 0f && item.Type == MaterialConversionType.Upgrade && conversionRecipeUnity.Product.IsMagicCraftingMaterial() && component2.m_itemData.IsMagicCraftingMaterial())
				{
					amount = Mathf.CeilToInt(num * (float)conversionRecipeUnity.Amount);
				}
				ItemDrop.ItemData itemData = component2.m_itemData.Clone();
				conversionRecipeUnity.Cost.Add(new ConversionRecipeCostUnity
				{
					Item = itemData,
					Amount = amount
				});
				bool flag4 = itemData.IsShardStone();
				flag2 |= flag4;
				if (InventoryManagement.Instance.CountItem(itemData) > 0)
				{
					flag = true;
					flag3 |= flag4;
				}
			}
			if (((item.Type == MaterialConversionType.ShardUpgrade) & flag2) ? flag3 : flag)
			{
				list.Add(conversionRecipeUnity);
			}
		}
		return list;
	}

	private static List<ItemDrop.ItemData> GetTargetItems(bool editsItem)
	{
		if (!editsItem)
		{
			return InventoryManagement.Instance.GetAllItems();
		}
		return InventoryManagement.Instance.GetEditableItems();
	}

	internal static bool RuneExtractEditsItem()
	{
		RuneExtractMode runeExtractMode = GetRuneExtractMode();
		if (runeExtractMode != RuneExtractMode.ReduceEnchants)
		{
			return runeExtractMode == RuneExtractMode.ReduceEnchantsAndRarity;
		}
		return true;
	}

	internal static bool SetExtractEditsItem()
	{
		return GetRuneSetExtractMode() == RuneSetExtractMode.StripSet;
	}

	internal static List<InventoryItemListElement> GetEnchantableItems()
	{
		return (from item in InventoryManagement.Instance.GetEditableItems()
			where !item.IsMagic() && EpicLoot.CanBeMagicItem(item)
			select new InventoryItemListElement
			{
				Item = item
			}).ToList();
	}

	private static string GetSelectionChancePrefix(float selectionWeight, float totalSelectionWeight)
	{
		if (!ELConfig.ShowEnchantSelectionChance.Value || totalSelectionWeight <= 0f)
		{
			return string.Empty;
		}
		float num = selectionWeight / totalSelectionWeight * 100f;
		return $"{num:0.##}% ";
	}

	internal static string GetEnchantInfo(ItemDrop.ItemData item, ItemRarity _rarity)
	{
		StringBuilder stringBuilder = new StringBuilder();
		string rarityColor = EpicLoot.GetRarityColor(_rarity);
		string rarityDisplayName = EpicLoot.GetRarityDisplayName(_rarity);
		stringBuilder.AppendLine(item.m_shared.m_name + " → <color=" + rarityColor + ">" + rarityDisplayName + "</color> " + item.GetDecoratedName(rarityColor));
		stringBuilder.AppendLine("<color=" + rarityColor + ">");
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Enchant);
		float num = (float.IsNaN(featureCurrentValue.Item1) ? 0f : featureCurrentValue.Item1);
		float num2 = (float.IsNaN(featureCurrentValue.Item2) ? 0f : featureCurrentValue.Item2);
		List<KeyValuePair<int, float>> effectCountsPerRarity = LootRoller.GetEffectCountsPerRarity(_rarity, useEnchantingUpgrades: true);
		float num3 = effectCountsPerRarity.Sum((KeyValuePair<int, float> x) => x.Value);
		for (int num4 = 0; num4 < effectCountsPerRarity.Count; num4++)
		{
			KeyValuePair<int, float> keyValuePair = effectCountsPerRarity[num4];
			int key = keyValuePair.Key;
			int num5 = (int)(keyValuePair.Value / num3 * 100f);
			string arg = ((key == 1) ? $"{key} $mod_epicloot_enchant_effect" : $"{key} $mod_epicloot_enchant_effects");
			if (num4 == effectCountsPerRarity.Count - 1 && num > 0f)
			{
				stringBuilder.AppendLine($"‣ {arg} {num5}% <color=#EAA800>(+{num}% $mod_epicloot_bonus)</color>");
			}
			else if (num4 == effectCountsPerRarity.Count - 2 && num2 > 0f)
			{
				stringBuilder.AppendLine($"‣ {arg} {num5}% <color=#EAA800>(+{num2}% $mod_epicloot_bonus)</color>");
			}
			else
			{
				stringBuilder.AppendLine($"‣ {arg} {num5}%");
			}
		}
		List<KeyValuePair<int, float>> list = (GatedItemTypeHelper.IsSocketable(item) ? LootRoller.GetSocketCountsPerRarity(_rarity) : new List<KeyValuePair<int, float>>());
		float num6 = list.Sum((KeyValuePair<int, float> x) => x.Value);
		foreach (KeyValuePair<int, float> item2 in list)
		{
			int key2 = item2.Key;
			if (key2 > 0 && !(num6 <= 0f))
			{
				int num7 = (int)(item2.Value / num6 * 100f);
				string arg2 = ((key2 == 1) ? $"{key2} $mod_epicloot_enchant_socket" : $"{key2} $mod_epicloot_enchant_sockets");
				stringBuilder.AppendLine($"‣ {arg2} {num7}%");
			}
		}
		stringBuilder.Append("</color>");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine();
		stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_augment_availableeffects"));
		stringBuilder.AppendLine("<color=" + rarityColor + ">");
		MagicItem magicItem = new MagicItem
		{
			Rarity = _rarity
		};
		List<MagicItemEffectDefinition> availableEffects = MagicItemEffectDefinitions.GetAvailableEffects(item, magicItem);
		float totalSelectionWeight = availableEffects.Sum((MagicItemEffectDefinition x) => x.SelectionWeight);
		foreach (MagicItemEffectDefinition item3 in availableEffects)
		{
			MagicItemEffectDefinition.ValueDef valuesForRarity = item3.GetValuesForRarity(_rarity);
			string selectionChancePrefix = GetSelectionChancePrefix(item3.SelectionWeight, totalSelectionWeight);
			stringBuilder.AppendLine("‣ " + selectionChancePrefix + MagicEffectRarity.Decorate(item3, MagicItem.GetEffectTextRange(item3, valuesForRarity), allowAnimation: true));
		}
		stringBuilder.Append("</color>");
		return Localization.instance.Localize(stringBuilder.ToString());
	}

	internal static List<InventoryItemListElement> GetEnchantCost(ItemDrop.ItemData item, ItemRarity _rarity)
	{
		return EnchantHelper.GetEnchantCosts(item, _rarity).Select((KeyValuePair<ItemDrop, int> entry) =>
		{
			ItemDrop.ItemData itemData = entry.Key.m_itemData.Clone();
			itemData.m_dropPrefab = entry.Key.gameObject;
			itemData.m_stack = entry.Value;
			return new InventoryItemListElement
			{
				Item = itemData
			};
		}).ToList();
	}

	internal static GameObject EnchantItemAndReturnSuccessDialog(ItemDrop.ItemData item, ItemRarity rarity)
	{
		Player localPlayer = Player.m_localPlayer;
		float? durabilityFraction = ModifyDurability.GetDurabilityFraction(item);
		MagicItem magicItem = LootRoller.RollMagicItem(luckFactor: localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Luck, 0.01f), rarity: rarity, baseItem: item);
		API.WithChangeReason("Enchant", () =>
		{
			item.SaveMagicItem(magicItem);
		});
		EquipmentEffectCache.Reset(localPlayer);
		ModifyDurability.SetDurabilityFraction(item, durabilityFraction);
		InventoryManagement.Instance.CommitItemEdit(item);
		CraftSuccessDialog craftSuccessDialog = CraftSuccessDialog.CreateForCurrentUI(EnchantingTableUI.instance.transform);
		craftSuccessDialog.Show(item);
		CenterDialog(craftSuccessDialog.transform);
		Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Crafts);
		Gogan.LogEvent("Game", "Enchanted", item.m_shared.m_name, 1L);
		return craftSuccessDialog.gameObject;
	}

	private static void CenterDialog(Transform dialog)
	{
		CenterRect((RectTransform)dialog);
		Transform transform = dialog.Find("Frame");
		if (transform != null)
		{
			CenterRect((RectTransform)transform);
		}
	}

	private static void CenterRect(RectTransform rt)
	{
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = new Vector2(0f, 0f);
	}

	private static IdentifyTypeConfig SelectLootIdentifyDetails(string filter)
	{
		if (EnchantCostsHelper.Config.IdentifyTypes.Count == 0)
		{
			EpicLoot.LogWarning("IdentifyTypes is not defined in the configurations! Cannot select loot.");
			return null;
		}
		foreach (KeyValuePair<string, IdentifyTypeConfig> identifyType in EnchantCostsHelper.Config.IdentifyTypes)
		{
			if (Localization.instance.Localize(identifyType.Value.Localization) == filter)
			{
				return identifyType.Value;
			}
		}
		return EnchantCostsHelper.Config.IdentifyTypes.First().Value;
	}

	private static List<LootTable> GetLootTablesForIdentifyStyle(IdentifyTypeConfig cfg, Heightmap.Biome biome)
	{
		EpicLoot.Log("Getting loot tables for identify style " + $"{Localization.instance.Localize(cfg.Localization)} in biome {biome} " + "cfg keys: " + string.Join(",", cfg.BiomeLootLists.Keys));
		Heightmap.Biome currentOrLowerBiomeByDefeatedBossSettings = GatedItemTypeHelper.GetCurrentOrLowerBiomeByDefeatedBossSettings(biome, EpicLoot.GetGatedItemTypeMode());
		List<LootTable> list = new List<LootTable>();
		if (!EnchantCostsHelper.TryGetForBiomeOrLower(cfg.BiomeLootLists, currentOrLowerBiomeByDefeatedBossSettings, out var value, out var resolvedBiome))
		{
			EpicLoot.LogWarning("No identify loot lists configured for biome " + BiomeDataManager.GetName(currentOrLowerBiomeByDefeatedBossSettings) + " or any lower biome.");
			return list;
		}
		if (resolvedBiome != currentOrLowerBiomeByDefeatedBossSettings)
		{
			EpicLoot.Log(" - No identify loot list for " + BiomeDataManager.GetName(currentOrLowerBiomeByDefeatedBossSettings) + ", using " + BiomeDataManager.GetName(resolvedBiome));
		}
		foreach (string item in value)
		{
			EpicLoot.Log(" - Checking loot set " + item);
			List<LootTable> fullyResolvedLootTable = LootRoller.GetFullyResolvedLootTable(item);
			if (fullyResolvedLootTable != null)
			{
				list.AddRange(fullyResolvedLootTable);
			}
		}
		EpicLoot.Log($"Loot tables for {Localization.instance.Localize(cfg.Localization)} {list.Count}");
		return list;
	}

	internal static bool IsIdentifyGated(List<ItemDrop.ItemData> items)
	{
		GatedItemTypeMode gatedItemTypeMode = EpicLoot.GetGatedItemTypeMode();
		if (!GatedItemTypeHelper.UsesBossBiomeCap(gatedItemTypeMode))
		{
			return false;
		}
		foreach (ItemDrop.ItemData item in items)
		{
			if (item == null || item.m_dropPrefab == null)
			{
				continue;
			}
			Heightmap.Biome biomeFromUnidentifiedItem = EnchantHelper.GetBiomeFromUnidentifiedItem(item);
			if (biomeFromUnidentifiedItem != Heightmap.Biome.None)
			{
				if (GatedItemTypeHelper.GetCurrentOrLowerBiomeByDefeatedBossSettings(biomeFromUnidentifiedItem, gatedItemTypeMode) != biomeFromUnidentifiedItem)
				{
					return true;
				}
				if (gatedItemTypeMode == GatedItemTypeMode.CurrentBiomeGradualUnlock && GradualUnlock.GetUnlockChance(GradualUnlock.GetTier(biomeFromUnidentifiedItem)) < 1f)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static PreparedIdentify PrepareIdentify(string filter, List<Tuple<ItemDrop.ItemData, int>> items, float costModifier, float powerModifier)
	{
		IdentifyTypeConfig identifyTypeConfig = SelectLootIdentifyDetails(filter);
		Player localPlayer = Player.m_localPlayer;
		if (identifyTypeConfig == null || localPlayer == null || items == null || items.Count == 0)
		{
			return null;
		}
		List<ItemDrop.ItemData> list = InventoryManagement.Instance.GetAllItems() ?? new List<ItemDrop.ItemData>();
		foreach (Tuple<ItemDrop.ItemData, int> item2 in items)
		{
			ItemDrop.ItemData item = item2.Item1;
			if (item == null || item2.Item2 <= 0 || !item.IsUnidentified() || item.m_stack < item2.Item2 || !list.Contains(item))
			{
				EpicLoot.LogWarning("Identify cancelled: a selected item is no longer available. Nothing was consumed.");
				EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
				return null;
			}
		}
		List<List<ItemDrop.ItemData>> list2 = new List<List<ItemDrop.ItemData>>();
		foreach (Tuple<ItemDrop.ItemData, int> item3 in items)
		{
			Heightmap.Biome biomeFromUnidentifiedItem = EnchantHelper.GetBiomeFromUnidentifiedItem(item3.Item1);
			List<LootTable> lootTablesForIdentifyStyle = GetLootTablesForIdentifyStyle(identifyTypeConfig, biomeFromUnidentifiedItem);
			List<ItemDrop.ItemData> list3 = LootRoller.RollLootNoTableWithSpecifics(localPlayer.transform.position, lootTablesForIdentifyStyle, item3.Item2, item3.Item1.GetRarity(), luckUpgradesRarity: true, 2, powerModifier);
			if (list3.Count != item3.Item2)
			{
				EpicLoot.LogWarningForce("Identify cancelled: " + item3.Item1.m_shared.m_name + " rolled " + $"{list3.Count} of {item3.Item2} items. Nothing was consumed. Check the identify " + "loot lists in enchantcosts.json and the loot tables they name.");
				return null;
			}
			list2.Add(list3);
		}
		List<InventoryItemListElement> identifyCostForCategory = GetIdentifyCostForCategory(filter, items, costModifier);
		if (!EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(identifyCostForCategory))
		{
			EpicLoot.LogWarning("Identify cancelled: the cost can no longer be paid. Nothing was consumed.");
			localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return null;
		}
		InventoryManagement.Payment payment = new InventoryManagement.Payment();
		List<ItemDrop.ItemData> list4 = new List<ItemDrop.ItemData>();
		for (int i = 0; i < items.Count; i++)
		{
			payment.Exact(items[i].Item1, items[i].Item2);
			list4.AddRange(list2[i]);
		}
		payment.Cost(identifyCostForCategory);
		return new PreparedIdentify
		{
			Payment = payment,
			Results = list4
		};
	}

	internal static List<InventoryItemListElement> GetPotentialItemRollsByCategory(string filter, List<ItemDrop.ItemData> itemsSelected, out bool hasLoot)
	{
		IdentifyTypeConfig identifyTypeConfig = SelectLootIdentifyDetails(filter);
		List<string> list = new List<string>();
		hasLoot = false;
		if (identifyTypeConfig == null || Player.m_localPlayer == null)
		{
			return new List<InventoryItemListElement>();
		}
		GatedItemTypeMode mode = ((!LootRoller.CheatDisableGating) ? EpicLoot.GetGatedItemTypeMode() : GatedItemTypeMode.Unlimited);
		List<Heightmap.Biome> list2 = new List<Heightmap.Biome>();
		foreach (ItemDrop.ItemData item in itemsSelected)
		{
			if (item == null || item.m_dropPrefab == null)
			{
				continue;
			}
			Heightmap.Biome biomeFromUnidentifiedItem = EnchantHelper.GetBiomeFromUnidentifiedItem(item);
			if (list2.Contains(biomeFromUnidentifiedItem))
			{
				continue;
			}
			List<LootTable> lootTablesForIdentifyStyle = GetLootTablesForIdentifyStyle(identifyTypeConfig, biomeFromUnidentifiedItem);
			list2.Add(biomeFromUnidentifiedItem);
			foreach (KeyValuePair<string, float> lootTableChance in LootRoller.GetLootTableChances(Player.m_localPlayer.transform.position, lootTablesForIdentifyStyle))
			{
				if (!list.Contains(lootTableChance.Key))
				{
					list.Add(lootTableChance.Key);
				}
			}
		}
		List<InventoryItemListElement> list3 = new List<InventoryItemListElement>();
		foreach (string item2 in list)
		{
			ObjectDB.instance.TryGetItemPrefab(item2, out var prefab);
			ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (!(itemDrop == null) && EpicLoot.CanBeMagicItem(itemDrop.m_itemData))
			{
				hasLoot = true;
				if (GatedItemTypeHelper.IsItemAvailableUngated(item2, mode))
				{
					list3.Add(new InventoryItemListElement
					{
						Item = itemDrop.m_itemData
					});
				}
			}
		}
		return list3;
	}

	internal static List<InventoryItemListElement> GetIdentifyCostForCategory(string filter, List<Tuple<ItemDrop.ItemData, int>> items, float costModifier = 1f)
	{
		if (items == null || items.Count == 0)
		{
			return new List<InventoryItemListElement>();
		}
		string text = null;
		foreach (KeyValuePair<string, IdentifyTypeConfig> identifyType in EnchantCostsHelper.Config.IdentifyTypes)
		{
			if (Localization.instance.Localize(identifyType.Value.Localization) == filter)
			{
				text = identifyType.Key;
				break;
			}
		}
		if (text == null)
		{
			text = EnchantCostsHelper.Config.IdentifyTypes.FirstOrDefault().Key;
			if (text == null)
			{
				EpicLoot.LogWarning("IdentifyTypes is not defined in the configurations!");
				return new List<InventoryItemListElement>();
			}
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (Tuple<ItemDrop.ItemData, int> item3 in items)
		{
			ItemDrop.ItemData item = item3.Item1;
			int item2 = item3.Item2;
			Heightmap.Biome biomeFromUnidentifiedItem = EnchantHelper.GetBiomeFromUnidentifiedItem(item);
			ItemRarity rarity = item.GetRarity();
			foreach (ItemAmountConfig identifyCost in EnchantCostsHelper.GetIdentifyCosts(text, rarity, biomeFromUnidentifiedItem))
			{
				if (dictionary.ContainsKey(identifyCost.Item))
				{
					dictionary[identifyCost.Item] += identifyCost.Amount * item2;
				}
				else
				{
					dictionary[identifyCost.Item] = identifyCost.Amount * item2;
				}
			}
		}
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		foreach (KeyValuePair<string, int> item4 in dictionary)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(item4.Key);
			if (prefab == null)
			{
				EpicLoot.LogWarning("Could not find identify cost item " + item4.Key + " in ObjectDB");
				continue;
			}
			ItemDrop.ItemData itemData = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
			itemData.m_dropPrefab = prefab.gameObject;
			int num = item4.Value;
			if (!float.IsNaN(costModifier))
			{
				num = Mathf.RoundToInt((float)num * costModifier);
			}
			if (num > 0)
			{
				itemData.m_stack = num;
				list.Add(new InventoryItemListElement
				{
					Item = itemData
				});
			}
		}
		return list;
	}

	internal static List<InventoryItemListElement> GetUnidentifiedItems()
	{
		return (from item in InventoryManagement.Instance.GetAllItems()
			where item.IsMagic() && item.IsUnidentified() && !ItemFavorites.IsProtected(item)
			select new InventoryItemListElement
			{
				Item = item
			}).ToList();
	}

	internal static List<InventoryItemListElement> GetAugmentableItems()
	{
		return (from item in InventoryManagement.Instance.GetEditableItems()
			where item.CanBeAugmented() && !item.IsRunestone() && !item.IsUnidentified()
			select new InventoryItemListElement
			{
				Item = item
			}).ToList();
	}

	internal static List<InventoryItemListElement> GetRuneModifyableItems(bool allowBound)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (Player.m_localPlayer == null)
		{
			return list;
		}
		List<ItemDrop.ItemData> boundItems = InventoryManagement.Instance.GetBoundItems();
		List<ItemDrop.ItemData> targetItems = GetTargetItems(allowBound || RuneExtractEditsItem());
		if (targetItems != null)
		{
			foreach (ItemDrop.ItemData item in targetItems)
			{
				if ((allowBound || ELConfig.ShowEquippedAndHotbarItemsInSacrificeTab.Value || ((item == null || !item.m_equipped) && !boundItems.Contains(item))) && (allowBound || GetRuneExtractMode() == RuneExtractMode.KeepItem || !ItemFavorites.IsProtected(item)) && item.IsMagic() && item.CanBeRunified() && !item.IsRunestone() && !item.IsUnidentified())
				{
					list.Add(new InventoryItemListElement
					{
						Item = item
					});
				}
			}
		}
		return list;
	}

	internal static List<InventoryItemListElement> GetApplyableRunesforItem(ItemDrop.ItemData item, string selectedEffect)
	{
		MagicItem magicItem = item.GetMagicItem();
		List<MagicItemEffect> effects = magicItem.GetEffects(selectedEffect);
		int ignoreEffectIndex = magicItem.Effects.FindIndex((MagicItemEffect x) => x.EffectType == selectedEffect);
		EpicLoot.Log("ME effects: " + string.Join(",", magicItem.Effects.Select((MagicItemEffect e) => e.EffectType).ToList()) + ", selected effect filter " + selectedEffect);
		if (effects.Count == 0)
		{
			return new List<InventoryItemListElement>();
		}
		List<MagicItemEffectDefinition> availableEffects = MagicItemEffectDefinitions.GetAvailableEffects(item, item.GetMagicItem(), ignoreEffectIndex, checklootroll: true, checkaugment: false, checkruneroll: true);
		List<string> availableEffectNames = availableEffects.Select((MagicItemEffectDefinition x) => x.Type).ToList();
		IEnumerable<ItemDrop.ItemData> enumerable = from itemData in InventoryManagement.Instance.GetAllItems()
			where itemData.IsMagic() && itemData.IsRunestone() && !ItemFavorites.IsProtected(itemData) && itemData.GetMagicItem().Effects.Any((MagicItemEffect e) => availableEffectNames.Contains(e.EffectType))
			select itemData;
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		foreach (ItemDrop.ItemData item2 in enumerable)
		{
			list.Add(new InventoryItemListElement
			{
				Item = item2,
				EnchantName = TooltipRenderer.RenderCompactEffects(item2.GetMagicItem())
			});
		}
		foreach (InventoryItemListElement item3 in list)
		{
			EpicLoot.Log("Rune item " + item3.Item.GetDecoratedName() + " has effects: " + string.Join(",", item3.Item.GetMagicItem().Effects.Select((MagicItemEffect e) => e.EffectType)));
		}
		return list;
	}

	internal static List<InventoryItemListElement> GetBlockedRunesForItem(ItemDrop.ItemData item, string selectedEffect, List<InventoryItemListElement> applyable)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		MagicItem magicItem = item?.GetMagicItem();
		int num = magicItem?.Effects.FindIndex((MagicItemEffect x) => x.EffectType == selectedEffect) ?? (-1);
		if (num < 0)
		{
			return list;
		}
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>(applyable.Select((InventoryItemListElement x) => x.Item));
		foreach (ItemDrop.ItemData allItem in InventoryManagement.Instance.GetAllItems())
		{
			if (hashSet.Contains(allItem) || !allItem.IsRunestone() || !allItem.IsMagic(out var magicItem2) || ItemFavorites.IsProtected(allItem))
			{
				continue;
			}
			List<MagicItemEffect> list2 = new List<MagicItemEffect>();
			foreach (MagicItemEffect effect in magicItem2.Effects)
			{
				if (MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef))
				{
					list2.AddRange(MagicItemEffectDefinitions.GetExclusiveBlockers(item, magicItem, num, effectDef, checklootroll: true, checkaugment: false, checkruneroll: true));
				}
			}
			if (list2.Count != 0)
			{
				string text = string.Join(", ", list2.Select((MagicItemEffect x) => MagicItem.GetEffectText(x, magicItem.Rarity, showRange: false)).Distinct());
				list.Add(new InventoryItemListElement
				{
					Item = allItem,
					EnchantName = TooltipRenderer.RenderCompactEffects(magicItem2),
					BlockedReason = Localization.instance.Localize("$mod_epicloot_rune_exclusivewith", text)
				});
			}
		}
		return list;
	}

	internal static bool TryGetSetExtractSource(ItemDrop.ItemData item, out LegendarySetInfo set)
	{
		set = null;
		if (item != null && !item.IsRunestone() && !item.IsUnidentified() && item.IsMagic(out var magicItem))
		{
			return UniqueLegendaryHelper.TryGetLegendarySetInfo(magicItem.SetID, out set);
		}
		return false;
	}

	internal static bool IsSetEtchTarget(ItemDrop.ItemData item)
	{
		if (item != null && EpicLoot.CanBeMagicItem(item) && !item.IsUnidentified() && item.IsMagic(out var magicItem) && string.IsNullOrEmpty(magicItem.LegendaryID))
		{
			return string.IsNullOrEmpty(magicItem.SetID);
		}
		return false;
	}

	internal static bool TryGetSetRuneSet(ItemDrop.ItemData rune, out LegendarySetInfo set)
	{
		set = null;
		if (rune != null && rune.IsSetRune())
		{
			return UniqueLegendaryHelper.TryGetLegendarySetInfo(rune.GetMagicItem().SetID, out set);
		}
		return false;
	}

	internal static bool TryResolveSetEtch(ItemDrop.ItemData target, ItemDrop.ItemData rune, out LegendarySetInfo set, out LegendaryInfo piece)
	{
		piece = null;
		if (!IsSetEtchTarget(target) || !TryGetSetRuneSet(rune, out set))
		{
			set = null;
			return false;
		}
		return UniqueLegendaryHelper.TryGetSetPieceForItem(set, target, target.GetMagicItem().Rarity, rune.GetMagicItem().LegendaryID, out piece);
	}

	internal static List<InventoryItemListElement> GetRuneSetExtractItems()
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (Player.m_localPlayer == null)
		{
			return list;
		}
		List<ItemDrop.ItemData> boundItems = InventoryManagement.Instance.GetBoundItems();
		foreach (ItemDrop.ItemData targetItem in GetTargetItems(SetExtractEditsItem()))
		{
			if ((ELConfig.ShowEquippedAndHotbarItemsInSacrificeTab.Value || ((targetItem == null || !targetItem.m_equipped) && !boundItems.Contains(targetItem))) && !ItemFavorites.IsProtected(targetItem) && TryGetSetExtractSource(targetItem, out var _))
			{
				list.Add(new InventoryItemListElement
				{
					Item = targetItem
				});
			}
		}
		return list;
	}

	internal static List<InventoryItemListElement> GetRuneSetEtchItems()
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (Player.m_localPlayer == null)
		{
			return list;
		}
		List<ItemDrop.ItemData> list2 = (from x in InventoryManagement.Instance.GetAllItems()
			where TryGetSetRuneSet(x, out var _) && !ItemFavorites.IsProtected(x)
			select x).ToList();
		if (list2.Count == 0)
		{
			return list;
		}
		foreach (ItemDrop.ItemData item in InventoryManagement.Instance.GetEditableItems())
		{
			if (IsSetEtchTarget(item) && list2.Any((ItemDrop.ItemData rune) => TryResolveSetEtch(item, rune, out var _, out var _)))
			{
				list.Add(new InventoryItemListElement
				{
					Item = item
				});
			}
		}
		return list;
	}

	internal static List<InventoryItemListElement> GetApplyableSetRunesForItem(ItemDrop.ItemData target)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (target == null)
		{
			return list;
		}
		foreach (ItemDrop.ItemData allItem in InventoryManagement.Instance.GetAllItems())
		{
			if (!ItemFavorites.IsProtected(allItem) && TryResolveSetEtch(target, allItem, out var set, out var piece))
			{
				list.Add(new InventoryItemListElement
				{
					Item = allItem,
					EnchantName = GetSetRuneRowName(allItem, set, piece)
				});
			}
		}
		return list;
	}

	private static string GetSetRuneRowName(ItemDrop.ItemData rune, LegendarySetInfo set, LegendaryInfo piece)
	{
		string rarityColor = EpicLoot.GetRarityColor(rune.GetMagicItem().Rarity);
		return Localization.instance.Localize("<color=" + rarityColor + ">" + set.Name + "</color>\n<color=#c0c0c0ff>→ " + piece.Name + "</color>");
	}

	internal static ItemDrop.ItemData BuildSetRune(ItemDrop.ItemData source)
	{
		if (!TryGetSetExtractSource(source, out var set))
		{
			return null;
		}
		MagicItem magicItem = source.GetMagicItem();
		ItemDrop.ItemData rune = CreateEtchedRunestone(magicItem.Rarity);
		if (rune == null)
		{
			return null;
		}
		MagicItem setRune = new MagicItem
		{
			Rarity = magicItem.Rarity,
			SetID = set.ID,
			LegendaryID = ((set.LegendaryIDs != null && set.LegendaryIDs.Contains(magicItem.LegendaryID)) ? magicItem.LegendaryID : null)
		};
		API.WithChangeReason("Rune", () =>
		{
			rune.SaveMagicItem(setRune);
		});
		return rune;
	}

	internal static RuneSetExtractMode GetRuneSetExtractMode()
	{
		return ELConfig.RuneSetExtractItemMode.Value;
	}

	internal static string GetRuneSetExtractWarningKey()
	{
		if (GetRuneSetExtractMode() != RuneSetExtractMode.DestroyItem)
		{
			return "$mod_epicloot_rune_setextract_warning_strip";
		}
		return "$mod_epicloot_rune_setextract_warning_destroy";
	}

	internal static void StripSetAfterExtract(ItemDrop.ItemData item)
	{
		MagicItem magicItem = item.GetMagicItem();
		if (magicItem != null)
		{
			magicItem.LegendaryID = null;
			magicItem.SetID = null;
			magicItem.DisplayName = MagicItemNames.GetNameForItem(item, magicItem);
			API.WithChangeReason("Rune", () =>
			{
				item.SaveMagicItem(magicItem);
			});
			InventoryManagement.Instance.CommitItemEdit(item);
			RefreshEquippedSetState(item);
		}
	}

	internal static MagicItem BuildSetEtchResult(ItemDrop.ItemData target, ItemDrop.ItemData rune)
	{
		if (!TryResolveSetEtch(target, rune, out var set, out var piece))
		{
			return null;
		}
		MagicItem? magicItem = JsonConvert.DeserializeObject<MagicItem>(JsonConvert.SerializeObject(target.GetMagicItem()));
		magicItem.LegendaryID = piece.ID;
		magicItem.SetID = set.ID;
		magicItem.DisplayName = piece.Name;
		return magicItem;
	}

	internal static void ApplySetEtch(ItemDrop.ItemData target, MagicItem result)
	{
		API.WithChangeReason("Rune", () =>
		{
			target.SaveMagicItem(result);
		});
		InventoryManagement.Instance.CommitItemEdit(target);
		RefreshEquippedSetState(target);
		Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Crafts);
		Gogan.LogEvent("Game", "SetRuneEtched", target.m_shared.m_name, 1L);
	}

	private static void RefreshEquippedSetState(ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			EquipmentEffectCache.Reset(localPlayer);
			if (localPlayer.IsItemEquiped(item))
			{
				Multiplayer_Player_Patch.WatchLegendaryEquipment_Player_Update_Patch.ForceResetVisEquipment(localPlayer, item);
				((Humanoid)localPlayer).SetupVisEquipment(((Humanoid)localPlayer).m_visEquipment, false);
				localPlayer.GetComponent<AbilityController>()?.UpdatePlayerAbilities();
				Multiplayer_Player_Patch.WatchMultiplayerMagicEffects_Player_Patch.UpdateRichesAndLuck(localPlayer);
			}
		}
	}

	internal static List<InventoryItemListElement> GetRuneExtractCost(ItemDrop.ItemData item, ItemRarity rarity, float costModifier)
	{
		return GetRuneCostElements(item, rarity, RuneActions.Extract, costModifier);
	}

	internal static List<InventoryItemListElement> GetRuneEtchCost(ItemDrop.ItemData item, ItemRarity rarity, float costModifier)
	{
		return GetRuneCostElements(item, rarity, RuneActions.Etch, costModifier);
	}

	internal static List<InventoryItemListElement> GetRuneSetExtractCost(ItemDrop.ItemData item, ItemRarity rarity, float costModifier)
	{
		return GetRuneCostElements(item, rarity, RuneActions.SetExtract, costModifier);
	}

	internal static List<InventoryItemListElement> GetRuneSetEtchCost(ItemDrop.ItemData item, ItemRarity rarity, float costModifier)
	{
		return GetRuneCostElements(item, rarity, RuneActions.SetEtch, costModifier);
	}

	private static List<InventoryItemListElement> GetRuneCostElements(ItemDrop.ItemData item, ItemRarity rarity, RuneActions operation, float costModifier)
	{
		return EnchantHelper.GetRuneCost(item, rarity, operation).Select((KeyValuePair<ItemDrop, int> entry) =>
		{
			ItemDrop.ItemData itemData = entry.Key.m_itemData.Clone();
			itemData.m_dropPrefab = entry.Key.gameObject;
			int num = entry.Value;
			if (!float.IsNaN(costModifier))
			{
				num = Mathf.RoundToInt((float)entry.Value * costModifier);
			}
			EpicLoot.Log($"Cost settings ({operation}): E:{entry.Value} modifier:{costModifier} result:{num}");
			itemData.m_stack = num;
			if (itemData.m_stack <= 0)
			{
				itemData.m_stack = 1;
			}
			return new InventoryItemListElement
			{
				Item = itemData
			};
		}).ToList();
	}

	private static ItemDrop.ItemData CreateEtchedRunestone(ItemRarity rarity)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab($"EtchedRunestone{rarity}");
		ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = prefab;
		return itemData;
	}

	internal static ItemDrop.ItemData BuildEnchantedRune(ItemDrop.ItemData selectedItem, int targetEnchant, float powerModifier)
	{
		MagicItemEffect magicItemEffect = selectedItem.GetMagicItem().Effects[targetEnchant];
		MagicItemEffect magicItemEffect2 = new MagicItemEffect(magicItemEffect.EffectType);
		if (float.IsNaN(magicItemEffect.EffectValue))
		{
			return null;
		}
		EpicLoot.Log($"Checking for EtchedRune{selectedItem.GetRarity()} with power " + $"{magicItemEffect.EffectValue} * {powerModifier} = {magicItemEffect2.EffectValue} to return");
		ItemDrop.ItemData newItem = CreateEtchedRunestone(selectedItem.GetRarity());
		if (newItem == null)
		{
			return null;
		}
		magicItemEffect2.EffectValue = GetRuneExtractValue(magicItemEffect, selectedItem.GetRarity(), powerModifier, out var _);
		MagicItem enchantmentsToRune = new MagicItem
		{
			Rarity = selectedItem.GetRarity(),
			Effects = new List<MagicItemEffect> { magicItemEffect2 }
		};
		API.WithChangeReason("Rune", () =>
		{
			newItem.SaveMagicItem(enchantmentsToRune);
		});
		return newItem;
	}

	internal static float GetRuneExtractValue(MagicItemEffect effect, ItemRarity rarity, float powerModifier, out bool capped)
	{
		capped = false;
		if (float.IsNaN(powerModifier) || powerModifier >= 999f || powerModifier <= 0f || MagicItemEffectDefinitions.IsValuelessEffect(effect.EffectType))
		{
			return effect.EffectValue;
		}
		float num = effect.EffectValue * powerModifier;
		MagicItemEffectDefinition.ValueDef valueDef = ((!MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef)) ? null : effectDef.ValuesPerRarity?.GetValueDefForRarity(rarity));
		if (valueDef != null && num > valueDef.MaxValue * powerModifier)
		{
			capped = true;
			num = valueDef.MaxValue * powerModifier;
		}
		return num;
	}

	internal static bool TryGetCappedRuneExtractText(ItemDrop.ItemData item, int index, float powerModifier, out string text)
	{
		text = null;
		MagicItem magicItem = item?.GetMagicItem();
		if (magicItem == null || index < 0 || index >= magicItem.Effects.Count)
		{
			return false;
		}
		MagicItemEffect magicItemEffect = magicItem.Effects[index];
		float runeExtractValue = GetRuneExtractValue(magicItemEffect, magicItem.Rarity, powerModifier, out var capped);
		if (!capped || !MagicItemEffectDefinitions.TryGet(magicItemEffect.EffectType, out var effectDef))
		{
			return false;
		}
		text = Localization.instance.Localize(MagicItem.GetEffectText(effectDef, runeExtractValue));
		return true;
	}

	internal static string GetSelectedEnchantmentNameByIndex(ItemDrop.ItemData selectedItem, int targetEnchant)
	{
		if (targetEnchant < 0 || targetEnchant >= selectedItem.GetMagicItem().Effects.Count)
		{
			EpicLoot.LogWarning($"Tried to get enchantment {targetEnchant} from item with only {selectedItem.GetMagicItem().Effects.Count} effects");
			return "invalid";
		}
		return selectedItem.GetMagicItem().Effects[targetEnchant].EffectType;
	}

	internal static RuneExtractMode GetRuneExtractMode()
	{
		return ELConfig.RuneExtractItemMode.Value;
	}

	internal static string GetRuneExtractWarningKey()
	{
		return GetRuneExtractMode() switch
		{
			RuneExtractMode.KeepItem => "$mod_epicloot_rune_extract_warning_keep",
			RuneExtractMode.ReduceEnchants => "$mod_epicloot_rune_extract_warning_reduce",
			RuneExtractMode.ReduceEnchantsAndRarity => "$mod_epicloot_rune_extract_warning_reduce_rarity",
			_ => "$mod_epicloot_rune_extract_warning_destroy",
		};
	}

	internal static void ReduceItemAfterRuneExtract(ItemDrop.ItemData item, int targetEnchant, bool reduceRarity)
	{
		MagicItem magicItem = item.GetMagicItem();
		if (magicItem == null || targetEnchant < 0 || targetEnchant >= magicItem.Effects.Count)
		{
			return;
		}
		ItemRarity rarity = magicItem.Rarity;
		magicItem.RemoveEffectAt(targetEnchant);
		if (reduceRarity && magicItem.Rarity > ItemRarity.Magic)
		{
			magicItem.Rarity--;
			foreach (MagicItemEffect effect in magicItem.Effects)
			{
				MagicItemEffectDefinition.ValueDef valueDef = (MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) ? effectDef.GetValuesForRarity(magicItem.Rarity) : null);
				if (valueDef != null && effect.EffectValue > valueDef.MaxValue)
				{
					effect.EffectValue = valueDef.MaxValue;
				}
			}
		}
		if (magicItem.Effects.Count == 0 && magicItem.SocketCount <= 0 && magicItem.Sockets.Count == 0)
		{
			item.RemoveMagicItem();
			API.RaiseMagicItemChanged(item, "Rune");
			InventoryManagement.Instance.CommitItemEdit(item);
			return;
		}
		bool flag = magicItem.Rarity == ItemRarity.Rare && targetEnchant < 2;
		if (string.IsNullOrEmpty(magicItem.LegendaryID) && ((magicItem.Rarity != rarity) | flag))
		{
			magicItem.DisplayName = MagicItemNames.GetNameForItem(item, magicItem);
		}
		API.WithChangeReason("Rune", () =>
		{
			item.SaveMagicItem(magicItem);
		});
		InventoryManagement.Instance.CommitItemEdit(item);
	}

	internal static bool CanRunifyEffect(MagicItem magicItem, int index)
	{
		if (magicItem != null && index >= 0 && index < magicItem.Effects.Count && MagicItemEffectDefinitions.TryGet(magicItem.Effects[index].EffectType, out var effectDef))
		{
			return effectDef.CanBeRunified;
		}
		return false;
	}

	internal static MagicItem BuildRuneEtchResult(ItemDrop.ItemData item, ItemDrop.ItemData rune, int enchantment)
	{
		MagicItem magicItem = item?.GetMagicItem();
		List<MagicItemEffect> list = rune?.GetMagicItem()?.Effects;
		if (magicItem == null || list == null || list.Count == 0 || enchantment < 0 || enchantment >= magicItem.Effects.Count)
		{
			return null;
		}
		MagicItem magicItem2 = JsonConvert.DeserializeObject<MagicItem>(JsonConvert.SerializeObject(magicItem));
		for (int i = 0; i < list.Count; i++)
		{
			MagicItemEffect effect = new MagicItemEffect(list[i].EffectType, list[i].EffectValue);
			if (i == 0)
			{
				SetEtchedEffect(magicItem2, enchantment, effect);
			}
			else if (magicItem2.Effects.Any((MagicItemEffect x) => x.EffectType == effect.EffectType))
			{
				int num = magicItem2.Effects.FindIndex((MagicItemEffect x) => x.EffectType == effect.EffectType && x.EffectValue < effect.EffectValue);
				if (num >= 0)
				{
					SetEtchedEffect(magicItem2, num, effect);
				}
			}
			else
			{
				magicItem2.Effects.Add(effect);
			}
		}
		return magicItem2;
	}

	private static void SetEtchedEffect(MagicItem magicItem, int index, MagicItemEffect effect)
	{
		magicItem.Effects[index] = effect;
		magicItem.TemperedEffectIndices.Remove(index);
	}

	internal static void ApplyRuneEtch(ItemDrop.ItemData item, MagicItem etchedMagicItem)
	{
		API.WithChangeReason("Rune", () =>
		{
			item.SaveMagicItem(etchedMagicItem);
		});
		InventoryManagement.Instance.CommitItemEdit(item);
		Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Crafts);
		Gogan.LogEvent("Game", "RuneEnhanced", item.m_shared.m_name, 1L);
	}

	internal static GameObject ShowRuneEtchSuccessDialog(ItemDrop.ItemData item)
	{
		CraftSuccessDialog craftSuccessDialog = CraftSuccessDialog.CreateForCurrentUI(EnchantingTableUI.instance.transform);
		craftSuccessDialog.Show(item);
		CenterDialog(craftSuccessDialog.transform);
		return craftSuccessDialog.gameObject;
	}

	internal static List<Tuple<string, bool>> GetEnchantmentEffects(ItemDrop.ItemData item, bool runecheck = false)
	{
		List<Tuple<string, bool>> list = new List<Tuple<string, bool>>();
		MagicItem magicItem = item?.GetMagicItem();
		if (magicItem != null)
		{
			ItemRarity rarity = magicItem.Rarity;
			List<MagicItemEffect> effects = magicItem.Effects;
			for (int i = 0; i < effects.Count; i++)
			{
				MagicItemEffect magicItemEffect = effects[i];
				bool flag = (runecheck ? CanRunifyEffect(magicItem, i) : (MagicItemEffectDefinitions.TryGet(magicItemEffect.EffectType, out var effectDef) && effectDef.CanBeAugmented));
				string augmentSelectorText = AugmentHelper.GetAugmentSelectorText(magicItem, i, effects, rarity);
				string rarityColor = EpicLoot.GetRarityColor(rarity);
				string text = (flag ? "FF" : "7F");
				augmentSelectorText = "<color=" + rarityColor + text + ">" + augmentSelectorText + "</color>";
				list.Add(new Tuple<string, bool>(augmentSelectorText, flag));
			}
		}
		return list;
	}

	internal static string GetAvailableAugmentEffects(ItemDrop.ItemData item, int augmentindex)
	{
		MagicItem magicItem = item?.GetMagicItem();
		if (magicItem == null)
		{
			return string.Empty;
		}
		string rarityColor = EpicLoot.GetRarityColor(magicItem.Rarity);
		List<MagicItemEffectDefinition> availableEffects = MagicItemEffectDefinitions.GetAvailableEffects(item, item.GetMagicItem(), augmentindex);
		float totalSelectionWeight = availableEffects.Sum((MagicItemEffectDefinition x) => x.SelectionWeight);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<color=" + rarityColor + ">");
		foreach (MagicItemEffectDefinition item2 in availableEffects)
		{
			MagicItemEffectDefinition.ValueDef valuesForRarity = item2.GetValuesForRarity(item.GetRarity());
			string selectionChancePrefix = GetSelectionChancePrefix(item2.SelectionWeight, totalSelectionWeight);
			stringBuilder.AppendLine("‣ " + selectionChancePrefix + MagicEffectRarity.Decorate(item2, MagicItem.GetEffectTextRange(item2, valuesForRarity), allowAnimation: true));
		}
		stringBuilder.Append("</color>");
		return stringBuilder.ToString();
	}

	internal static List<InventoryItemListElement> GetAugmentCost(ItemDrop.ItemData item, int augmentindex)
	{
		return AugmentHelper.GetAugmentCosts(item, augmentindex).Select((KeyValuePair<ItemDrop, int> x) =>
		{
			ItemDrop.ItemData itemData = x.Key.m_itemData.Clone();
			itemData.m_dropPrefab = x.Key.gameObject;
			itemData.m_stack = x.Value;
			return new InventoryItemListElement
			{
				Item = itemData
			};
		}).ToList();
	}

	internal static GameObject AugmentItem(ItemDrop.ItemData item, int augmentindex)
	{
		MagicItem magicItem = item?.GetMagicItem();
		if (magicItem == null)
		{
			return null;
		}
		magicItem.SetEffectAsAugmented(augmentindex);
		API.WithChangeReason("Augment", () =>
		{
			item.SaveMagicItem(magicItem);
		});
		InventoryManagement.Instance.CommitItemEdit(item);
		AugmentChoiceDialog augmentChoiceDialog = AugmentHelper.CreateAugmentChoiceDialog(useEnchantingUpgrades: true);
		augmentChoiceDialog.transform.SetParent(EnchantingTableUI.instance.transform);
		SetupUIAudioSources(augmentChoiceDialog.gameObject);
		CenterDialog(augmentChoiceDialog.transform);
		augmentChoiceDialog.Show(item, augmentindex, OnAugmentComplete);
		return augmentChoiceDialog.gameObject;
	}

	private static void OnAugmentComplete(ItemDrop.ItemData item, int effectIndex, MagicItemEffect newEffect)
	{
		MagicItem magicItem = item?.GetMagicItem();
		if (magicItem != null)
		{
			List<MagicItemEffect> effects = magicItem.GetEffects();
			MagicItemEffect magicItemEffect = ((effectIndex >= 0 && effectIndex < effects.Count) ? effects[effectIndex] : null);
			magicItem.ReplaceEffect(effectIndex, newEffect);
			if (magicItemEffect != null && EnchantCostsHelper.EffectIsDeprecated(magicItemEffect.EffectType))
			{
				magicItem.AugmentedEffectIndices.Remove(effectIndex);
			}
			if (magicItem.Rarity == ItemRarity.Rare && string.IsNullOrEmpty(magicItem.LegendaryID))
			{
				magicItem.DisplayName = MagicItemNames.GetNameForItem(item, magicItem);
			}
			API.WithChangeReason("Augment", () =>
			{
				item.SaveMagicItem(magicItem);
			});
			InventoryManagement.Instance.CommitItemEdit(item);
			Game.instance.GetPlayerProfile().IncrementStat(PlayerStatType.Crafts);
			Gogan.LogEvent("Game", "Augmented", item.m_shared.m_name, 1L);
			EquipmentEffectCache.Reset(Player.m_localPlayer);
		}
	}

	internal static List<InventoryItemListElement> GetDisenchantItems()
	{
		List<ItemDrop.ItemData> boundItems = InventoryManagement.Instance.GetBoundItems();
		return (from item in InventoryManagement.Instance.GetEditableItems()
			where !item.m_equipped && !item.IsRunestone() && (ELConfig.ShowEquippedAndHotbarItemsInSacrificeTab.Value || !boundItems.Contains(item))
			where item.CanBeDisenchanted() && !ItemFavorites.IsProtected(item)
			select new InventoryItemListElement
			{
				Item = item
			}).ToList();
	}

	internal static List<InventoryItemListElement> GetDisenchantCost(ItemDrop.ItemData item)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (item == null || !item.IsMagic() || item.IsUnidentified())
		{
			return list;
		}
		ItemRarity rarity = item.GetRarity();
		List<ItemAmountConfig> forRarity = EnchantCostsHelper.Config.DisenchantCosts.GetForRarity(rarity);
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Disenchant);
		int num = 0;
		if (!float.IsNaN(featureCurrentValue.Item2))
		{
			num = (int)featureCurrentValue.Item2;
		}
		foreach (ItemAmountConfig item2 in forRarity)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item2.Item);
			if (itemPrefab == null)
			{
				EpicLoot.LogWarning("Tried to add unknown item (" + item2.Item + ") to disenchant cost for item (" + item.m_shared.m_name + ")");
				continue;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null)
			{
				EpicLoot.LogWarning("Tried to add item without ItemDrop (" + item2.Item + ") to disenchant cost for item (" + item.m_shared.m_name + ")");
				continue;
			}
			int num2 = Mathf.Max(0, item2.Amount - num);
			if (num2 > 0)
			{
				ItemDrop.ItemData itemData = component.m_itemData.Clone();
				itemData.m_stack = num2;
				list.Add(new InventoryItemListElement
				{
					Item = itemData
				});
			}
		}
		return list;
	}

	internal static List<InventoryItemListElement> DisenchantItem(ItemDrop.ItemData item, out bool bonusRolled)
	{
		bonusRolled = false;
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		if (item.CanBeDisenchanted() && item.IsMagic(out var magicItem))
		{
			Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Disenchant);
			int num = 0;
			if (!float.IsNaN(featureCurrentValue.Item1))
			{
				num = (int)featureCurrentValue.Item1;
			}
			if (UnityEngine.Random.Range(0, 100) < num)
			{
				List<InventoryItemListElement> sacrificeProducts = GetSacrificeProducts(new List<Tuple<ItemDrop.ItemData, int>>
				{
					new Tuple<ItemDrop.ItemData, int>(item, 1)
				});
				bonusRolled = sacrificeProducts.Count > 0;
				list.AddRange(sacrificeProducts);
			}
			list.AddRange(ReclaimSockets(magicItem));
			float? durabilityFraction = ModifyDurability.GetDurabilityFraction(item);
			item.RemoveMagicItem();
			ModifyDurability.SetDurabilityFraction(item, durabilityFraction);
			API.RaiseMagicItemChanged(item, "Disenchant");
			InventoryManagement.Instance.CommitItemEdit(item);
		}
		return list;
	}

	internal static List<InventoryItemListElement> ReclaimSockets(MagicItem magicItem)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		foreach (SocketedEffect socket in magicItem.Sockets)
		{
			if (ShardSocketManager.GetRemovalPolicy(socket) != SocketRemoval.Locked)
			{
				ItemDrop.ItemData itemData = ShardSocketManager.ReconstructShardItem(socket);
				if (itemData != null)
				{
					list.Add(new InventoryItemListElement
					{
						Item = itemData
					});
				}
			}
		}
		return list;
	}
}
