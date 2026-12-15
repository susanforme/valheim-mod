using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Shared;

namespace Vapok.ItemManager;

internal class Item
{
	private class ItemConfig
	{
		public ConfigEntry<string>? craft;

		public ConfigEntry<string>? upgrade;

		public ConfigEntry<CraftingTable> table;

		public ConfigEntry<int> tableLevel;

		public ConfigEntry<string> customTable;

		public ConfigEntry<int>? maximumTableLevel;

		public ConfigEntry<Toggle> requireOneIngredient;

		public ConfigEntry<float> qualityResultAmountMultiplier;
	}

	private class TraderConfig
	{
		public ConfigEntry<Trader> trader;

		public ConfigEntry<uint> price;

		public ConfigEntry<uint> stack;

		public ConfigEntry<string> requiredGlobalKey;
	}

	private class RequirementQuality
	{
		public int quality;
	}

	private class ConfigurationManagerAttributes
	{
		public int? Order;

		public bool? Browsable;

		public string? Category;

		public Action<ConfigEntryBase>? CustomDrawer;

		public Action<IUguiDrawerScope>? CustomUguiDrawer;

		public Func<bool>? browsability;
	}

	public enum DamageModifier
	{
		Normal,
		Resistant,
		Weak,
		Immune,
		Ignore,
		VeryResistant,
		VeryWeak,
		None
	}

	private delegate void setDmgFunc(ref HitData.DamageTypes dmg, float value);

	private class SerializedRequirements
	{
		public readonly List<Requirement> Reqs;

		public SerializedRequirements(List<Requirement> reqs)
		{
			Reqs = reqs;
		}

		public SerializedRequirements(string reqs)
			: this(reqs.Split(new char[1] { ',' }).Select(delegate(string r)
			{
				string[] array = r.Split(new char[1] { ':' });
				int result;
				int result2;
				return new Requirement
				{
					itemName = array[0],
					amount = ((array.Length <= 1 || !int.TryParse(array[1], out result)) ? 1 : result),
					quality = ((array.Length > 2 && int.TryParse(array[2], out result2)) ? result2 : 0)
				};
			}).ToList())
		{
		}

		public override string ToString()
		{
			return string.Join(",", Reqs.Select((Requirement r) => $"{r.itemName}:{r.amount}"));
		}

		public static ItemDrop? fetchByName(ObjectDB objectDB, string name)
		{
			GameObject itemPrefab = objectDB.GetItemPrefab(name);
			ItemDrop obj = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
			if (obj == null)
			{
				LogManager.Log.Warning("The required item '" + name + "' does not exist.");
			}
			return obj;
		}

		public static Piece.Requirement[] toPieceReqs(ObjectDB objectDB, SerializedRequirements craft, SerializedRequirements upgrade)
		{
			Dictionary<string, Piece.Requirement> dictionary = craft.Reqs.Where((Requirement r) => r.itemName != "").ToDictionary((Requirement r) => r.itemName, delegate(Requirement r)
			{
				ItemDrop itemDrop3 = ResItem(r);
				return ((object)itemDrop3 == null) ? null : new Piece.Requirement
				{
					m_amount = (r.amountConfig?.Value ?? r.amount),
					m_resItem = itemDrop3,
					m_amountPerLevel = 0
				};
			});
			List<Piece.Requirement> list = dictionary.Values.Where((Piece.Requirement v) => v != null).ToList();
			foreach (Requirement item in upgrade.Reqs.Where((Requirement r) => r.itemName != ""))
			{
				if (item.quality > 0)
				{
					ItemDrop itemDrop = ResItem(item);
					if ((object)itemDrop != null)
					{
						Piece.Requirement requirement = new Piece.Requirement
						{
							m_resItem = itemDrop,
							m_amountPerLevel = (item.amountConfig?.Value ?? item.amount),
							m_amount = 0
						};
						list.Add(requirement);
						requirementQuality.Add(requirement, new RequirementQuality
						{
							quality = item.quality
						});
					}
					continue;
				}
				if (!dictionary.TryGetValue(item.itemName, out var value) || value == null)
				{
					ItemDrop itemDrop2 = ResItem(item);
					if ((object)itemDrop2 != null)
					{
						string itemName = item.itemName;
						Piece.Requirement obj = new Piece.Requirement
						{
							m_resItem = itemDrop2,
							m_amount = 0
						};
						Piece.Requirement requirement2 = obj;
						dictionary[itemName] = obj;
						value = requirement2;
						list.Add(value);
					}
				}
				if (value != null)
				{
					value.m_amountPerLevel = item.amountConfig?.Value ?? item.amount;
				}
			}
			return list.ToArray();
			ItemDrop? ResItem(Requirement r)
			{
				return fetchByName(objectDB, r.itemName);
			}
		}
	}

	private class SerializedDrop
	{
		public readonly List<DropTarget> Drops;

		public SerializedDrop(List<DropTarget> drops)
		{
			Drops = drops;
		}

		public SerializedDrop(string drops)
		{
			Drops = ((drops == "") ? ((IEnumerable<string>)Array.Empty<string>()) : ((IEnumerable<string>)drops.Split(new char[1] { ',' }))).Select(delegate(string r)
			{
				string[] array = r.Split(new char[1] { ':' });
				if (array.Length <= 2 || !int.TryParse(array[2], out var result))
				{
					result = 1;
				}
				if (array.Length <= 3 || !int.TryParse(array[3], out var result2))
				{
					result2 = result;
				}
				bool levelMultiplier = array.Length <= 4 || array[4] != "0";
				float result3;
				return new DropTarget
				{
					creature = array[0],
					chance = ((array.Length > 1 && float.TryParse(array[1], out result3)) ? result3 : 1f),
					min = result,
					max = result2,
					levelMultiplier = levelMultiplier
				};
			}).ToList();
		}

		public override string ToString()
		{
			return string.Join(",", Drops.Select((DropTarget r) => $"{r.creature}:{r.chance.ToString(CultureInfo.InvariantCulture)}:{r.min}:" + ((r.min == r.max) ? "" : $"{r.max}") + (r.levelMultiplier ? "" : ":0")));
		}

		private static Character? fetchByName(ZNetScene netScene, string name)
		{
			GameObject prefab = netScene.GetPrefab(name);
			Character obj = ((prefab != null) ? prefab.GetComponent<Character>() : null);
			if (obj == null)
			{
				LogManager.Log.Debug("The drop target character '" + name + "' does not exist.");
			}
			return obj;
		}

		public Dictionary<Character, CharacterDrop.Drop> toCharacterDrops(ZNetScene netScene, GameObject item, bool adjustLevel = false, bool adjustScaling = false)
		{
			Dictionary<Character, CharacterDrop.Drop> dictionary = new Dictionary<Character, CharacterDrop.Drop>();
			foreach (DropTarget drop in Drops)
			{
				Character character = fetchByName(netScene, drop.creature);
				if ((object)character != null)
				{
					dictionary[character] = new CharacterDrop.Drop
					{
						m_prefab = item,
						m_amountMin = drop.min,
						m_amountMax = drop.max,
						m_chance = drop.chance,
						m_levelMultiplier = adjustLevel,
						m_dontScale = !adjustScaling
					};
				}
			}
			return dictionary;
		}
	}

	private static bool _initialized = false;

	private static readonly List<Item> registeredItems = new List<Item>();

	private static readonly Dictionary<ItemDrop, Item> itemDropMap = new Dictionary<ItemDrop, Item>();

	private static Dictionary<Item, Dictionary<string, List<Recipe>>> activeRecipes = new Dictionary<Item, Dictionary<string, List<Recipe>>>();

	private static Dictionary<Recipe, ConfigEntryBase?> hiddenCraftRecipes = new Dictionary<Recipe, ConfigEntryBase>();

	private static Dictionary<Recipe, ConfigEntryBase?> hiddenUpgradeRecipes = new Dictionary<Recipe, ConfigEntryBase>();

	private static Dictionary<Item, Dictionary<string, ItemConfig>> itemCraftConfigs = new Dictionary<Item, Dictionary<string, ItemConfig>>();

	private static Dictionary<Item, ConfigEntry<string>> itemDropConfigs = new Dictionary<Item, ConfigEntry<string>>();

	private static Dictionary<Item, ConfigEntry<bool>> itemDropEnabledConfig = new Dictionary<Item, ConfigEntry<bool>>();

	private static Dictionary<Item, ConfigEntry<bool>> itemDropScalingConfig = new Dictionary<Item, ConfigEntry<bool>>();

	private static Dictionary<Item, ConfigEntry<bool>> itemDropLevelingConfig = new Dictionary<Item, ConfigEntry<bool>>();

	private Dictionary<CharacterDrop, CharacterDrop.Drop> characterDrops = new Dictionary<CharacterDrop, CharacterDrop.Drop>();

	private readonly Dictionary<ConfigEntryBase, Action> statsConfigs = new Dictionary<ConfigEntryBase, Action>();

	private static readonly ConditionalWeakTable<Piece.Requirement, RequirementQuality> requirementQuality = new ConditionalWeakTable<Piece.Requirement, RequirementQuality>();

	public string SectionName = string.Empty;

	public static Configurability DefaultConfigurability = Configurability.Full;

	public Configurability? Configurable;

	private Configurability configurationVisible = Configurability.Full;

	private TraderConfig? traderConfig;

	public readonly GameObject Prefab;

	[Description("Specifies the maximum required crafting station level to upgrade and repair the item.\nDefault is calculated from crafting station level and maximum quality.")]
	public int MaximumRequiredStationLevel = int.MaxValue;

	[Description("Assigns the item as a drop item to a creature.\nUses a creature name, a drop chance and a minimum and maximum amount.")]
	public readonly DropTargets DropsFrom = new DropTargets();

	[Description("Configures whether the item can be bought at the trader.\nDon't forget to set cost to something above 0 or the item will be sold for free.")]
	public readonly Trade Trade = new Trade();

	internal List<Conversion> Conversions = new List<Conversion>();

	internal List<Smelter.ItemConversion> conversions = new List<Smelter.ItemConversion>();

	public Dictionary<string, ItemRecipe> Recipes = new Dictionary<string, ItemRecipe>();

	private static object? configManager;

	private Configurability configurability => Configurable ?? DefaultConfigurability;

	[Description("Specifies the resources needed to craft the item.\nUse .Add to add resources with their internal ID and an amount.\nUse one .Add for each resource type the item should need.")]
	public RequiredResourceList RequiredItems => this[""].RequiredItems;

	[Description("Specifies the resources needed to upgrade the item.\nUse .Add to add resources with their internal ID and an amount. This amount will be multipled by the item quality level.\nUse one .Add for each resource type the upgrade should need.")]
	public RequiredResourceList RequiredUpgradeItems => this[""].RequiredUpgradeItems;

	[Description("Specifies the crafting station needed to craft the item.\nUse .Add to add a crafting station, using the CraftingTable enum and a minimum level for the crafting station.\nUse one .Add for each crafting station.")]
	public CraftingStationList Crafting => this[""].Crafting;

