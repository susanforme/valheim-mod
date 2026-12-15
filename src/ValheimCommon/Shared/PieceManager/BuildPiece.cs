using ValheimCommon;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class BuildPiece
{
	internal class PieceConfig
	{
		public ConfigEntry<string> craft;
		public ConfigEntry<BuildPieceCategory> category;
		public ConfigEntry<string> customCategory;
		public ConfigEntry<Piece.UsageTagFlags> usage;
		public ConfigEntry<string> tools;
		public ConfigEntry<CraftingTable> extensionTable;
		public ConfigEntry<string> customExtentionTable;
		public ConfigEntry<float> maxStationDistance;
		public ConfigEntry<CraftingTable> table;
		public ConfigEntry<string> customTable;
	}

	private class ConfigurationManagerAttributes
	{
		[UsedImplicitly]
		public int? Order;
		[UsedImplicitly]
		public bool? Browsable;
		[UsedImplicitly]
		public string Category;
		[UsedImplicitly]
		public Action<ConfigEntryBase> CustomDrawer;
	}

	private class SerializedRequirements
	{
		public readonly List<Requirement> Reqs;
		public SerializedRequirements(List<Requirement> reqs)
		{
			Reqs = reqs;
		}

		public SerializedRequirements(string reqs)
		{
			Reqs = reqs.Split(',').Select((string r) =>
			{
				string[] array = r.Split(':');
				int result;
				bool result2 = default;
				return new Requirement
				{
					itemName = array[0],
					amount = ((array.Length <= 1 || !int.TryParse(array[1], out result)) ? 1 : result),
					recover = ((array.Length <= 2 || !bool.TryParse(array[2], out result2)) | result2)
				};
			}).ToList();
		}

		public override string ToString()
		{
			return string.Join(",", Reqs.Select((Requirement r) => $"{r.itemName}:{r.amount}:{r.recover}"));
		}

		public static ItemDrop fetchByName(ObjectDB objectDB, string name)
		{
			ItemDrop itemDrop = objectDB.GetItemPrefab(name)?.GetComponent<ItemDrop>();
			if (itemDrop == null)
			{
				Debug.LogWarning(((!string.IsNullOrWhiteSpace(CommonPlugin.Instance.name)) ? ("[" + CommonPlugin.Instance.name + "]") : "") + " The required item '" + name + "' does not exist.");
			}
			return itemDrop;
		}

		public static Piece.Requirement[] toPieceReqs(ModRegistration owner, SerializedRequirements craft)
		{
			Dictionary<string, Piece.Requirement> dictionary = new Dictionary<string, Piece.Requirement>();
			foreach (Requirement item in craft.Reqs.Where((Requirement r) => r.itemName != ""))
			{
				var (text, num) = owner.Resolve?.Invoke(item.itemName, item.amount) ?? (item.itemName, item.amount);
				if (dictionary.TryGetValue(text, out var value))
				{
					value.m_amount += num;
					value.m_recover &= item.recover;
					continue;
				}
				ItemDrop itemDrop = fetchByName(ObjectDB.instance, text);
				if ((object)itemDrop != null)
				{
					dictionary[text] = new Piece.Requirement
					{
						m_amount = num,
						m_resItem = itemDrop,
						m_recover = item.recover
					};
				}
			}
			return dictionary.Values.ToArray();
		}
	}

	private readonly ModRegistration owner = ModRegistration.Current;
	private static bool configured;
	internal static readonly List<BuildPiece> registeredPieces = new List<BuildPiece>();
	private static readonly Queue<(GameObject prefab, float lightIntensity, Quaternion? camRot)> _snapshotQueue = new Queue<(GameObject, float, Quaternion?)>();
	private static readonly Dictionary<Piece, BuildPiece> pieceMap = new Dictionary<Piece, BuildPiece>();
	internal static Dictionary<BuildPiece, PieceConfig> pieceConfigs = new Dictionary<BuildPiece, PieceConfig>();
	internal List<Conversion> Conversions = new List<Conversion>();
	internal List<Smelter.ItemConversion> conversions = new List<Smelter.ItemConversion>();
	[Description("Disables generation of the configs for your pieces. This is global, this turns it off for all pieces in your mod.")]
	public readonly GameObject Prefab;
	[Description("Specifies the resources needed to craft the piece.\nUse .Add to add resources with their internal ID and an amount.\nUse one .Add for each resource type the building piece should need.")]
	public readonly RequiredResourcesList RequiredItems = new RequiredResourcesList();
	[Description("Sets the category for the building piece.")]
	public readonly BuildingPieceCategory Category = new BuildingPieceCategory();
	[Description("Sets which tags the piece is listed under in the build menu.\nLeave it empty and one gets picked from the category.")]
	public readonly PieceUsage Usage = new PieceUsage();
	[Description("Specifies the tool needed to build your piece.\nUse .Add to add a tool.")]
	public readonly PieceTool Tool = new PieceTool();
	[Description("Specifies the crafting station needed to build your piece.\nUse .Add to add a crafting station, using the CraftingTable enum and a minimum level for the crafting station.")]
	public CraftingStationList Crafting = new CraftingStationList();
	[Description("Makes this piece a station extension")]
	public ExtensionList Extension = new ExtensionList();
	[Description("Change the extended/special properties of your build piece.")]
	public SpecialProperties SpecialProperties;
	[Description("Specifies a config entry which toggles whether a recipe is active.")]
	public ConfigEntryBase RecipeIsActive;
	private LocalizeKey _name;
	private LocalizeKey _description;
	internal string[] activeTools;
	private static object configManager;
	private static Localization _english;
	internal static BaseUnityPlugin _plugin => CommonPlugin.Instance;
	public LocalizeKey Name
	{
		get
		{
			LocalizeKey name = _name;
			if (name != null)
			{
				return name;
			}
			Piece component = Prefab.GetComponent<Piece>();
			if (component.m_name.StartsWith("$"))
			{
				_name = new LocalizeKey(component.m_name);
			}
			else
			{
				string text = "$piece_" + Prefab.name.Replace(" ", "_");
				_name = new LocalizeKey(text).English(component.m_name);
				component.m_name = text;
			}
			return _name;
		}
	}

	public LocalizeKey Description
	{
		get
		{
			LocalizeKey description = _description;
			if (description != null)
			{
				return description;
			}
			Piece component = Prefab.GetComponent<Piece>();
			if (component.m_description.StartsWith("$"))
			{
				_description = new LocalizeKey(component.m_description);
			}
			else
			{
				string text = "$piece_" + Prefab.name.Replace(" ", "_") + "_description";
				_description = new LocalizeKey(text).English(component.m_description);
				component.m_description = text;
			}
			return _description;
		}
	}

	private static Localization english => _english ?? (_english = LocalizationCache.ForLanguage("English"));
	public BuildPiece(string assetBundleFileName, string prefabName, string folderName = "assets")
		: this(PiecePrefabManager.RegisterAssetBundle(assetBundleFileName, folderName), prefabName)
	{
	}

	public BuildPiece(AssetBundle bundle, string prefabName)
	{
		Prefab = PiecePrefabManager.RegisterPrefab(bundle, prefabName);
		registeredPieces.Add(this);
	}

	internal static void Patch_FejdStartup(FejdStartup __instance)
	{
		Type configManagerType = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "ConfigurationManager")?.GetType("ConfigurationManager.ConfigurationManager");
		configManager = ((configManagerType == null) ? null : Chainloader.ManagerObject.GetComponent(configManagerType));
		foreach (BuildPiece registeredPiece in registeredPieces)
		{
			registeredPiece.activeTools = registeredPiece.Tool.Tools.DefaultIfEmpty("Hammer").ToArray();
			Piece component = registeredPiece.Prefab.GetComponent<Piece>();
			if (registeredPiece.Category.Category != BuildPieceCategory.Custom)
			{
				component.m_category = (Piece.PieceCategory)registeredPiece.Category.Category;
			}
			else
			{
				component.m_category = PiecePrefabManager.GetCategory(registeredPiece.Category.custom);
			}
			if (registeredPiece.Usage.Tags != 0)
			{
				component.m_usage = registeredPiece.Usage.Tags;
			}
			else if (component.m_usage == 0)
			{
				component.m_usage = DefaultUsageFor(component.m_category);
			}
			if (registeredPiece.Category.Category == BuildPieceCategory.Custom)
			{
				component.m_usage |= PiecePrefabManager.GetCustomTag(registeredPiece.Category.custom);
			}
		}
		if (configured) return;
		configured = true;
		foreach (BuildPiece registeredPiece2 in registeredPieces)
		{
			BuildPiece piece = registeredPiece2;
			if (piece.SpecialProperties.NoConfig)
			{
				continue;
			}
			PieceConfig pieceConfig = (pieceConfigs[piece] = new PieceConfig());
			PieceConfig cfg = pieceConfig;
			Piece piecePrefab = piece.Prefab.GetComponent<Piece>();
			string pieceName = piecePrefab.m_name;
			string englishName = new Regex("[=\\n\\t\\\\\"\\'\\[\\]]*").Replace(english.Localize(pieceName), "").Trim();
			string localizedName = Localization.instance.Localize(pieceName).Trim();
			int order = 0;
			cfg.category = piece.owner.Bind(pieceName, englishName, "Build Table Category", piece.Category.Category, new ConfigDescription("Build Category where " + englishName + " is available.", null, new ConfigurationManagerAttributes
			{
				Order = (order -= 1),
				Category = localizedName
			}));
			ConfigurationManagerAttributes customTableAttributes = new ConfigurationManagerAttributes
			{
				Order = (order -= 1),
				Browsable = (cfg.category.Value == BuildPieceCategory.Custom),
				Category = localizedName
			};
			cfg.customCategory = piece.owner.Bind(pieceName, englishName, "Custom Build Category", piece.Category.custom, new ConfigDescription("", null, customTableAttributes));
			cfg.category.SettingChanged += BuildTableConfigChanged;
			cfg.customCategory.SettingChanged += BuildTableConfigChanged;
			if (cfg.category.Value == BuildPieceCategory.Custom)
			{
				piecePrefab.m_category = PiecePrefabManager.GetCategory(cfg.customCategory.Value);
			}
			else
			{
				piecePrefab.m_category = (Piece.PieceCategory)cfg.category.Value;
			}
			Piece.UsageTagFlags customTag = ((cfg.category.Value == BuildPieceCategory.Custom) ? PiecePrefabManager.GetCustomTag(cfg.customCategory.Value) : ((Piece.UsageTagFlags)0));
			cfg.usage = piece.owner.Bind(pieceName, englishName, "Build Menu Tags", piecePrefab.m_usage & ~customTag, new ConfigDescription("Tags " + englishName + " is listed under in the build menu.", null, new ConfigurationManagerAttributes
			{
				Order = (order -= 1),
				Category = localizedName
			}));
			piecePrefab.m_usage = cfg.usage.Value | customTag;
			cfg.usage.SettingChanged += (object _, EventArgs _) =>
			{
				piecePrefab.m_usage = cfg.usage.Value | customTag;
				PiecePrefabManager.RefreshBuildMenu();
			};
			cfg.tools = piece.owner.Bind(pieceName, englishName, "Tools", string.Join(", ", piece.activeTools), new ConfigDescription("Comma separated list of tools where " + englishName + " is available.", null, customTableAttributes));
			piece.activeTools = (from s in cfg.tools.Value.Split(',')
				select s.Trim()).ToArray();
			cfg.tools.SettingChanged += (object _, EventArgs _) =>
			{
				Inventory[] source = (from c in Player.s_players.Select((Player p) => p.GetInventory()).Concat(from c in UnityEngine.Object.FindObjectsByType<Container>(FindObjectsSortMode.None)
						select c.GetInventory())
					where c != null
					select c).ToArray();
				Dictionary<string, List<PieceTable>> dictionary = (from kv in (from i in (from p in ObjectDB.instance.m_items
							select p.GetComponent<ItemDrop>() into c
							where (bool)c && (bool)c.GetComponent<ZNetView>()
							select c).Concat(ItemDrop.s_instances)
						select new KeyValuePair<string, ItemDrop.ItemData>(Utils.GetPrefabName(i.gameObject), i.m_itemData)).Concat(from i in source.SelectMany((Inventory i) => i.GetAllItems())
						select new KeyValuePair<string, ItemDrop.ItemData>(i.m_dropPrefab.name, i))
					where kv.Value.m_shared.m_buildPieces
					group kv by kv.Key).ToDictionary((IGrouping<string, KeyValuePair<string, ItemDrop.ItemData>> g) => g.Key, (IGrouping<string, KeyValuePair<string, ItemDrop.ItemData>> g) => g.Select((KeyValuePair<string, ItemDrop.ItemData> kv) => kv.Value.m_shared.m_buildPieces).Distinct().ToList());
				string[] array4 = piece.activeTools;
				foreach (string key in array4)
				{
					if (dictionary.TryGetValue(key, out var value))
					{
						foreach (PieceTable item3 in value)
						{
							item3.m_pieces.Remove(piece.Prefab);
						}
					}
				}
				piece.activeTools = (from s in cfg.tools.Value.Split(',')
					select s.Trim()).ToArray();
				if ((bool)ObjectDB.instance)
				{
					array4 = piece.activeTools;
					foreach (string key2 in array4)
					{
						if (dictionary.TryGetValue(key2, out var value2))
						{
							foreach (PieceTable item4 in value2)
							{
								if (!item4.m_pieces.Contains(piece.Prefab))
								{
									item4.m_pieces.Add(piece.Prefab);
								}
							}
						}
					}
					if ((bool)Player.m_localPlayer && (bool)Player.m_localPlayer.m_buildPieces)
					{
						PiecePrefabManager.CategoryRefreshNeeded = true;
						PiecePrefabManager.RefreshBuildMenu();
						Player.m_localPlayer.SetPlaceMode(Player.m_localPlayer.m_buildPieces);
					}
				}
			};
			StationExtension pieceExtensionComp;
			List<ConfigurationManagerAttributes> hideWhenNoneAttributes;
			if (piece.Extension.ExtensionStations.Count > 0)
			{
				pieceExtensionComp = piece.Prefab.GetOrAddComponent<StationExtension>();
				PieceConfig pieceConfig3 = cfg;
				string text = englishName;
				CraftingTable table = piece.Extension.ExtensionStations.First().Table;
				string description = "Crafting station that " + englishName + " extends.";
				object[] array = new object[1];
				ConfigurationManagerAttributes configurationManagerAttributes = new ConfigurationManagerAttributes();
				int num = order - 1;
				order = num;
				configurationManagerAttributes.Order = num;
				array[0] = configurationManagerAttributes;
				pieceConfig3.extensionTable = piece.owner.Bind(pieceName, text, "Extends Station", table, new ConfigDescription(description, null, array));
				cfg.customExtentionTable = piece.owner.Bind(pieceName, englishName, "Custom Extend Station", piece.Extension.ExtensionStations.First().custom ?? "", new ConfigDescription("", null, customTableAttributes));
				PieceConfig pieceConfig4 = cfg;
				string text2 = englishName;
				float maxStationDistance = piece.Extension.ExtensionStations.First().maxStationDistance;
				string description2 = "Distance from the station that " + englishName + " can be placed.";
				object[] array2 = new object[1];
				ConfigurationManagerAttributes configurationManagerAttributes2 = new ConfigurationManagerAttributes();
				num = order - 1;
				order = num;
				configurationManagerAttributes2.Order = num;
				array2[0] = configurationManagerAttributes2;
				pieceConfig4.maxStationDistance = piece.owner.Bind(pieceName, text2, "Max Station Distance", maxStationDistance, new ConfigDescription(description2, null, array2));
				hideWhenNoneAttributes = new List<ConfigurationManagerAttributes>();
				cfg.extensionTable.SettingChanged += ExtensionTableConfigChanged;
				cfg.customExtentionTable.SettingChanged += ExtensionTableConfigChanged;
				cfg.maxStationDistance.SettingChanged += ExtensionTableConfigChanged;
				ConfigurationManagerAttributes configurationManagerAttributes3 = new ConfigurationManagerAttributes();
				num = order - 1;
				order = num;
				configurationManagerAttributes3.Order = num;
				configurationManagerAttributes3.Browsable = cfg.extensionTable.Value != CraftingTable.None;
				ConfigurationManagerAttributes item = configurationManagerAttributes3;
				hideWhenNoneAttributes.Add(item);
			}
			List<ConfigurationManagerAttributes> hideWhenNoneAttributes2;
			if (piece.Crafting.Stations.Count > 0)
			{
				hideWhenNoneAttributes2 = new List<ConfigurationManagerAttributes>();
				PieceConfig pieceConfig5 = cfg;
				string text3 = englishName;
				CraftingTable table2 = piece.Crafting.Stations.First().Table;
				string description3 = "Crafting station where " + englishName + " is available.";
				object[] array3 = new object[1];
				ConfigurationManagerAttributes configurationManagerAttributes4 = new ConfigurationManagerAttributes();
				int num = order - 1;
				order = num;
				configurationManagerAttributes4.Order = num;
				array3[0] = configurationManagerAttributes4;
				pieceConfig5.table = piece.owner.Bind(pieceName, text3, "Crafting Station", table2, new ConfigDescription(description3, null, array3));
				cfg.customTable = piece.owner.Bind(pieceName, englishName, "Custom Crafting Station", piece.Crafting.Stations.First().custom ?? "", new ConfigDescription("", null, customTableAttributes));
				cfg.table.SettingChanged += TableConfigChanged;
				cfg.customTable.SettingChanged += TableConfigChanged;
				ConfigurationManagerAttributes configurationManagerAttributes5 = new ConfigurationManagerAttributes();
				num = order - 1;
				order = num;
				configurationManagerAttributes5.Order = num;
				configurationManagerAttributes5.Browsable = cfg.table.Value != CraftingTable.None;
				ConfigurationManagerAttributes item2 = configurationManagerAttributes5;
				hideWhenNoneAttributes2.Add(item2);
			}
			cfg.craft = itemConfig("Crafting Costs", new SerializedRequirements(piece.RequiredItems.Requirements).ToString(), "Item costs to craft " + englishName);
			cfg.craft.SettingChanged += (object _, EventArgs _) =>
			{
				if ((bool)ObjectDB.instance && ObjectDB.instance.GetItemPrefab("YmirRemains") != null)
				{
					Piece.Requirement[] resources = SerializedRequirements.toPieceReqs(piece.owner, new SerializedRequirements(cfg.craft.Value));
					piecePrefab.m_resources = resources;
					Piece[] array4 = UnityEngine.Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
					foreach (Piece piece2 in array4)
					{
						if (piece2.m_name == pieceName)
						{
							piece2.m_resources = resources;
						}
					}
				}
			};
			for (int num2 = 0; num2 < piece.Conversions.Count; num2++)
			{
				string text4 = ((piece.Conversions.Count > 1) ? $"{num2 + 1}. " : "");
				Conversion conversion = piece.Conversions[num2];
				conversion.config = new Conversion.ConversionConfig();
				int index = num2;
				conversion.config.input = piece.owner.Bind(pieceName, englishName, text4 + "Conversion Input Item", conversion.Input, new ConfigDescription("Conversion input item within " + englishName, null, new ConfigurationManagerAttributes
				{
					Category = localizedName
				}));
				conversion.config.input.SettingChanged += (object _, EventArgs _) =>
				{
					if (index < piece.conversions.Count)
					{
						ObjectDB instance = ObjectDB.instance;
						if ((object)instance != null)
						{
							ItemDrop itemDrop = SerializedRequirements.fetchByName(instance, conversion.config.input.Value);
							piece.conversions[index].m_from = itemDrop;
						}
					}
				};
				conversion.config.output = piece.owner.Bind(pieceName, englishName, text4 + "Conversion Output Item", conversion.Output, new ConfigDescription("Conversion output item within " + englishName, null, new ConfigurationManagerAttributes
				{
					Category = localizedName
				}));
				conversion.config.output.SettingChanged += (object _, EventArgs _) =>
				{
					if (index < piece.conversions.Count)
					{
						ObjectDB instance = ObjectDB.instance;
						if ((object)instance != null)
						{
							ItemDrop to = SerializedRequirements.fetchByName(instance, conversion.config.output.Value);
							piece.conversions[index].m_to = to;
						}
					}
				};
			}
			void BuildTableConfigChanged(object o, EventArgs e)
			{
				if (registeredPieces.Count > 0)
				{
					if (cfg.category.Value == BuildPieceCategory.Custom)
					{
						piecePrefab.m_category = PiecePrefabManager.GetCategory(cfg.customCategory.Value);
					}
					else
					{
						piecePrefab.m_category = (Piece.PieceCategory)cfg.category.Value;
					}
					if ((bool)Hud.instance)
					{
						PiecePrefabManager.CategoryRefreshNeeded = true;
						PiecePrefabManager.CreateCategoryTabs();
						PiecePrefabManager.RefreshBuildMenu();
					}
				}
				customTableAttributes.Browsable = cfg.category.Value == BuildPieceCategory.Custom;
				ReloadConfigDisplay();
			}
			void ExtensionTableConfigChanged(object o, EventArgs e)
			{
				if (piece.RequiredItems.Requirements.Count > 0)
				{
					if (cfg.extensionTable.Value == CraftingTable.Custom)
					{
						pieceExtensionComp.m_craftingStation = ZNetScene.instance.GetPrefab(cfg.customExtentionTable.Value)?.GetComponent<CraftingStation>();
					}
					else
					{
						pieceExtensionComp.m_craftingStation = ZNetScene.instance.GetPrefab(((InternalName)typeof(CraftingTable).GetMember(cfg.extensionTable.Value.ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName).GetComponent<CraftingStation>();
					}
					pieceExtensionComp.m_maxStationDistance = cfg.maxStationDistance.Value;
				}
				customTableAttributes.Browsable = cfg.extensionTable.Value == CraftingTable.Custom;
				foreach (ConfigurationManagerAttributes item5 in hideWhenNoneAttributes)
				{
					item5.Browsable = cfg.extensionTable.Value != CraftingTable.None;
				}
				ReloadConfigDisplay();
				piece.owner.Save();
			}
			void TableConfigChanged(object o, EventArgs e)
			{
				if (piece.RequiredItems.Requirements.Count > 0)
				{
					switch (cfg.table.Value)
					{
					case CraftingTable.None:
						piecePrefab.m_craftingStation = null;
						break;
					case CraftingTable.Custom:
						piecePrefab.m_craftingStation = ZNetScene.instance.GetPrefab(cfg.customTable.Value)?.GetComponent<CraftingStation>();
						break;
					default:
						piecePrefab.m_craftingStation = ZNetScene.instance.GetPrefab(((InternalName)typeof(CraftingTable).GetMember(cfg.table.Value.ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName).GetComponent<CraftingStation>();
						break;
					}
				}
				customTableAttributes.Browsable = cfg.table.Value == CraftingTable.Custom;
				foreach (ConfigurationManagerAttributes item6 in hideWhenNoneAttributes2)
				{
					item6.Browsable = cfg.table.Value != CraftingTable.None;
				}
				ReloadConfigDisplay();
				piece.owner.Save();
			}
			ConfigEntry<string> itemConfig(string name, string value, string desc)
			{
				ConfigurationManagerAttributes configurationManagerAttributes6 = new ConfigurationManagerAttributes
				{
					CustomDrawer = DrawConfigTable,
					Order = (order -= 1),
					Category = localizedName
				};
				return piece.owner.Bind(pieceName, englishName, name, value, new ConfigDescription(desc, null, configurationManagerAttributes6));
			}
		}
		foreach (BuildPiece registeredPiece3 in registeredPieces)
		{
			ConfigEntryBase enabledCfg = registeredPiece3.RecipeIsActive;
			Piece piecePrefab2;
			if (enabledCfg != null)
			{
				piecePrefab2 = registeredPiece3.Prefab.GetComponent<Piece>();
				ConfigChanged(null, null);
				enabledCfg.GetType().GetEvent("SettingChanged").AddEventHandler(enabledCfg, new EventHandler(ConfigChanged));
			}
			registeredPiece3.InitializeNewRegisteredPiece(registeredPiece3);
			void ConfigChanged(object o, EventArgs e)
			{
				piecePrefab2.m_enabled = (int)enabledCfg.BoxedValue != 0;
			}
		}

		foreach (var source in registeredPieces.Select(entry => entry.owner).Distinct()) source.Save();
		void ReloadConfigDisplay()
		{
			object obj = configManagerType?.GetProperty("DisplayingWindow").GetValue(configManager);
			if (obj is bool && (bool)obj)
			{
				configManagerType.GetMethod("BuildSettingList").Invoke(configManager, Array.Empty<object>());
			}
		}
	}

	private static Piece.UsageTagFlags DefaultUsageFor(Piece.PieceCategory category)
	{
		switch (category)
		{
		case Piece.PieceCategory.Crafting:
			return Piece.UsageTagFlags.Crafting;
		case Piece.PieceCategory.BuildingWorkbench:
		case Piece.PieceCategory.BuildingStonecutter:
			return Piece.UsageTagFlags.Building;
		case Piece.PieceCategory.Furniture:
			return Piece.UsageTagFlags.Furniture;
		case Piece.PieceCategory.Food:
			return Piece.UsageTagFlags.Food;
		case Piece.PieceCategory.Meads:
			return Piece.UsageTagFlags.Meads;
		case Piece.PieceCategory.Feasts:
			return Piece.UsageTagFlags.Feasts;
		default:
			return Piece.UsageTagFlags.Misc;
		}
	}

	private void InitializeNewRegisteredPiece(BuildPiece piece)
	{
		ConfigEntryBase recipeIsActive = piece.RecipeIsActive;
		PieceConfig cfg;
		Piece piecePrefab;
		string pieceName;
		if (recipeIsActive != null)
		{
			pieceConfigs.TryGetValue(piece, out cfg);
			piecePrefab = piece.Prefab.GetComponent<Piece>();
			pieceName = piecePrefab.m_name;
			recipeIsActive.GetType().GetEvent("SettingChanged").AddEventHandler(recipeIsActive, new EventHandler(ConfigChanged));
		}
		void ConfigChanged(object o, EventArgs e)
		{
			if ((bool)ObjectDB.instance && ObjectDB.instance.GetItemPrefab("YmirRemains") != null && cfg != null)
			{
				Piece.Requirement[] resources = SerializedRequirements.toPieceReqs(piece.owner, new SerializedRequirements(cfg.craft.Value));
				piecePrefab.m_resources = resources;
				Piece[] array = UnityEngine.Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
				foreach (Piece piece2 in array)
				{
					if (piece2.m_name == pieceName)
					{
						piece2.m_resources = resources;
					}
				}
			}
		}
	}

	internal static void RefreshRequirements(ModRegistration owner)
	{
		foreach (var piece in registeredPieces.Where(p => p.owner == owner))
		{
			pieceConfigs.TryGetValue(piece, out var cfg);
			piece.Prefab.GetComponent<Piece>().m_resources = SerializedRequirements.toPieceReqs(owner,
				cfg?.craft == null ? new SerializedRequirements(piece.RequiredItems.Requirements) : new SerializedRequirements(cfg.craft.Value));
		}
	}

	[HarmonyPriority(700)]
	internal static void Patch_ObjectDBInit(ObjectDB __instance)
	{
		if (__instance.GetItemPrefab("YmirRemains") == null)
		{
			return;
		}
		foreach (BuildPiece registeredPiece in registeredPieces)
		{
			pieceConfigs.TryGetValue(registeredPiece, out var value);
			registeredPiece.Prefab.GetComponent<Piece>().m_resources = SerializedRequirements.toPieceReqs(registeredPiece.owner, (value == null) ? new SerializedRequirements(registeredPiece.RequiredItems.Requirements) : new SerializedRequirements(value.craft.Value));
			foreach (ExtensionConfig extensionStation in registeredPiece.Extension.ExtensionStations)
			{
				switch ((value == null || registeredPiece.Extension.ExtensionStations.Count > 1) ? extensionStation.Table : value.extensionTable.Value)
				{
				case CraftingTable.None:
					registeredPiece.Prefab.GetComponent<StationExtension>().m_craftingStation = null;
					break;
				case CraftingTable.Custom:
				{
					GameObject prefab = ZNetScene.instance.GetPrefab((value == null || registeredPiece.Extension.ExtensionStations.Count > 0) ? extensionStation.custom : value.customExtentionTable.Value);
					if ((object)prefab != null)
					{
						registeredPiece.Prefab.GetComponent<StationExtension>().m_craftingStation = prefab.GetComponent<CraftingStation>();
					}
					else
					{
						Debug.LogWarning("Custom crafting station '" + ((value == null || registeredPiece.Extension.ExtensionStations.Count > 0) ? extensionStation.custom : value.customExtentionTable.Value) + "' does not exist");
					}
					break;
				}
				default:
					if (value != null && value.table.Value == CraftingTable.None)
					{
						registeredPiece.Prefab.GetComponent<StationExtension>().m_craftingStation = null;
					}
					else
					{
						registeredPiece.Prefab.GetComponent<StationExtension>().m_craftingStation = ZNetScene.instance.GetPrefab(((InternalName)typeof(CraftingTable).GetMember(((value == null || registeredPiece.Extension.ExtensionStations.Count > 1) ? extensionStation.Table : value.extensionTable.Value).ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName).GetComponent<CraftingStation>();
					}
					break;
				}
			}
			foreach (CraftingStationConfig station in registeredPiece.Crafting.Stations)
			{
				switch ((value == null || registeredPiece.Crafting.Stations.Count > 1) ? station.Table : value.table.Value)
				{
				case CraftingTable.None:
					registeredPiece.Prefab.GetComponent<Piece>().m_craftingStation = null;
					break;
				case CraftingTable.Custom:
				{
					GameObject prefab2 = ZNetScene.instance.GetPrefab((value == null || registeredPiece.Crafting.Stations.Count > 0) ? station.custom : value.customTable.Value);
					if ((object)prefab2 != null)
					{
						registeredPiece.Prefab.GetComponent<Piece>().m_craftingStation = prefab2.GetComponent<CraftingStation>();
					}
					else
					{
						Debug.LogWarning("Custom crafting station '" + ((value == null || registeredPiece.Crafting.Stations.Count > 0) ? station.custom : value.customTable.Value) + "' does not exist");
					}
					break;
				}
				default:
					if (value != null && value.table.Value == CraftingTable.None)
					{
						registeredPiece.Prefab.GetComponent<Piece>().m_craftingStation = null;
					}
					else
					{
						registeredPiece.Prefab.GetComponent<Piece>().m_craftingStation = ZNetScene.instance.GetPrefab(((InternalName)typeof(CraftingTable).GetMember(((value == null || registeredPiece.Crafting.Stations.Count > 1) ? station.Table : value.table.Value).ToString())[0].GetCustomAttributes(typeof(InternalName)).First()).internalName).GetComponent<CraftingStation>();
					}
					break;
				}
			}
			registeredPiece.conversions = new List<Smelter.ItemConversion>();
			for (int i = 0; i < registeredPiece.Conversions.Count; i++)
			{
				Conversion conversion = registeredPiece.Conversions[i];
				registeredPiece.conversions.Add(new Smelter.ItemConversion
				{
					m_from = SerializedRequirements.fetchByName(ObjectDB.instance, conversion.config?.input.Value ?? conversion.Input),
					m_to = SerializedRequirements.fetchByName(ObjectDB.instance, conversion.config?.output.Value ?? conversion.Output)
				});
				if ((object)registeredPiece.conversions[i].m_from != null && (object)registeredPiece.conversions[i].m_to != null)
				{
					registeredPiece.Prefab.GetComponent<Smelter>().m_conversion.Add(registeredPiece.conversions[i]);
				}
			}
		}
	}

	public void Snapshot(float lightIntensity = 1.3f, Quaternion? cameraRotation = null)
	{
		QueueSnapshot(Prefab, lightIntensity, cameraRotation);
	}

	internal void QueueSnapshot(GameObject prefab, float lightIntensity, Quaternion? cameraRotation = null)
	{
		_snapshotQueue.Enqueue((prefab, lightIntensity, cameraRotation));
	}

	internal static void KickoffQueuedSnapshots()
	{
		if (_snapshotQueue.Count != 0)
		{
			_plugin?.StartCoroutine(RunQueuedSnapshots());
		}
	}

	private static IEnumerator RunQueuedSnapshots()
	{
		yield return null;
		WaitForEndOfFrame eof = new WaitForEndOfFrame();
		yield return eof;
		while (_snapshotQueue.Count > 0)
		{
			var (prefab, intensity, rot) = _snapshotQueue.Dequeue();
			yield return eof;
			if (!Application.isBatchMode && (bool)prefab)
			{
				try
				{
					SnapshotPiece(prefab, intensity, rot);
				}
				catch (Exception arg)
				{
					Debug.LogError($"[PieceManager] Snapshot failed for '{prefab.name}': {arg}");
				}
			}
		}
	}

	internal static void SnapshotPiece(GameObject prefab, float lightIntensity = 1.3f, Quaternion? cameraRotation = null)
	{
		if (!(prefab == null) && (prefab.GetComponentsInChildren<Renderer>().Any() || prefab.GetComponentsInChildren<MeshFilter>().Any()))
		{
			Camera component = new GameObject("CameraIcon", typeof(Camera)).GetComponent<Camera>();
			component.backgroundColor = Color.clear;
			component.clearFlags = CameraClearFlags.Color;
			component.transform.position = new Vector3(10000f, 10000f, 10000f);
			component.transform.rotation = cameraRotation ?? Quaternion.Euler(0f, 180f, 0f);
			component.fieldOfView = 0.5f;
			component.farClipPlane = 100000f;
			component.cullingMask = 8;
			Light component2 = new GameObject("LightIcon", typeof(Light)).GetComponent<Light>();
			component2.transform.position = new Vector3(10000f, 10000f, 10000f);
			component2.transform.rotation = Quaternion.Euler(5f, 180f, 5f);
			component2.type = LightType.Directional;
			component2.cullingMask = 8;
			component2.intensity = lightIntensity;
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab);
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = 3;
			}
			gameObject.transform.position = Vector3.zero;
			gameObject.transform.rotation = Quaternion.Euler(23f, 51f, 25.8f);
			gameObject.name = prefab.name;
			MeshRenderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<MeshRenderer>();
			Vector3 vector = componentsInChildren2.Aggregate(Vector3.positiveInfinity, (Vector3 cur, MeshRenderer renderer) => Vector3.Min(cur, renderer.bounds.min));
			Vector3 vector2 = componentsInChildren2.Aggregate(Vector3.negativeInfinity, (Vector3 cur, MeshRenderer renderer) => Vector3.Max(cur, renderer.bounds.max));
			gameObject.transform.position = new Vector3(10000f, 10000f, 10000f) - (vector + vector2) / 2f;
			Vector3 vector3 = vector2 - vector;
			gameObject.AddComponent<TimedDestruction>().Trigger(1f);
			Rect rect = new Rect(0f, 0f, 128f, 128f);
			component.targetTexture = RenderTexture.GetTemporary((int)rect.width, (int)rect.height);
			component.fieldOfView = 20f;
			float z = (Mathf.Max(vector3.x, vector3.y) + 0.1f) / Mathf.Tan(component.fieldOfView * ((float)Math.PI / 180f)) * 1.1f;
			component.transform.position = new Vector3(10000f, 10000f, 10000f) + new Vector3(0f, 0f, z);
			component.Render();
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = component.targetTexture;
			Texture2D texture2D = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, (int)rect.width, (int)rect.height), 0, 0);
			texture2D.Apply();
			RenderTexture.active = active;
			prefab.GetComponent<Piece>().m_icon = Sprite.Create(texture2D, new Rect(0f, 0f, (int)rect.width, (int)rect.height), Vector2.one / 2f);
			component2.gameObject.SetActive(value: false);
			component.targetTexture.Release();
			component.gameObject.SetActive(value: false);
			gameObject.SetActive(value: false);
			UnityEngine.Object.DestroyImmediate(gameObject);
			UnityEngine.Object.Destroy(component);
			UnityEngine.Object.Destroy(component2);
			UnityEngine.Object.Destroy(component.gameObject);
			UnityEngine.Object.Destroy(component2.gameObject);
		}
	}

	private static void DrawConfigTable(ConfigEntryBase cfg)
	{
		bool valueOrDefault = cfg.Description.Tags.Select((object a) => (!(a.GetType().Name == "ConfigurationManagerAttributes")) ? ((bool?)null) : ((bool?)a.GetType().GetField("ReadOnly")?.GetValue(a))).FirstOrDefault((bool? v) => v.HasValue) == true;
		List<Requirement> list = new List<Requirement>();
		bool flag = false;
		int num = (int)(configManager?.GetType().GetProperty("RightColumnWidth", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(nonPublic: true)
			.Invoke(configManager, Array.Empty<object>()) ?? ((object)130));
		GUILayout.BeginVertical();
		foreach (Requirement req in new SerializedRequirements((string)cfg.BoxedValue).Reqs)
		{
			GUILayout.BeginHorizontal();
			int num2 = req.amount;
			if (int.TryParse(GUILayout.TextField(num2.ToString(), new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = 40f
			}), out var result) && result != num2 && !valueOrDefault)
			{
				num2 = result;
				flag = true;
			}
			string text = GUILayout.TextField(req.itemName, new GUIStyle(GUI.skin.textField)
			{
				fixedWidth = num - 40 - 67 - 21 - 21 - 12
			});
			string text2 = (valueOrDefault ? req.itemName : text);
			flag = flag || text2 != req.itemName;
			bool flag2 = req.recover;
			if (GUILayout.Toggle(req.recover, ValheimCommon.UiText.T("vc_cost_recover"), new GUIStyle(GUI.skin.toggle)
			{
				fixedWidth = 67f
			}) != req.recover)
			{
				flag2 = !flag2;
				flag = true;
			}
			if (GUILayout.Button("x", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			}) && !valueOrDefault)
			{
				flag = true;
			}
			else
			{
				list.Add(new Requirement
				{
					amount = num2,
					itemName = text2,
					recover = flag2
				});
			}
			if (GUILayout.Button("+", new GUIStyle(GUI.skin.button)
			{
				fixedWidth = 21f
			}) && !valueOrDefault)
			{
				flag = true;
				list.Add(new Requirement
				{
					amount = 1,
					itemName = "",
					recover = false
				});
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.EndVertical();
		if (flag)
		{
			cfg.BoxedValue = new SerializedRequirements(list).ToString();
		}
	}

}