	[Description("Specifies a config entry which toggles whether a recipe is active.")]
	public ConfigEntryBase? RecipeIsActive
	{
		get
		{
			return this[""].RecipeIsActive;
		}
		set
		{
			this[""].RecipeIsActive = value;
		}
	}

	[Description("Specifies the number of items that should be given to the player with a single craft of the item.\nDefaults to 1.")]
	public int CraftAmount
	{
		get
		{
			return this[""].CraftAmount;
		}
		set
		{
			this[""].CraftAmount = value;
		}
	}

	public bool RequireOnlyOneIngredient
	{
		get
		{
			return this[""].RequireOnlyOneIngredient;
		}
		set
		{
			this[""].RequireOnlyOneIngredient = value;
		}
	}

	public float QualityResultAmountMultiplier
	{
		get
		{
			return this[""].QualityResultAmountMultiplier;
		}
		set
		{
			this[""].QualityResultAmountMultiplier = value;
		}
	}

	public ItemRecipe this[string name]
	{
		get
		{
			if (Recipes.TryGetValue(name, out ItemRecipe value))
			{
				return value;
			}
			return Recipes[name] = new ItemRecipe();
		}
	}

	private static BaseUnityPlugin plugin => AllInOne.ExtensionSettings.Host;

	public static void Init()
	{
		if (!_initialized)
		{
			_initialized = true;
		}
	}

	public Item(string assetBundleFileName, string prefabName, string folderName = "assets")
		: this(PrefabManager.RegisterAssetBundle(assetBundleFileName, folderName), prefabName)
	{
	}

	public Item(AssetBundle bundle, string prefabName)
		: this(PrefabManager.RegisterPrefab(bundle, prefabName, addToObjectDb: true), skipRegistering: true)
	{
	}

	public Item(GameObject prefab, bool skipRegistering = false)
	{
		if (prefab == null)
		{
			LogManager.Log?.Warning("Attempted to initialize Item with a null prefab.");
			Prefab = null;
			return;
		}
		if (!skipRegistering)
		{
			PrefabManager.RegisterPrefab(prefab, addToObjectDb: true);
		}
		Prefab = prefab;
		registeredItems.Add(this);
		ItemDrop component = Prefab.GetComponent<ItemDrop>();
		if (component != null)
		{
			itemDropMap[component] = this;
			if (component.m_itemData != null)
			{
				component.m_itemData.m_dropPrefab = Prefab;
			}
		}
	}

	public void ToggleConfigurationVisibility(Configurability visible)
	{
		configurationVisible = visible;
		if (itemDropConfigs.TryGetValue(this, out ConfigEntry<string> value))
		{
			Toggle(value, Configurability.Drop);
		}
		if (itemCraftConfigs.TryGetValue(this, out Dictionary<string, ItemConfig> value2))
		{
			foreach (ItemConfig value3 in value2.Values)
			{
				ToggleObj(value3, Configurability.Recipe);
			}
		}
		foreach (Conversion conversion in Conversions)
		{
			if (conversion.config != null)
			{
				ToggleObj(conversion.config, Configurability.Recipe);
			}
		}
		foreach (KeyValuePair<ConfigEntryBase, Action> statsConfig in statsConfigs)
		{
			Toggle(statsConfig.Key, Configurability.Stats);
			if ((visible & Configurability.Stats) != Configurability.Disabled)
			{
				statsConfig.Value();
			}
		}
		reloadConfigDisplay();
		void Toggle(ConfigEntryBase cfg, Configurability check)
		{
			object[] tags = cfg.Description.Tags;
			for (int i = 0; i < tags.Length; i++)
			{
				if (tags[i] is ConfigurationManagerAttributes configurationManagerAttributes)
				{
					configurationManagerAttributes.Browsable = (visible & check) != Configurability.Disabled && (configurationManagerAttributes.browsability == null || configurationManagerAttributes.browsability());
				}
			}
		}
		void ToggleObj(object obj, Configurability check)
		{
			FieldInfo[] fields = obj.GetType().GetFields();
			for (int i = 0; i < fields.Length; i++)
			{
				if (fields[i].GetValue(obj) is ConfigEntryBase cfg)
				{
					Toggle(cfg, check);
				}
			}
		}
	}

	internal static void reloadConfigDisplay()
	{
		object obj = configManager?.GetType().GetProperty("DisplayingWindow").GetValue(configManager);
		if (obj is bool && (bool)obj)
		{
			configManager.GetType().GetMethod("BuildSettingList").Invoke(configManager, Array.Empty<object>());
		}
	}

	private void UpdateItemTableConfig(string recipeKey, CraftingTable table, string customTableValue)
	{
		if (activeRecipes.ContainsKey(this) && activeRecipes[this].TryGetValue(recipeKey, out List<Recipe> value))
		{
			value.First().m_enabled = table != CraftingTable.Disabled;
			switch (table)
			{
			case CraftingTable.Disabled:
			case CraftingTable.Inventory:
				value.First().m_craftingStation = null;
				break;
			case CraftingTable.Custom:
			{
				GameObject prefab2 = ZNetScene.instance.GetPrefab(customTableValue);
				value.First().m_craftingStation = ((prefab2 != null) ? prefab2.GetComponent<CraftingStation>() : null);
				break;
			}
			default:
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(getInternalName(table));
				value.First().m_craftingStation = ((prefab != null) ? prefab.GetComponent<CraftingStation>() : null);
				break;
			}
			}
		}
	}

	private void UpdateCraftConfig(string recipeKey, SerializedRequirements craftRequirements, SerializedRequirements upgradeRequirements)
	{
		if (!ObjectDB.instance || !activeRecipes.ContainsKey(this) || !activeRecipes[this].TryGetValue(recipeKey, out List<Recipe> value))
		{
			return;
		}
		foreach (Recipe item in value)
		{
			AllInOne.CommunityPatch.RecipeIndex.ResourcesChanged();
			item.m_resources = SerializedRequirements.toPieceReqs(ObjectDB.instance, craftRequirements, upgradeRequirements);
		}
	}

	private static bool bound;
	internal static void Patch_FejdStartup()
	{
		if (bound) return;
		bound = true;
		Type type = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "ConfigurationManager")?.GetType("ConfigurationManager.ConfigurationManager");
		configManager = ((type == null) ? null : Chainloader.ManagerObject.GetComponent(type));
		if (DefaultConfigurability != Configurability.Disabled)
		{
			bool saveOnConfigSet = plugin.Config.SaveOnConfigSet;
			plugin.Config.SaveOnConfigSet = false;
			foreach (Item item3 in registeredItems.Where((Item i) => i.configurability != Configurability.Disabled))
			{
				Item item = item3;
				string text = (string.IsNullOrEmpty(item.SectionName) ? item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_name : item.SectionName);
				string englishName = new Regex("['[\"\\]]").Replace(AllInOne.ExtensionSettings.BagSection(text), "").Trim();
				string localizedName = Localization.instance?.Localize(text)?.Trim() ?? englishName;
				int order = 0;
				if ((item.configurability & Configurability.Recipe) != Configurability.Disabled)
				{
					itemCraftConfigs[item] = new Dictionary<string, ItemConfig>();
					foreach (string item4 in item.Recipes.Keys.DefaultIfEmpty(""))
					{
						string configKey = item4;
						string text2 = ((configKey == "") ? "" : (" (" + configKey + ")"));
						if (configKey == "" && item.Configurable.HasValue && item.Crafting.Stations.Count == 0)
						{
							item.Crafting.Add(CraftingTable.Disabled, 1);
						}
						if (!item.Recipes.ContainsKey(configKey) || item.Recipes[configKey].Crafting.Stations.Count <= 0)
						{
							continue;
						}
						ItemConfig itemConfig2 = (itemCraftConfigs[item][configKey] = new ItemConfig());
						ItemConfig cfg = itemConfig2;
						List<ConfigurationManagerAttributes> hideWhenNoneAttributes = new List<ConfigurationManagerAttributes>();
						ConfigSyncBase.SyncedConfig(englishName, "Crafting Station" + text2, item.Recipes[configKey].Crafting.Stations.First().Table, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							Browsable = ((item.configurationVisible & Configurability.Recipe) != 0),
							Category = localizedName
						}), ref cfg.table);
						ConfigurationManagerAttributes customTableAttributes = new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							browsability = CustomTableBrowsability,
							Browsable = (CustomTableBrowsability() && (item.configurationVisible & Configurability.Recipe) != 0),
							Category = localizedName
						};
						ConfigSyncBase.SyncedConfig(englishName, "Custom Crafting Station" + text2, item.Recipes[configKey].Crafting.Stations.First().custom ?? "", new ConfigDescription(string.Empty, null, customTableAttributes), ref cfg.customTable);
						cfg.table.SettingChanged += TableConfigChanged;
						cfg.customTable.SettingChanged += TableConfigChanged;
						ConfigurationManagerAttributes configurationManagerAttributes = new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							browsability = TableLevelBrowsability,
							Browsable = (TableLevelBrowsability() && (item.configurationVisible & Configurability.Recipe) != 0),
							Category = localizedName
						};
						hideWhenNoneAttributes.Add(configurationManagerAttributes);
						ConfigSyncBase.SyncedConfig(englishName, "Crafting Station Level" + text2, item.Recipes[configKey].Crafting.Stations.First().level, new ConfigDescription(string.Empty, null, configurationManagerAttributes), ref cfg.tableLevel);
						cfg.tableLevel.SettingChanged += delegate
						{
							if (activeRecipes.ContainsKey(item) && activeRecipes[item].TryGetValue(configKey, out List<Recipe> value))
							{
								value.First().m_minStationLevel = cfg.tableLevel.Value;
							}
						};
						if (item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxQuality > 1)
						{
							ConfigSyncBase.SyncedConfig(englishName, "Maximum Crafting Station Level" + text2, (item.MaximumRequiredStationLevel == int.MaxValue) ? (item.Recipes[configKey].Crafting.Stations.First().level + item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxQuality - 1) : item.MaximumRequiredStationLevel, new ConfigDescription(string.Empty, null, configurationManagerAttributes), ref cfg.maximumTableLevel);
						}
						ConfigSyncBase.SyncedConfig(englishName, "Require only one resource" + text2, item.Recipes[configKey].RequireOnlyOneIngredient ? Toggle.On : Toggle.Off, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							browsability = TableLevelBrowsability,
							Browsable = (TableLevelBrowsability() && (item.configurationVisible & Configurability.Recipe) != 0),
							Category = localizedName
						}), ref cfg.requireOneIngredient);
						ConfigurationManagerAttributes qualityResultAttributes = new ConfigurationManagerAttributes
						{
							Order = (order -= 1),
							browsability = QualityResultBrowsability,
							Browsable = (QualityResultBrowsability() && (item.configurationVisible & Configurability.Recipe) != 0),
							Category = localizedName
						};
						cfg.requireOneIngredient.SettingChanged += delegate
						{
							if (activeRecipes.ContainsKey(item) && activeRecipes[item].TryGetValue(configKey, out List<Recipe> value))
							{
								foreach (Recipe item5 in value)
								{
									item5.m_requireOnlyOneIngredient = cfg.requireOneIngredient.Value == Toggle.On;
								}
							}
							qualityResultAttributes.Browsable = QualityResultBrowsability();
							reloadConfigDisplay();
						};
						ConfigSyncBase.SyncedConfig(englishName, "Quality Multiplier" + text2, item.Recipes[configKey].QualityResultAmountMultiplier, new ConfigDescription(string.Empty, null, qualityResultAttributes), ref cfg.qualityResultAmountMultiplier);
						cfg.qualityResultAmountMultiplier.SettingChanged += delegate
						{
							if (activeRecipes.ContainsKey(item) && activeRecipes[item].TryGetValue(configKey, out List<Recipe> value))
							{
								foreach (Recipe item6 in value)
								{
									item6.m_qualityResultAmountMultiplier = cfg.qualityResultAmountMultiplier.Value;
								}
							}
						};
						if ((!item.Recipes[configKey].RequiredItems.Free || item.Recipes[configKey].RequiredItems.Requirements.Count > 0) && item.Recipes[configKey].RequiredItems.Requirements.All((Requirement r) => r.amountConfig == null))
						{
							cfg.craft = itemConfig("Crafting Costs" + text2, new SerializedRequirements(item.Recipes[configKey].RequiredItems.Requirements).ToString(), "Item costs to craft " + englishName, isUpgrade: false);
						}
						ItemDrop component = item.Prefab.GetComponent<ItemDrop>();
						if (component != null && component.m_itemData.m_shared.m_maxQuality > 1 && (!item.Recipes[configKey].RequiredUpgradeItems.Free || item.Recipes[configKey].RequiredUpgradeItems.Requirements.Count > 0) && item.Recipes[configKey].RequiredUpgradeItems.Requirements.All((Requirement r) => r.amountConfig == null))
						{
							cfg.upgrade = itemConfig("Upgrading Costs" + text2, new SerializedRequirements(item.Recipes[configKey].RequiredUpgradeItems.Requirements).ToString(), "Item costs per level to upgrade " + englishName, isUpgrade: true);
						}
						if (cfg.craft != null)
						{
							cfg.craft.SettingChanged += ConfigChanged;
						}
						if (cfg.upgrade != null)
						{
							cfg.upgrade.SettingChanged += ConfigChanged;
						}
						void ConfigChanged(object o, EventArgs e)
						{
							item.UpdateCraftConfig(configKey, new SerializedRequirements(cfg.craft?.Value ?? ""), new SerializedRequirements(cfg.upgrade?.Value ?? ""));
						}
						bool CustomTableBrowsability()
						{
							return cfg.table.Value == CraftingTable.Custom;
						}
						bool ItemBrowsability()
						{
							return cfg.table.Value != CraftingTable.Disabled;
						}
						bool QualityResultBrowsability()
						{
							return cfg.requireOneIngredient.Value == Toggle.On;
						}
						void TableConfigChanged(object o, EventArgs e)
						{
							item.UpdateItemTableConfig(configKey, cfg.table.Value, cfg.customTable.Value);
							customTableAttributes.Browsable = cfg.table.Value == CraftingTable.Custom;
							foreach (ConfigurationManagerAttributes item7 in hideWhenNoneAttributes)
							{
								item7.Browsable = cfg.table.Value != CraftingTable.Disabled;
							}
							reloadConfigDisplay();
						}
						bool TableLevelBrowsability()
						{
							return cfg.table.Value != CraftingTable.Disabled;
						}
						ConfigEntry<string> itemConfig(string name, string value, string desc, bool isUpgrade)
						{
							ConfigEntry<string> itemCfg = null;
							ConfigurationManagerAttributes configurationManagerAttributes3 = new ConfigurationManagerAttributes
							{
								CustomDrawer = drawRequirementsConfigTable(item, isUpgrade),
								CustomUguiDrawer = delegate(IUguiDrawerScope ui)
								{
									DrawRequirementsConfigTableUgui(ui, itemCfg);
								},
								Order = (order -= 1),
								browsability = ItemBrowsability,
								Browsable = (ItemBrowsability() && (item.configurationVisible & Configurability.Recipe) != 0),
								Category = localizedName
							};
							hideWhenNoneAttributes.Add(configurationManagerAttributes3);
							ConfigSyncBase.SyncedConfig(englishName, name, value, new ConfigDescription(string.Empty, null, configurationManagerAttributes3), ref itemCfg);
							return itemCfg;
						}
					}
					if ((item.configurability & Configurability.Drop) != Configurability.Disabled)
					{
						ConfigEntry<bool> dropsEnabledConfig = null;
						ConfigSyncBase.SyncedConfig(englishName, "Drops Enabled", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Drop) != 0)
						}), ref dropsEnabledConfig);
						itemDropEnabledConfig[item] = dropsEnabledConfig;
						ConfigEntry<string> dropConfig = null;
						ConfigurationManagerAttributes configurationManagerAttributes2 = new ConfigurationManagerAttributes
						{
							CustomDrawer = drawDropsConfigTable,
							CustomUguiDrawer = delegate(IUguiDrawerScope ui)
							{
								DrawDropsConfigTableUgui(ui, dropConfig);
							},
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Drop) != 0)
						};
						ConfigSyncBase.SyncedConfig(englishName, "Drops from", new SerializedDrop(item.DropsFrom.Drops).ToString(), new ConfigDescription(string.Empty, null, configurationManagerAttributes2), ref dropConfig);
						itemDropConfigs[item] = dropConfig;
						ConfigEntry<bool> configEntry = null;
						ConfigSyncBase.SyncedConfig(englishName, "Adjust Drop Count By Level", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Drop) != 0)
						}), ref configEntry);
						itemDropLevelingConfig[item] = configEntry;
						ConfigEntry<bool> configEntry2 = null;
						ConfigSyncBase.SyncedConfig(englishName, "Adjust Drop Count by World Scaling", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Drop) != 0)
						}), ref configEntry2);
						itemDropScalingConfig[item] = configEntry2;
						dropsEnabledConfig.SettingChanged += delegate
						{
							item.UpdateCharacterDrop(dropsEnabledConfig.Value);
						};
						configEntry2.SettingChanged += delegate
						{
							item.UpdateCharacterDrop(dropsEnabledConfig.Value);
						};
						configEntry.SettingChanged += delegate
						{
							item.UpdateCharacterDrop(dropsEnabledConfig.Value);
						};
						dropConfig.SettingChanged += delegate
						{
							item.UpdateCharacterDrop(dropsEnabledConfig.Value);
						};
						item.UpdateCharacterDrop(dropsEnabledConfig.Value);
					}
					for (int num = 0; num < item.Conversions.Count; num++)
					{
						string text3 = ((item.Conversions.Count > 1) ? $"{num + 1}. " : "");
						Conversion conversion = item.Conversions[num];
						conversion.config = new Conversion.ConversionConfig();
						int index = num;
						ConfigSyncBase.SyncedConfig(englishName, text3 + "Conversion Input Item", conversion.Input, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Recipe) != 0)
						}), ref conversion.config.input);
						conversion.config.input.SettingChanged += delegate
						{
							if (index < item.conversions.Count)
							{
								ObjectDB instance = ObjectDB.instance;
								if ((object)instance != null)
								{
									ItemDrop itemDrop = SerializedRequirements.fetchByName(instance, conversion.config.input.Value);
									item.conversions[index].m_from = itemDrop;
									UpdatePiece();
								}
							}
						};
						ConfigSyncBase.SyncedConfig(englishName, text3 + "Conversion Piece", conversion.Piece, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Recipe) != 0)
						}), ref conversion.config.piece);
						conversion.config.piece.SettingChanged += delegate
						{
							UpdatePiece();
						};
						ConfigSyncBase.SyncedConfig(englishName, text3 + "Conversion Custom Piece", conversion.customPiece ?? "", new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
						{
							Category = localizedName,
							Browsable = ((item.configurationVisible & Configurability.Recipe) != 0)
						}), ref conversion.config.customPiece);
						conversion.config.customPiece.SettingChanged += delegate
						{
							UpdatePiece();
						};
						void UpdatePiece()
						{
							if (index < item.conversions.Count && (bool)ZNetScene.instance)
							{
								string text4 = ((conversion.config.piece.Value == ConversionPiece.Disabled) ? null : ((conversion.config.piece.Value == ConversionPiece.Custom) ? conversion.config.customPiece.Value : getInternalName(conversion.config.piece.Value)));
								string activePiece = conversion.config.activePiece;
								if (conversion.config.activePiece != null)
								{
									GameObject prefab = ZNetScene.instance.GetPrefab(conversion.config.activePiece);
									Smelter smelter = ((prefab != null) ? prefab.GetComponent<Smelter>() : null);
									if (smelter != null)
									{
										int num4 = smelter.m_conversion.IndexOf(item.conversions[index]);
										if (num4 >= 0)
										{
											Smelter[] array2 = Resources.FindObjectsOfTypeAll<Smelter>();
											foreach (Smelter smelter2 in array2)
											{
												if (smelter2 != null && Utils.GetPrefabName(smelter2.gameObject) == activePiece)
												{
													smelter2.m_conversion.RemoveAt(num4);
												}
											}
											smelter.m_conversion.RemoveAt(num4);
										}
									}
									conversion.config.activePiece = null;
								}
								if (item.conversions[index].m_from != null && conversion.config.piece.Value != ConversionPiece.Disabled)
								{
									GameObject prefab2 = ZNetScene.instance.GetPrefab(text4);
									if (prefab2 != null && prefab2.GetComponent<Smelter>() != null)
									{
										conversion.config.activePiece = text4;
										Smelter[] array2 = Resources.FindObjectsOfTypeAll<Smelter>();
										foreach (Smelter smelter3 in array2)
										{
											if (smelter3 != null && Utils.GetPrefabName(smelter3.gameObject) == text4)
											{
												smelter3.m_conversion.Add(item.conversions[index]);
											}
										}
									}
								}
							}
						}
					}
				}
				if ((item.configurability & Configurability.Stats) != Configurability.Disabled)
				{
					item.statsConfigs.Clear();
					ItemDrop.ItemData.SharedData shared = item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
					ItemDrop.ItemData.ItemType itemType = shared.m_itemType;
					statcfg<float>("Weight", "Weight of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_weight, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
					{
						sharedData.m_weight = value;
					});
					statcfg<int>("Trader Value", "Trader value of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_value, delegate(ItemDrop.ItemData.SharedData sharedData, int value)
					{
						sharedData.m_value = value;
					});
					bool flag;
					switch (itemType)
					{
					case ItemDrop.ItemData.ItemType.OneHandedWeapon:
					case ItemDrop.ItemData.ItemType.Bow:
					case ItemDrop.ItemData.ItemType.Shield:
					case ItemDrop.ItemData.ItemType.Helmet:
					case ItemDrop.ItemData.ItemType.Chest:
					case ItemDrop.ItemData.ItemType.Legs:
					case ItemDrop.ItemData.ItemType.Hands:
					case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
					case ItemDrop.ItemData.ItemType.Shoulder:
					case ItemDrop.ItemData.ItemType.Tool:
					case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						statcfg<float>("Durability", "Durability of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_maxDurability, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_maxDurability = value;
						});
						statcfg<float>("Durability per Level", "Durability gain per level of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_durabilityPerLevel, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_durabilityPerLevel = value;
						});
						statcfg<float>("Movement Speed Modifier", "Movement speed modifier of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_movementModifier, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_movementModifier = value;
						});
					}
					if (((uint)(itemType - 3) <= 2u || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft) ? true : false)
					{
						statcfg<float>("Block Armor", "Block armor of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_blockPower, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_blockPower = value;
						});
						statcfg<float>("Block Armor per Level", "Block armor per level for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_blockPowerPerLevel, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_blockPowerPerLevel = value;
						});
						statcfg<float>("Block Force", "Block force of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_deflectionForce, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_deflectionForce = value;
						});
						statcfg<float>("Block Force per Level", "Block force per level for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_deflectionForcePerLevel, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_deflectionForcePerLevel = value;
						});
						statcfg<float>("Parry Bonus", "Parry bonus of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_timedBlockBonus, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_timedBlockBonus = value;
						});
					}
					else if (((uint)(itemType - 6) <= 1u || (uint)(itemType - 11) <= 1u || itemType == ItemDrop.ItemData.ItemType.Shoulder) ? true : false)
					{
						statcfg<float>("Armor", "Armor of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_armor, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_armor = value;
						});
						statcfg<float>("Armor per Level", "Armor per level for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_armorPerLevel, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_armorPerLevel = value;
						});
					}
					Skills.SkillType skillType = shared.m_skillType;
					if (skillType == Skills.SkillType.Axes || skillType == Skills.SkillType.Pickaxes)
					{
						statcfg<int>("Tool tier", "Tool tier of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_toolTier, delegate(ItemDrop.ItemData.SharedData sharedData, int value)
						{
							sharedData.m_toolTier = value;
						});
					}
					if (((uint)(itemType - 5) <= 2u || (uint)(itemType - 11) <= 1u || itemType == ItemDrop.ItemData.ItemType.Shoulder) ? true : false)
					{
						Dictionary<HitData.DamageType, DamageModifier> modifiers = shared.m_damageModifiers.ToDictionary((HitData.DamageModPair d) => d.m_type, (HitData.DamageModPair d) => (DamageModifier)d.m_modifier);
						foreach (HitData.DamageType damageType in ((HitData.DamageType[])Enum.GetValues(typeof(HitData.DamageType))).Except(new HitData.DamageType[5]
						{
							HitData.DamageType.Chop,
							HitData.DamageType.Pickaxe,
							HitData.DamageType.Spirit,
							HitData.DamageType.Physical,
							HitData.DamageType.Elemental
						}))
						{
							statcfg<DamageModifier>(damageType.ToString() + " Resistance", damageType.ToString() + " resistance of " + englishName + ".", (ItemDrop.ItemData.SharedData _) => (!modifiers.TryGetValue(damageType, out var value)) ? DamageModifier.None : value, delegate(ItemDrop.ItemData.SharedData sharedData, DamageModifier value)
							{
								HitData.DamageModPair damageModPair = new HitData.DamageModPair
								{
									m_type = damageType,
									m_modifier = (HitData.DamageModifier)value
								};
								for (int i = 0; i < sharedData.m_damageModifiers.Count; i++)
								{
									if (sharedData.m_damageModifiers[i].m_type == damageType)
									{
										if (value == DamageModifier.None)
										{
											sharedData.m_damageModifiers.RemoveAt(i);
										}
										else
										{
											sharedData.m_damageModifiers[i] = damageModPair;
										}
										return;
									}
								}
								if (value != DamageModifier.None)
								{
									sharedData.m_damageModifiers.Add(damageModPair);
								}
							});
						}
					}
					if (itemType == ItemDrop.ItemData.ItemType.Consumable && shared.m_food > 0f)
					{
						statcfg<float>("Health", "Health value of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_food, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_food = value;
						});
						statcfg<float>("Stamina", "Stamina value of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_foodStamina, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_foodStamina = value;
						});
						statcfg<float>("Eitr", "Eitr value of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_foodEitr, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_foodEitr = value;
						});
						statcfg<float>("Duration", "Duration of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_foodBurnTime, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_foodBurnTime = value;
						});
						statcfg<float>("Health Regen", "Health regen value of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_foodRegen, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_foodRegen = value;
						});
					}
					if (shared.m_skillType == Skills.SkillType.BloodMagic)
					{
						statcfg<float>("Health Cost", "Health cost of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_attackHealth, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_attack.m_attackHealth = value;
						});
						statcfg<float>("Health Cost Percentage", "Health cost percentage of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_attackHealthPercentage, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_attack.m_attackHealthPercentage = value;
						});
					}
					skillType = shared.m_skillType;
					if (skillType == Skills.SkillType.ElementalMagic || skillType == Skills.SkillType.BloodMagic)
					{
						statcfg<float>("Eitr Cost", "Eitr cost of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_attackEitr, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_attack.m_attackEitr = value;
						});
					}
					if (((uint)(itemType - 3) <= 1u || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft) ? true : false)
					{
						statcfg<float>("Knockback", "Knockback of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attackForce, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_attackForce = value;
						});
						statcfg<float>("Backstab Bonus", "Backstab bonus of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_backstabBonus, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_backstabBonus = value;
						});
						statcfg<float>("Attack Stamina", "Attack stamina of " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_attackStamina, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
						{
							sharedData.m_attack.m_attackStamina = value;
						});
						SetDmg("True", (HitData.DamageTypes dmg) => dmg.m_damage, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_damage = val;
						});
						SetDmg("Slash", (HitData.DamageTypes dmg) => dmg.m_slash, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_slash = val;
						});
						SetDmg("Pierce", (HitData.DamageTypes dmg) => dmg.m_pierce, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_pierce = val;
						});
						SetDmg("Blunt", (HitData.DamageTypes dmg) => dmg.m_blunt, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_blunt = val;
						});
						SetDmg("Chop", (HitData.DamageTypes dmg) => dmg.m_chop, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_chop = val;
						});
						SetDmg("Pickaxe", (HitData.DamageTypes dmg) => dmg.m_pickaxe, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_pickaxe = val;
						});
						SetDmg("Fire", (HitData.DamageTypes dmg) => dmg.m_fire, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_fire = val;
						});
						SetDmg("Poison", (HitData.DamageTypes dmg) => dmg.m_poison, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_poison = val;
						});
						SetDmg("Frost", (HitData.DamageTypes dmg) => dmg.m_frost, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_frost = val;
						});
						SetDmg("Lightning", (HitData.DamageTypes dmg) => dmg.m_lightning, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_lightning = val;
						});
						SetDmg("Spirit", (HitData.DamageTypes dmg) => dmg.m_spirit, delegate(ref HitData.DamageTypes dmg, float val)
						{
							dmg.m_spirit = val;
						});
						if (itemType == ItemDrop.ItemData.ItemType.Bow)
						{
							statcfg<int>("Projectiles", "Number of projectiles that " + englishName + " shoots at once.", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_projectileBursts, delegate(ItemDrop.ItemData.SharedData sharedData, int value)
							{
								sharedData.m_attack.m_projectileBursts = value;
							});
							statcfg<float>("Burst Interval", "Time between the projectiles " + englishName + " shoots at once.", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_burstInterval, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_burstInterval = value;
							});
							statcfg<float>("Minimum Accuracy", "Minimum accuracy for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_projectileAccuracyMin, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_projectileAccuracyMin = value;
							});
							statcfg<float>("Accuracy", "Accuracy for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_projectileAccuracy, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_projectileAccuracy = value;
							});
							statcfg<float>("Minimum Velocity", "Minimum velocity for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_projectileVelMin, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_projectileVelMin = value;
							});
							statcfg<float>("Velocity", "Velocity for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_projectileVel, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_projectileVel = value;
							});
							statcfg<float>("Maximum Draw Time", "Time until " + englishName + " is fully drawn at skill level 0.", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_drawDurationMin, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_drawDurationMin = value;
							});
							statcfg<float>("Stamina Drain", "Stamina drain per second while drawing " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => sharedData.m_attack.m_drawStaminaDrain, delegate(ItemDrop.ItemData.SharedData sharedData, float value)
							{
								sharedData.m_attack.m_drawStaminaDrain = value;
							});
						}
					}
				}
				List<ConfigurationManagerAttributes> traderAttributes;
				if ((item.configurability & Configurability.Trader) != Configurability.Disabled)
				{
					traderAttributes = new List<ConfigurationManagerAttributes>();
					ConfigEntry<Trader> configEntry3 = null;
					ConfigSyncBase.SyncedConfig(englishName, "Trader Selling", item.Trade.Trader, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
					{
						Order = (order -= 1),
						Browsable = ((item.configurationVisible & Configurability.Trader) != 0),
						Category = localizedName
					}), ref configEntry3);
					item.traderConfig = new TraderConfig
					{
						trader = configEntry3
					};
					item.traderConfig.trader.SettingChanged += delegate
					{
						item.ReloadTraderConfiguration();
						foreach (ConfigurationManagerAttributes item8 in traderAttributes)
						{
							item8.Browsable = TraderBrowsability();
						}
						reloadConfigDisplay();
					};
					item.traderConfig.price = traderConfig<uint>("Trader Price", item.Trade.Price, "Price of " + englishName + " at the trader.");
					item.traderConfig.stack = traderConfig<uint>("Trader Stack", item.Trade.Stack, "Stack size of " + englishName + " in the trader. Also known as the number of items sold by a trader in one transaction.");
					item.traderConfig.requiredGlobalKey = traderConfig<string>("Trader Required Global Key", item.Trade.RequiredGlobalKey ?? "", "Required global key to unlock " + englishName + " at the trader.");
					if (item.traderConfig.trader.Value != Trader.None)
					{
						PrefabManager.AddItemToTrader(item.Prefab, item.traderConfig.trader.Value, item.traderConfig.price.Value, item.traderConfig.stack.Value, item.traderConfig.requiredGlobalKey.Value);
					}
				}
				else if (item.Trade.Trader != Trader.None)
				{
					PrefabManager.AddItemToTrader(item.Prefab, item.Trade.Trader, item.Trade.Price, item.Trade.Stack, item.Trade.RequiredGlobalKey);
				}
				void SetDmg(string dmgType, Func<HitData.DamageTypes, float> readDmg, setDmgFunc setDmg)
				{
					statcfg<float>(dmgType + " Damage", dmgType + " damage dealt by " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => readDmg(sharedData.m_damages), delegate(ItemDrop.ItemData.SharedData sharedData, float val)
					{
						setDmg(ref sharedData.m_damages, val);
					});
					statcfg<float>(dmgType + " Damage Per Level", dmgType + " damage dealt increase per level for " + englishName + ".", (ItemDrop.ItemData.SharedData sharedData) => readDmg(sharedData.m_damagesPerLevel), delegate(ItemDrop.ItemData.SharedData sharedData, float val)
					{
						setDmg(ref sharedData.m_damagesPerLevel, val);
					});
				}
				bool TraderBrowsability()
				{
					return item.traderConfig.trader.Value != Trader.None;
				}
				void statcfg<T>(string configName, string description, Func<ItemDrop.ItemData.SharedData, T> readDefault, Action<ItemDrop.ItemData.SharedData, T> setValue) where T : notnull
				{
					ItemDrop.ItemData.SharedData shared2 = item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
					ConfigEntry<T> cfg2 = null;
					ConfigSyncBase.SyncedConfig(englishName, configName, readDefault(shared2), new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
					{
						Category = localizedName,
						Browsable = ((item.configurationVisible & Configurability.Stats) != 0)
					}), ref cfg2);
					if ((item.configurationVisible & Configurability.Stats) != Configurability.Disabled)
					{
						setValue(shared2, cfg2.Value);
					}
					item.statsConfigs.Add(cfg2, ApplyConfig);
					cfg2.SettingChanged += delegate
					{
						if ((item.configurationVisible & Configurability.Stats) != Configurability.Disabled)
						{
							ApplyConfig();
						}
					};
					void ApplyConfig()
					{
						item.ApplyToAllInstances(delegate(ItemDrop.ItemData itemData)
						{
							setValue(itemData.m_shared, cfg2.Value);
						});
					}
				}
				ConfigEntry<T> traderConfig<T>(string name, T value, string desc) where T : notnull
				{
					ConfigurationManagerAttributes configurationManagerAttributes3 = new ConfigurationManagerAttributes
					{
						Order = (order -= 1),
						browsability = TraderBrowsability,
						Browsable = (TraderBrowsability() && (item.configurationVisible & Configurability.Trader) != 0),
						Category = localizedName
					};
					traderAttributes.Add(configurationManagerAttributes3);
					ConfigEntry<T> configEntry4 = null;
					ConfigSyncBase.SyncedConfig(englishName, name, value, new ConfigDescription(string.Empty, null, configurationManagerAttributes3), ref configEntry4);
					configEntry4.SettingChanged += delegate
					{
						item.ReloadTraderConfiguration();
					};
					return configEntry4;
				}
			}
			if (saveOnConfigSet)
			{
				plugin.Config.SaveOnConfigSet = true;
				plugin.Config.Save();
			}
		}
		configManager = ((type == null) ? null : Chainloader.ManagerObject.GetComponent(type));
		foreach (Item registeredItem in registeredItems)
		{
			Item item2 = registeredItem;
			foreach (KeyValuePair<string, ItemRecipe> recipe in item2.Recipes)
			{
				KeyValuePair<string, ItemRecipe> kv = recipe;
				RequiredResourceList[] array = new RequiredResourceList[2]
				{
					kv.Value.RequiredItems,
					kv.Value.RequiredUpgradeItems
				};
				foreach (RequiredResourceList requiredResourceList in array)
				{
					for (int num3 = 0; num3 < requiredResourceList.Requirements.Count; num3++)
					{
						ConfigEntry<int> amountCfg;
						int resourceIndex;
						if ((item2.configurability & Configurability.Recipe) != Configurability.Disabled)
						{
							amountCfg = requiredResourceList.Requirements[num3].amountConfig;
							if (amountCfg != null)
							{
								resourceIndex = num3;
								amountCfg.SettingChanged += ConfigChanged2;
							}
						}
						void ConfigChanged2(object o, EventArgs e)
						{
							if ((bool)ObjectDB.instance && activeRecipes.ContainsKey(item2) && activeRecipes[item2].TryGetValue(kv.Key, out List<Recipe> value))
							{
								foreach (Recipe item9 in value)
								{
									item9.m_resources[resourceIndex].m_amount = amountCfg.Value;
								}
							}
						}
					}
				}
			}
			item2.InitializeNewRegisteredItem();
		}

	}

	private void InitializeNewRegisteredItem()
	{
		foreach (KeyValuePair<string, ItemRecipe> recipe in Recipes)
		{
			KeyValuePair<string, ItemRecipe> kv = recipe;
			ConfigEntryBase enabledCfg = kv.Value.RecipeIsActive;
			if (enabledCfg != null)
			{
				enabledCfg.GetType().GetEvent("SettingChanged").AddEventHandler(enabledCfg, new EventHandler(ConfigChanged));
			}
			void ConfigChanged(object o, EventArgs e)
			{
				if ((bool)ObjectDB.instance && activeRecipes.ContainsKey(this) && activeRecipes[this].TryGetValue(kv.Key, out List<Recipe> value))
				{
					foreach (Recipe item in value)
					{
						item.m_enabled = (int)enabledCfg.BoxedValue != 0;
					}
				}
			}
		}
	}

	public void ReloadCraftingConfiguration()
	{
		if ((bool)ObjectDB.instance && ObjectDB.instance.GetItemPrefab(Prefab.name.GetStableHashCode()) == null)
		{
			registerRecipesInObjectDB(ObjectDB.instance);
			ObjectDB.instance.m_items.Add(Prefab);
			ObjectDB.instance.m_itemByHash.Add(Prefab.name.GetStableHashCode(), Prefab);
			ZNetScene.instance.m_prefabs.Add(Prefab);
			ZNetScene.instance.m_namedPrefabs.Add(Prefab.name.GetStableHashCode(), Prefab);
		}
		foreach (string item in Recipes.Keys.DefaultIfEmpty(""))
		{
			if (Recipes.TryGetValue(item, out ItemRecipe value) && value.Crafting.Stations.Count > 0)
			{
				UpdateItemTableConfig(item, value.Crafting.Stations.First().Table, value.Crafting.Stations.First().custom ?? "");
				UpdateCraftConfig(item, new SerializedRequirements(value.RequiredItems.Requirements), new SerializedRequirements(value.RequiredUpgradeItems.Requirements));
			}
		}
	}

	private void ReloadTraderConfiguration()
	{
		if (traderConfig.trader.Value == Trader.None)
		{
			PrefabManager.RemoveItemFromTrader(Prefab);
		}
		else
		{
			PrefabManager.AddItemToTrader(Prefab, traderConfig.trader.Value, traderConfig.price.Value, traderConfig.stack.Value, traderConfig.requiredGlobalKey.Value);
		}
	}

	public static void ApplyToAllInstances(GameObject prefab, Action<ItemDrop.ItemData> callback)
	{
		if (prefab == null)
		{
			return;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			return;
		}
		callback(component.m_itemData);
		string name = component.m_itemData.m_shared.m_name;
		List<Inventory> list = new List<Inventory>();
		if (Player.s_players != null)
		{
			foreach (Player s_player in Player.s_players)
			{
				if (s_player != null && s_player.GetInventory() != null)
				{
					list.Add(s_player.GetInventory());
				}
			}
		}
		Container[] array = UnityEngine.Object.FindObjectsByType<Container>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
		foreach (Container container in array)
		{
			if (container != null && container.GetInventory() != null)
			{
				list.Add(container.GetInventory());
			}
		}
		List<ItemDrop.ItemData> list2 = new List<ItemDrop.ItemData>();
		if (ObjectDB.instance != null && ObjectDB.instance.m_items != null)
		{
			foreach (GameObject item in ObjectDB.instance.m_items)
			{
				if (!(item == null))
				{
					ItemDrop component2 = item.GetComponent<ItemDrop>();
					if (component2 != null && component2.GetComponent<ZNetView>() != null)
					{
						list2.Add(component2.m_itemData);
					}
				}
			}
		}
		if (ItemDrop.s_instances != null)
		{
			foreach (ItemDrop s_instance in ItemDrop.s_instances)
			{
				if (s_instance != null)
				{
					list2.Add(s_instance.m_itemData);
				}
			}
		}
		foreach (Inventory item2 in list)
		{
			list2.AddRange(item2.GetAllItems());
		}
		foreach (ItemDrop.ItemData item3 in list2)
		{
			if (item3 != null && item3.m_shared != null && item3.m_shared.m_name == name)
			{
				callback(item3);
			}
		}
	}

	public void ApplyToAllInstances(Action<ItemDrop.ItemData> callback)
	{
		ApplyToAllInstances(Prefab, callback);
	}

	private static string getInternalName<T>(T value) where T : struct
	{
		return ((InternalName)typeof(T).GetMember(value.ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName;
	}

	private void registerRecipesInObjectDB(ObjectDB objectDB)
	{
		activeRecipes[this] = new Dictionary<string, List<Recipe>>();
		itemCraftConfigs.TryGetValue(this, out Dictionary<string, ItemConfig> value);
		foreach (KeyValuePair<string, ItemRecipe> recipe2 in Recipes)
		{
			List<Recipe> list = new List<Recipe>();
			foreach (CraftingStationConfig station in recipe2.Value.Crafting.Stations)
			{
				ItemConfig itemConfig = value?[recipe2.Key];
				Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
				string name = Prefab.name;
				CraftingTable table = station.Table;
				recipe.name = name + "_Recipe_" + table;
				recipe.m_amount = recipe2.Value.CraftAmount;
				recipe.m_enabled = (int)(recipe2.Value.RecipeIsActive?.BoxedValue ?? ((object)1)) != 0 && (itemConfig == null || itemConfig.table.Value != CraftingTable.Disabled);
				recipe.m_item = Prefab.GetComponent<ItemDrop>();
				recipe.m_resources = SerializedRequirements.toPieceReqs(objectDB, (itemConfig?.craft == null) ? new SerializedRequirements(recipe2.Value.RequiredItems.Requirements) : new SerializedRequirements(itemConfig.craft.Value), (itemConfig?.upgrade == null) ? new SerializedRequirements(recipe2.Value.RequiredUpgradeItems.Requirements) : new SerializedRequirements(itemConfig.upgrade.Value));
				table = ((itemConfig == null || list.Count > 0) ? station.Table : itemConfig.table.Value);
				if (table == CraftingTable.Disabled || table == CraftingTable.Inventory)
				{
					recipe.m_craftingStation = null;
				}
				else if (((itemConfig == null || list.Count > 0) ? station.Table : itemConfig.table.Value) == CraftingTable.Custom)
				{
					GameObject prefab = ZNetScene.instance.GetPrefab((itemConfig == null || list.Count > 0) ? station.custom : itemConfig.customTable.Value);
					if ((object)prefab != null)
					{
						recipe.m_craftingStation = prefab.GetComponent<CraftingStation>();
					}
					else
					{
						AllInOne.AllInOnePlugin.Log.LogWarning("Custom crafting station '" + ((itemConfig == null || list.Count > 0) ? station.custom : itemConfig.customTable.Value) + "' does not exist");
					}
				}
				else
				{
					recipe.m_craftingStation = ZNetScene.instance.GetPrefab(getInternalName((itemConfig == null || list.Count > 0) ? station.Table : itemConfig.table.Value)).GetComponent<CraftingStation>();
				}
				recipe.m_minStationLevel = ((itemConfig == null || list.Count > 0) ? station.level : itemConfig.tableLevel.Value);
				recipe.m_requireOnlyOneIngredient = ((itemConfig == null) ? recipe2.Value.RequireOnlyOneIngredient : (itemConfig.requireOneIngredient.Value == Toggle.On));
				recipe.m_qualityResultAmountMultiplier = itemConfig?.qualityResultAmountMultiplier.Value ?? recipe2.Value.QualityResultAmountMultiplier;
				list.Add(recipe);
				RequiredResourceList requiredItems;
				if (station.Table != CraftingTable.Disabled)
				{
					requiredItems = recipe2.Value.RequiredItems;
					if (requiredItems != null && !requiredItems.Free)
					{
						List<Requirement> requirements = requiredItems.Requirements;
						if (requirements != null && requirements.Count == 0)
						{
							hiddenCraftRecipes.Add(recipe, recipe2.Value.RecipeIsActive);
						}
					}
				}
				requiredItems = recipe2.Value.RequiredUpgradeItems;
				if (requiredItems != null && !requiredItems.Free)
				{
					List<Requirement> requirements = requiredItems.Requirements;
					if (requirements != null && requirements.Count == 0)
					{
						hiddenUpgradeRecipes.Add(recipe, recipe2.Value.RecipeIsActive);
					}
				}
			}
			activeRecipes[this].Add(recipe2.Key, list);
			objectDB.m_recipes.AddRange(list);
		}
		conversions = new List<Smelter.ItemConversion>();
		for (int i = 0; i < Conversions.Count; i++)
		{
			Conversion conversion = Conversions[i];
			conversions.Add(new Smelter.ItemConversion
			{
				m_from = SerializedRequirements.fetchByName(ObjectDB.instance, conversion.config?.input.Value ?? conversion.Input),
				m_to = Prefab.GetComponent<ItemDrop>()
			});
			ConversionPiece conversionPiece = conversion.config?.piece.Value ?? conversion.Piece;
			string text = null;
			if (conversionPiece != ConversionPiece.Disabled && conversions[i].m_from != null)
			{
				text = ((conversionPiece != ConversionPiece.Custom) ? getInternalName(conversionPiece) : (conversion.config?.customPiece.Value ?? conversion.customPiece));
				GameObject prefab2 = ZNetScene.instance.GetPrefab(text);
				Smelter smelter = ((prefab2 != null) ? prefab2.GetComponent<Smelter>() : null);
				if (smelter != null)
				{
					smelter.m_conversion.Add(conversions[i]);
				}
				else
				{
					text = null;
				}
			}
			if (conversion.config != null)
			{
				conversion.config.activePiece = text;
			}
		}
	}

	[HarmonyPriority(0)]
	internal static void Patch_ObjectDBInit(ObjectDB __instance)
	{
		if (__instance.GetItemPrefab("Wood") == null)
		{
			return;
		}
		hiddenCraftRecipes.Clear();
		hiddenUpgradeRecipes.Clear();
		foreach (Item registeredItem in registeredItems)
		{
			registeredItem.registerRecipesInObjectDB(__instance);
		}
	}

	internal static void Patch_TraderGetAvailableItems(global::Trader __instance, ref List<global::Trader.TradeItem> __result)
	{
		string prefabName = Utils.GetPrefabName(__instance.gameObject);
		Trader trader = ((prefabName == "Haldor") ? Trader.Haldor : ((prefabName == "Hildir") ? Trader.Hildir : Trader.None));
		Trader trader2 = trader;
		__result.AddRange(from tuple in PrefabManager.CustomTradeItems.Values
			where (tuple.Item1 & trader2) != 0
			select tuple.Item2 into tradeItem
			where string.IsNullOrEmpty(tradeItem.m_requiredGlobalKey) || ZoneSystem.instance.GetGlobalKey(tradeItem.m_requiredGlobalKey)
			select tradeItem);
	}

	internal static void Patch_OnAddSmelterInput(ItemDrop.ItemData item, bool __result)
	{
		if (__result && Player.m_localPlayer != null)
		{
			Player.m_localPlayer.UnequipItem(item);
		}
	}

	internal static void Patch_MaximumRequiredStationLevel(Recipe __instance, ref int __result, int quality)
	{
		if (!itemDropMap.TryGetValue(__instance.m_item, out Item value))
		{
			return;
		}
		IEnumerable<ItemConfig> source;
		if (!itemCraftConfigs.TryGetValue(value, out Dictionary<string, ItemConfig> value2))
		{
			source = Enumerable.Empty<ItemConfig>();
		}
		else
		{
			if (Player.m_localPlayer != null)
			{
				CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
				if ((object)currentCraftingStation != null)
				{
					string stationName = Utils.GetPrefabName(currentCraftingStation.gameObject);
					source = from c in value2.Where(delegate(KeyValuePair<string, ItemConfig> c)
						{
							switch (c.Value.table.Value)
							{
							case CraftingTable.Disabled:
							case CraftingTable.Inventory:
								return false;
							case CraftingTable.Custom:
								return c.Value.customTable.Value == stationName;
							default:
								return getInternalName(c.Value.table.Value) == stationName;
							}
						})
						select c.Value;
					goto IL_00a3;
				}
			}
			source = value2.Values;
		}
		goto IL_00a3;
		IL_00a3:
		__result = Mathf.Min(Mathf.Max(1, __instance.m_minStationLevel) + (quality - 1), (from cfg in source
			where cfg.maximumTableLevel != null
			select cfg.maximumTableLevel.Value).DefaultIfEmpty(value.MaximumRequiredStationLevel).Max());
	}

	internal static void Patch_GetAvailableRecipesPrefix(ref Dictionary<Assembly, List<Recipe>>? __state)
	{
		if (InventoryGui.instance == null)
		{
			return;
		}
		if (__state == null)
		{
			__state = new Dictionary<Assembly, List<Recipe>>();
		}
		Dictionary<Recipe, ConfigEntryBase> source;
		if (InventoryGui.instance.InCraftTab())
		{
			source = hiddenCraftRecipes;
		}
		else
		{
			if (!InventoryGui.instance.InUpradeTab())
			{
				return;
			}
			source = hiddenUpgradeRecipes;
		}
		List<Recipe> list = (from kv in source
			select kv.Key into r
			where r.m_enabled
			select r).ToList();
		__state[Assembly.GetExecutingAssembly()] = list;
		foreach (Recipe item in list)
		{
			item.m_enabled = false;
		}
	}

	internal static void Patch_GetAvailableRecipesFinalizer(Dictionary<Assembly, List<Recipe>> __state)
	{
		if (!__state.TryGetValue(Assembly.GetExecutingAssembly(), out List<Recipe> value))
		{
			return;
		}
		foreach (Recipe item in value)
		{
			item.m_enabled = true;
		}
	}

	internal static IEnumerable<CodeInstruction> Transpile_SetupRequirementList(IEnumerable<CodeInstruction> instructionsEnumerable, ILGenerator ilg)
	{
		List<CodeInstruction> list = instructionsEnumerable.ToList();
		MethodInfo method = AccessTools.DeclaredMethod(typeof(InventoryGui), "SetupRequirement");
		CodeInstruction codeInstruction = null;
		CodeInstruction codeInstruction2 = null;
		LocalBuilder operand = ilg.DeclareLocal(typeof(int));
		Dictionary<Label, int> dictionary = new Dictionary<Label, int>();
		bool flag = false;
		int num = 0;
		int value = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].Calls(method))
			{
				codeInstruction = list[i + 2];
				codeInstruction2 = list[i + 5];
				flag = true;
			}
			if (flag)
			{
				if (list[i].Branches(out var label) && dictionary.TryGetValue(label.Value, out value))
				{
					num = i;
					break;
				}
				continue;
			}
			foreach (Label label4 in list[i].labels)
			{
				dictionary[label4] = i;
			}
		}
		if (list[value - 3].opcode == OpCodes.Dup)
		{
			return list;
		}
		Label label2 = ilg.DefineLabel();
		Label label3 = ilg.DefineLabel();
		list[num + 1].labels.Add(label2);
		list.InsertRange(num + 1, new CodeInstruction[11]
		{
			new CodeInstruction(OpCodes.Ldloc, operand),
			new CodeInstruction(OpCodes.Brfalse, label2),
			codeInstruction.Clone(),
			new CodeInstruction(OpCodes.Ldarg_0),
			new CodeInstruction(OpCodes.Ldfld, AccessTools.DeclaredField(typeof(InventoryGui), "m_recipeRequirementList")),
			new CodeInstruction(OpCodes.Ldlen),
			new CodeInstruction(OpCodes.Bgt, label2),
			new CodeInstruction(OpCodes.Ldc_I4_0),
			codeInstruction2.Clone(),
			new CodeInstruction(OpCodes.Ldc_I4_0),
			new CodeInstruction(OpCodes.Br, label3)
		});
		list.InsertRange(value - 2, new CodeInstruction[2]
		{
			new CodeInstruction(OpCodes.Dup)
			{
				labels = new List<Label> { label3 }
			},
			new CodeInstruction(OpCodes.Stloc, operand)
		});
		return list;
	}

	internal static bool Patch_RequirementGetAmount(Piece.Requirement __instance, int qualityLevel, ref int __result)
	{
		if (requirementQuality.TryGetValue(__instance, out RequirementQuality value))
		{
			__result = ((value.quality == qualityLevel) ? __instance.m_amountPerLevel : 0);
			return false;
		}
		return true;
	}

	internal static void Patch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (Item registeredItem in registeredItems)
		{
			if (itemDropEnabledConfig.ContainsKey(registeredItem))
			{
				registeredItem.AssignDropToCreature(itemDropEnabledConfig[registeredItem].Value);
			}
		}
	}

	public void AssignDropToCreature(bool enabled = true, bool adjustLevel = false, bool adjustScaling = false)
	{
		characterDrops.Clear();
		SerializedDrop serializedDrop = new SerializedDrop(DropsFrom.Drops);
		if (itemDropConfigs.TryGetValue(this, out ConfigEntry<string> value))
		{
			serializedDrop = new SerializedDrop(value.Value);
		}
		foreach (KeyValuePair<Character, CharacterDrop.Drop> item in serializedDrop.toCharacterDrops(ZNetScene.s_instance, Prefab, adjustLevel, adjustScaling))
		{
			LogManager.Log.Debug($"Logging Backpack Configured Drops for Character: {item.Key}");
			Log(item.Key, item.Value);
			CharacterDrop characterDrop = item.Key.GetComponent<CharacterDrop>();
			if ((object)characterDrop == null)
			{
				characterDrop = item.Key.gameObject.AddComponent<CharacterDrop>();
			}
			LogManager.Log.Debug($"Logging Drops for Character Before Add: {item.Key}");
			foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
			{
				Log(item.Key, drop);
			}
			LogManager.Log.Debug($"Drops for {Prefab.name} are Enabled: {enabled}");
			if (enabled)
			{
				characterDrop.m_drops.Add(item.Value);
				characterDrops.Add(characterDrop, item.Value);
			}
			LogManager.Log.Debug($"Logging Drops for Character After Add: {item.Key}");
			foreach (CharacterDrop.Drop drop2 in characterDrop.m_drops)
			{
				Log(item.Key, drop2);
			}
		}
		static void Log(Character character, CharacterDrop.Drop drop)
		{
			LogManager.Log.Debug(string.Format("Character: {0} - Drop: {1} - Amount: {2} - Chance: {3}", new object[4]
			{
				character.m_name,
				drop.m_prefab.name,
				drop.m_amountMin,
				drop.m_chance
			}));
		}
	}

	public void UpdateCharacterDrop(bool enabled = true, bool adjustLevel = false, bool adjustScaling = false)
	{
		if (!ZNetScene.instance)
		{
			return;
		}
		foreach (KeyValuePair<CharacterDrop, CharacterDrop.Drop> characterDrop in characterDrops)
		{
			if (!characterDrop.Key)
			{
				continue;
			}
			LogManager.Log.Debug($"Logging Drops for Character Before Remove: {characterDrop.Key}");
			foreach (CharacterDrop.Drop drop in characterDrop.Key.m_drops)
			{
				Log(characterDrop.Key.ToString(), drop);
			}
			characterDrop.Key.m_drops.Remove(characterDrop.Value);
			LogManager.Log.Debug($"Logging Drops for Character After Remove: {characterDrop.Key}");
			foreach (CharacterDrop.Drop drop2 in characterDrop.Key.m_drops)
			{
				Log(characterDrop.Key.ToString(), drop2);
			}
		}
		if (enabled)
		{
			AssignDropToCreature(enabled: true, adjustLevel, adjustScaling);
		}
		static void Log(string character, CharacterDrop.Drop drop)
		{
			LogManager.Log.Debug(string.Format("Character: {0} - Drop: {1} - Amount: {2} - Chance: {3}", new object[4]
			{
				character,
				drop.m_prefab.name,
				drop.m_amountMin,
				drop.m_chance
			}));
		}
	}

	public void Snapshot(float lightIntensity = 1.3f, Quaternion? cameraRotation = null, Quaternion? itemRotation = null)
	{
		SnapshotItem(Prefab.GetComponent<ItemDrop>(), lightIntensity, cameraRotation, itemRotation);
	}

	public static void SnapshotItem(ItemDrop item, float lightIntensity = 1.3f, Quaternion? cameraRotation = null, Quaternion? itemRotation = null)
	{
		if ((bool)ObjectDB.instance)
		{
			Do();
		}
		else
		{
			plugin.StartCoroutine(Delay());
		}
		IEnumerator Delay()
		{
			yield return null;
			Do();
		}
		void Do()
		{
			Camera component = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
			component.backgroundColor = Color.clear;
			component.clearFlags = CameraClearFlags.Color;
			component.fieldOfView = 0.5f;
			component.farClipPlane = 10000000f;
			component.cullingMask = 1073741824;
			component.transform.rotation = cameraRotation ?? Quaternion.Euler(90f, 0f, 45f);
			Light component2 = new GameObject("Light", typeof(Light)).GetComponent<Light>();
			component2.transform.rotation = Quaternion.Euler(150f, 0f, -5f);
			component2.type = LightType.Directional;
			component2.cullingMask = 1073741824;
			component2.intensity = lightIntensity;
			Rect rect = new Rect(0f, 0f, 64f, 64f);
			Transform transform = item.transform.Find("attach");
			GameObject gameObject;
			if ((object)transform != null)
			{
				gameObject = UnityEngine.Object.Instantiate(transform.gameObject);
			}
			else
			{
				ZNetView.m_forceDisableInit = true;
				gameObject = UnityEngine.Object.Instantiate(item.gameObject);
				ZNetView.m_forceDisableInit = false;
			}
			if (itemRotation.HasValue)
			{
				gameObject.transform.rotation = itemRotation.Value;
			}
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = 30;
			}
			Renderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<Renderer>();
			Vector3 vector = componentsInChildren2.Aggregate(Vector3.positiveInfinity, (Vector3 cur, Renderer renderer) => (!(renderer is ParticleSystemRenderer)) ? Vector3.Min(cur, renderer.bounds.min) : cur);
			Vector3 vector2 = componentsInChildren2.Aggregate(Vector3.negativeInfinity, (Vector3 cur, Renderer renderer) => (!(renderer is ParticleSystemRenderer)) ? Vector3.Max(cur, renderer.bounds.max) : cur);
			Vector3 vector3 = vector2 - vector;
			float num = Mathf.Max(vector3.x, vector3.z);
			float num2 = Mathf.Min(vector3.x, vector3.z);
			float num3 = (num + num2) / Mathf.Sqrt(2f) / Mathf.Tan(component.fieldOfView * ((float)Math.PI / 180f));
			Transform transform2 = component.transform;
			Vector3 vector4 = (vector + vector2) / 2f;
			vector4.y = vector2.y;
			transform2.position = vector4 + new Vector3(0f, num3, 0f);
			component2.transform.position = transform2.position + new Vector3(-2f, 0f, 0.2f) / 3f * (0f - num3);
			var previous = RenderTexture.active;
			var temporary = RenderTexture.GetTemporary((int)rect.width, (int)rect.height);
			try
			{
				component.targetTexture = temporary;
				component.Render();
				RenderTexture.active = temporary;
				var texture = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, mipChain: false);
				texture.ReadPixels(rect, 0, 0);
				texture.Apply();
				item.m_itemData.m_shared.m_icons = new[] { Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f)) };
			}
			finally
			{
				component.targetTexture = null;
				RenderTexture.active = previous;
				RenderTexture.ReleaseTemporary(temporary);
				UnityEngine.Object.DestroyImmediate(gameObject);
				UnityEngine.Object.Destroy(component.gameObject);
				UnityEngine.Object.Destroy(component2.gameObject);
			}
		}
	}

	private static bool CheckItemIsUpgrade(InventoryGui gui)
	{
		ItemDrop.ItemData itemData = gui.m_selectedRecipe.ItemData;
		if (itemData == null)
		{
			return false;
		}
		return itemData.m_quality > 0;
	}

	internal static IEnumerable<CodeInstruction> Transpile_InventoryGui(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> instrs = instructions.ToList();
		FieldInfo amountField = AccessTools.DeclaredField(typeof(Recipe), "m_amount");
		int i = 0;
		while (i < instrs.Count)
		{
			yield return instrs[i];
			if (i > 1 && instrs[i - 2].opcode == OpCodes.Ldfld && instrs[i - 2].OperandIs(amountField) && instrs[i - 1].opcode == OpCodes.Ldc_I4_1 && instrs[i].operand is Label)
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Item), "CheckItemIsUpgrade"));
				yield return new CodeInstruction(OpCodes.Brtrue, instrs[i].operand);
			}
			int num = i + 1;
			i = num;
		}
	}

	private static Action<ConfigEntryBase> drawRequirementsConfigTable(Item item, bool isUpgrade)
	{
		return delegate(ConfigEntryBase cfg)
		{
			using var skin = AllInOne.GameSkin.Use();
			bool locked = cfg.Description.Tags.Select((object a) => (!(a.GetType().Name == "ConfigurationManagerAttributes")) ? ((bool?)null) : ((bool?)a.GetType().GetField("ReadOnly")?.GetValue(a))).FirstOrDefault((bool? v) => v.HasValue) == true;
			List<Requirement> newReqs = new List<Requirement>();
			bool wasUpdated = false;
			int RightColumnWidth = (int)(configManager?.GetType().GetProperty("RightColumnWidth", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(nonPublic: true)
				.Invoke(configManager, Array.Empty<object>()) ?? ((object)130));
			GUILayout.BeginVertical();
			List<Requirement> reqs = new SerializedRequirements((string)cfg.BoxedValue).Reqs;
			bool flag = false;
			int maxQuality = item.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxQuality;
			if (isUpgrade && maxQuality > 2)
			{
				flag = reqs.Any((Requirement r) => r.quality > 0);
				if (flag)
				{
					int count = reqs.Count;
					for (int num = 0; num < count; num++)
					{
						if (reqs[num].quality == 0)
						{
							List<Requirement> list = reqs;
							int index = num;
							Requirement value = reqs[num];
							value.quality = 2;
							list[index] = value;
							for (int num2 = 3; num2 <= maxQuality; num2++)
							{
								List<Requirement> list2 = reqs;
								value = reqs[num];
								value.quality = num2;
								list2.Add(value);
							}
						}
					}
				}
				if (flag != AllInOne.GameSkin.Toggle(flag, Loc.T("item.editor.individualCosts")))
				{
					flag = !flag;
					wasUpdated = true;
					if (flag)
					{
						int count2 = reqs.Count;
						for (int num3 = 0; num3 < count2; num3++)
						{
							List<Requirement> list3 = reqs;
							int index2 = num3;
							Requirement value = reqs[num3];
							value.quality = 2;
							list3[index2] = value;
							for (int num4 = 3; num4 <= maxQuality; num4++)
							{
								List<Requirement> list4 = reqs;
								value = reqs[num3];
								value.quality = num4;
								list4.Add(value);
							}
						}
					}
					else
					{
						reqs.RemoveAll((Requirement req) => req.quality > 1);
						for (int num5 = 0; num5 < reqs.Count; num5++)
						{
							List<Requirement> list5 = reqs;
							int index3 = num5;
							Requirement value = reqs[num5];
							value.quality = 0;
							list5[index3] = value;
						}
					}
				}
			}
			if (flag)
			{
				for (int num6 = 2; num6 <= maxQuality; num6++)
				{
					GUILayout.Label(Loc.T("item.editor.upgrade", num6 - 1));
					DisplayQuality(num6);
				}
			}
			else
			{
				DisplayQuality(0);
			}
			GUILayout.EndVertical();
			if (wasUpdated)
			{
				cfg.BoxedValue = new SerializedRequirements(newReqs).ToString();
			}
			void DisplayQuality(int quality)
			{
				foreach (Requirement item2 in reqs.Where((Requirement r) => r.quality == quality))
				{
					GUILayout.BeginHorizontal();
					int num7 = item2.amount;
					if (int.TryParse(GUILayout.TextField(num7.ToString(), new GUIStyle(GUI.skin.textField)
					{
						fixedWidth = 40f
					}), out var result) && result != num7 && !locked)
					{
						num7 = result;
						wasUpdated = true;
					}
					string text = GUILayout.TextField(item2.itemName, new GUIStyle(GUI.skin.textField)
					{
						fixedWidth = RightColumnWidth - 40 - 21 - 21 - 9
					});
					string text2 = (locked ? item2.itemName : text);
					wasUpdated = wasUpdated || text2 != item2.itemName;
					if (GUILayout.Button("x", new GUIStyle(GUI.skin.button)
					{
						fixedWidth = 21f
					}) && !locked)
					{
						wasUpdated = true;
					}
					else
					{
						newReqs.Add(new Requirement
						{
							amount = num7,
							itemName = text2,
							quality = quality
						});
					}
					if (GUILayout.Button("+", new GUIStyle(GUI.skin.button)
					{
						fixedWidth = 21f
					}) && !locked)
					{
						wasUpdated = true;
						newReqs.Add(new Requirement
						{
							amount = 1,
							itemName = "",
							quality = quality
						});
					}
					GUILayout.EndHorizontal();
				}
			}
		};
	}

	private static void drawDropsConfigTable(ConfigEntryBase cfg)
	{
		using var skin = AllInOne.GameSkin.Use();
		bool valueOrDefault = cfg.Description.Tags.Select((object a) => (!(a.GetType().Name == "ConfigurationManagerAttributes")) ? ((bool?)null) : ((bool?)a.GetType().GetField("ReadOnly")?.GetValue(a))).FirstOrDefault((bool? v) => v.HasValue) == true;
		List<DropTarget> list = new List<DropTarget>();
		bool flag = false;
		int num = (int)(configManager?.GetType().GetProperty("RightColumnWidth", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(nonPublic: true)
			.Invoke(configManager, Array.Empty<object>()) ?? ((object)130));
		GUILayout.BeginVertical();
		foreach (DropTarget item in new SerializedDrop((string)cfg.BoxedValue).Drops.DefaultIfEmpty(new DropTarget
		{
			min = 1,
			max = 1,
			creature = "",
			chance = 1f
		}))
		{
			GUILayout.BeginHorizontal();
			string text = GUILayout.TextField(item.creature, new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = num - 21 - 21 - 6
			});
			string text2 = (valueOrDefault ? item.creature : text);
			flag = flag || text2 != item.creature;
			bool num2 = GUILayout.Button("x", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			});
			bool flag2 = GUILayout.Button("+", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			});
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			GUILayout.Label(Loc.T("item.editor.chance"));
			float num3 = item.chance;
			float num4 = GUILayout.HorizontalSlider(num3, 0f, 1f, new GUIStyle(GUI.skin.horizontalSlider)
			{
				fixedWidth = 100f
			}, new GUIStyle(GUI.skin.horizontalSliderThumb));
			if (!valueOrDefault && Math.Abs(num4 - num3) > 1E-05f)
			{
				num3 = num4;
				flag = true;
			}
			if (float.TryParse(GUILayout.TextField(num3.ToString(CultureInfo.InvariantCulture), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 45f
			}), NumberStyles.Any, CultureInfo.InvariantCulture, out var result) && !valueOrDefault)
			{
				num3 = Mathf.Clamp(result, 0f, 1f);
				flag = true;
			}
			GUILayout.Label((num3 * 100f).ToString(CultureInfo.InvariantCulture) + "%");
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			GUILayout.Label(Loc.T("item.editor.amount"));
			int num5 = item.min;
			if (int.TryParse(GUILayout.TextField(num5.ToString(), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 35f
			}), out var result2) && result2 != num5 && !valueOrDefault)
			{
				num5 = result2;
				flag = true;
			}
			GUILayout.Label(" - ");
			int num6 = item.max;
			if (int.TryParse(GUILayout.TextField(num6.ToString(), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 35f
			}), out var result3) && result3 != num6 && !valueOrDefault)
			{
				num6 = result3;
				flag = true;
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			bool flag3 = item.levelMultiplier;
			if (AllInOne.GameSkin.Toggle(flag3, Loc.T("item.editor.scaleDrop")) != flag3)
			{
				flag3 = !flag3;
				flag = true;
			}
			GUILayout.EndHorizontal();
			if (num2 && !valueOrDefault)
			{
				flag = true;
			}
			else
			{
				list.Add(new DropTarget
				{
					creature = text2,
					min = num5,
					max = num6,
					chance = num3,
					levelMultiplier = flag3
				});
			}
			if (flag2 && !valueOrDefault)
			{
				flag = true;
				list.Add(new DropTarget
				{
					min = 1,
					max = 1,
					creature = "",
					chance = 1f,
					levelMultiplier = true
				});
			}
		}
		GUILayout.EndVertical();
		if (flag)
		{
			cfg.BoxedValue = new SerializedDrop(list).ToString();
		}
	}

	private static void DrawRequirementsConfigTableUgui(IUguiDrawerScope ui, ConfigEntryBase cfg)
	{
		bool locked;
		if (ui != null && cfg != null)
		{
			locked = ui.IsReadOnly;
			Render();
		}
		void Render()
		{
			for (int num = ui.Container.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.Destroy(ui.Container.GetChild(num).gameObject);
			}
			List<Requirement> reqs = new SerializedRequirements((string)cfg.BoxedValue).Reqs;
			bool individualQualities = reqs.Any((Requirement r) => r.quality > 0);
			int maxQuality = Math.Max(2, ((IEnumerable<Requirement>)reqs).Max((Func<Requirement, int?>)((Requirement r) => r.quality)).GetValueOrDefault());
			using (ui.Vertical())
			{
				if (cfg.Definition.Key.StartsWith("Upgrading"))
				{
					ui.Toggle(individualQualities, Loc.T("item.editor.individualCosts"), delegate(bool val)
					{
						if (!locked)
						{
							individualQualities = val;
							if (individualQualities)
							{
								foreach (Requirement item in reqs.Where((Requirement r) => r.quality == 0).ToList())
								{
									reqs.Remove(item);
									for (int num3 = 1; num3 <= maxQuality; num3++)
									{
										reqs.Add(new Requirement
										{
											amount = item.amount,
											itemName = item.itemName,
											quality = num3
										});
									}
								}
							}
							else
							{
								foreach (Requirement item2 in reqs.Where((Requirement r) => r.quality > 1).ToList())
								{
									reqs.Remove(item2);
								}
								for (int num4 = 0; num4 < reqs.Count; num4++)
								{
									Requirement value = reqs[num4];
									value.quality = 0;
									reqs[num4] = value;
								}
							}
							Save();
							Render();
						}
					});
					ui.Space(4f);
				}
				if (individualQualities)
				{
					for (int num2 = 2; num2 <= maxQuality; num2++)
					{
						ui.Label(Loc.T("item.editor.upgrade", num2 - 1));
						RenderQualityRows(num2);
						ui.Space(2f);
					}
				}
				else
				{
					RenderQualityRows(0);
				}
			}
			void RenderQualityRows(int quality)
			{
				List<Requirement> list = reqs.Where((Requirement r) => r.quality == quality).ToList();
				for (int num3 = 0; num3 < list.Count; num3++)
				{
					Requirement req = list[num3];
					Color value = ((num3 % 2 == 0) ? new Color(0.04f, 0.08f, 0.14f, 0.45f) : new Color(0.02f, 0.04f, 0.08f, 0.25f));
					using (ui.Row(value, 3f))
					{
						ui.TextField(req.amount.ToString(), delegate(string val)
						{
							if (!locked && int.TryParse(val, out var result) && result != req.amount)
							{
								req.amount = result;
								Save();
							}
						}, 44f);
						ui.TextField(req.itemName, delegate(string val)
						{
							if (!locked && val != req.itemName)
							{
								req.itemName = val;
								Save();
							}
						}, 140f);
						if (!locked)
						{
							ui.Button("X", delegate
							{
								reqs.Remove(req);
								Save();
								Render();
							}, 22f);
							ui.Button("+", delegate
							{
								reqs.Add(new Requirement
								{
									amount = 1,
									itemName = "",
									quality = quality
								});
								Save();
								Render();
							}, 22f);
						}
					}
				}
				if (list.Count == 0 && !locked)
				{
					using (ui.Horizontal())
					{
						ui.Button(Loc.T("item.editor.addMaterial"), delegate
						{
							reqs.Add(new Requirement
							{
								amount = 1,
								itemName = "",
								quality = quality
							});
							Save();
							Render();
						}, 130f);
					}
				}
			}
			void Save()
			{
				cfg.BoxedValue = new SerializedRequirements(reqs).ToString();
			}
		}
	}

	private static void DrawDropsConfigTableUgui(IUguiDrawerScope ui, ConfigEntryBase cfg)
	{
		bool locked;
		if (ui != null && cfg != null)
		{
			locked = ui.IsReadOnly;
			Render();
		}
		void Render()
		{
			for (int num = ui.Container.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.Destroy(ui.Container.GetChild(num).gameObject);
			}
			List<DropTarget> drops = new SerializedDrop((string)cfg.BoxedValue).Drops.DefaultIfEmpty(new DropTarget
			{
				min = 1,
				max = 1,
				creature = "",
				chance = 1f
			}).ToList();
			using (ui.Vertical(6f))
			{
				for (int i = 0; i < drops.Count; i++)
				{
					DropTarget drop = drops[i];
					Color value = ((i % 2 == 0) ? new Color(0.04f, 0.08f, 0.14f, 0.55f) : new Color(0.02f, 0.04f, 0.08f, 0.3f));
					using (ui.Box(value, 6f, 5f))
					{
						using (ui.Horizontal())
						{
							ui.TextField(drop.creature, delegate(string val)
							{
								if (!locked && val != drop.creature)
								{
									drop.creature = val;
									Save();
								}
							}, 140f);
							if (!locked)
							{
								ui.Button("X", delegate
								{
									drops.Remove(drop);
									Save();
									Render();
								}, 22f);
								ui.Button("+", delegate
								{
									drops.Add(new DropTarget
									{
										min = 1,
										max = 1,
										creature = "",
										chance = 1f
									});
									Save();
									Render();
								}, 22f);
							}
						}
						using (ui.Horizontal())
						{
							ui.Label(Loc.T("item.editor.chance"), 55f);
							ui.Slider(drop.chance, 0f, 1f, delegate(float val)
							{
								if (!locked)
								{
									drop.chance = (float)Math.Round(val, 3);
									Save();
								}
							}, 100f, "{0:0.##}%");
						}
						using (ui.Horizontal())
						{
							ui.Label(Loc.T("item.editor.amount"), 55f);
							ui.TextField(drop.min.ToString(), delegate(string val)
							{
								if (!locked && int.TryParse(val, out var result))
								{
									drop.min = result;
									Save();
								}
							}, 36f);
							ui.Label("-", 12f);
							ui.TextField(drop.max.ToString(), delegate(string val)
							{
								if (!locked && int.TryParse(val, out var result))
								{
									drop.max = result;
									Save();
								}
							}, 36f);
						}
						using (ui.Horizontal())
						{
							ui.Toggle(drop.levelMultiplier, Loc.T("item.editor.scaleDrop"), delegate(bool val)
							{
								if (!locked && val != drop.levelMultiplier)
								{
									drop.levelMultiplier = val;
									Save();
								}
							});
						}
					}
					if (i < drops.Count - 1)
					{
						ui.Separator(1f, new Color(.85f, .61f, .32f, .35f));
					}
				}
				if (drops.Count == 0 && !locked)
				{
					using (ui.Horizontal())
					{
						ui.Button(Loc.T("item.editor.addDrop"), delegate
						{
							drops.Add(new DropTarget
							{
								min = 1,
								max = 1,
								creature = "",
								chance = 1f
							});
							Save();
							Render();
						}, 160f);
						return;
					}
				}
			}
			void Save()
			{
				cfg.BoxedValue = new SerializedDrop(drops).ToString();
			}
		}
	}
}
