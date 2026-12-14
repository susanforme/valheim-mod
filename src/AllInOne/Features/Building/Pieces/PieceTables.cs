// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AllInOne;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Managers;
using BuildingPieces.Extensions;
using BuildingPieces.PrefabManagement;
using UnityEngine;
using PackSettings = AllInOne.Settings;

namespace BuildingPieces.PieceManagement
{
	internal static class PieceCategoryManager
	{
		public const string CreatorShop = "CreatorShop";

		public const string Nature = "Nature";

		public const string Plants = "Plants";

		public const string Flora = "Flora";

		public const string Rocks = "Rocks";

		public const string Ore = "Ore";

		public const string Ice = "Ice";

		public const string Spawner = "Spawner";

		public const string Misc = "Misc";

		public const string Crafting = "Crafting";

		public const string Building = "BuildingWorkbench";

		public const string Stonecutter = "BuildingStonecutter";

		public const string Furniture = "Furniture";

		public const string DeepNorth = "DeepNorth";

		public const string Feasts = "Feasts";

		public const string Food = "Food";

		public const string Meads = "Meads";

		private static readonly Dictionary<string, Piece.PieceCategory> CustomCategories = new Dictionary<string, Piece.PieceCategory>
		{
			{
				"CreatorShop",
				Piece.PieceCategory.Misc
			},
			{
				"Nature",
				Piece.PieceCategory.Misc
			},
			{
				"Plants",
				Piece.PieceCategory.Misc
			},
			{
				"Flora",
				Piece.PieceCategory.Misc
			},
			{
				"Rocks",
				Piece.PieceCategory.Misc
			},
			{
				"Ore",
				Piece.PieceCategory.Misc
			},
			{
				"Ice",
				Piece.PieceCategory.Misc
			},
			{
				"Spawner",
				Piece.PieceCategory.Misc
			}
		};

		private static HashSet<Piece.PieceCategory> CreativeModeCategories = new HashSet<Piece.PieceCategory>();

		public static Piece.PieceCategory CreatorShopCategory => CustomCategories["CreatorShop"];

		public static Piece.PieceCategory NatureCategory => CustomCategories["Nature"];

		public static Piece.PieceCategory PlantsCategory => CustomCategories["Plants"];

		public static Piece.PieceCategory FloraCategory => CustomCategories["Flora"];

		public static Piece.PieceCategory RockCategory => CustomCategories["Rocks"];

		public static Piece.PieceCategory OreCategory => CustomCategories["Ore"];

		public static Piece.PieceCategory IceCategory => CustomCategories["Ice"];

		public static Piece.PieceCategory SpawnerCategory => CustomCategories["Spawner"];

		internal static AcceptableValueList<string> GetAcceptableValueList()
		{
			return new AcceptableValueList<string>(typeof(PieceCategoryManager).GetAllPublicConstantValues<string>().ToArray());
		}

		internal static void AddCustomPieceCategories()
		{
			string[] array = CustomCategories.Keys.ToArray();
			foreach (string text in array)
			{
				if (!PieceManager.Instance.GetPieceCategory(text).HasValue)
				{
					Log.LogInfo("Adding custom piece category " + text, Log.InfoLevel.Medium);
					Piece.PieceCategory pieceCategory = PieceManager.Instance.AddPieceCategory(text);
					CustomCategories[text] = pieceCategory;
					CreativeModeCategories.Add(pieceCategory);
				}
			}
		}

		internal static bool IsCreativeModePiece(Piece piece)
		{
			if (PiecePrefabRegistry.IsManaged(piece))
			{
				return CreativeModeCategories.Contains(piece.m_category);
			}
			return false;
		}

		internal static bool IsCreatorShopPiece(Piece piece)
		{
			if (PiecePrefabRegistry.IsManaged(piece))
			{
				return piece.m_category == CreatorShopCategory;
			}
			return false;
		}

		internal static bool IsNaturePiece(Piece piece)
		{
			if (PiecePrefabRegistry.IsManaged(piece))
			{
				return piece.m_category == NatureCategory;
			}
			return false;
		}

		internal static Piece.PieceCategory GetPieceCategory(string name)
		{
			try
			{
				return PieceManager.Instance.GetPieceCategory(name).Value;
			}
			catch (InvalidOperationException)
			{
				Log.LogWarning("Could not find value for Piece Category: " + name);
				return Piece.PieceCategory.Misc;
			}
		}
	}
	internal enum PieceClassification
	{
		None,
		Fire,
		Stack,
		Treasure,
		Bed,
		Chest,
		Chair,
		Table,
		Torch,
		Brazier,
		Rug,
		Banner,
		ArmorStand,
		Statue,
		Wood,
		Darkwood,
		Ashwood,
		Goblin,
		Iron,
		Crystal,
		Stone,
		BlackMarble,
		Dvergr,
		Grausten,
		Fortress,
		Portal,
		Ward,
		Cart,
		Ship,
		VanillaCrop,
		Plant,
		Flora,
		Rock,
		Ice,
		Ore,
		Crafting,
		Misc,
		Spawner
	}
	internal class SortedPieceGroups : IEnumerable
	{
		private class SortedPieceGroupsEnumerator : IEnumerator
		{
			private int position = -1;

			private readonly Dictionary<PieceClassification, List<GameObject>> pieceGroupLists;

			public object Current
			{
				get
				{
					try
					{
						return pieceGroupLists[PieceGroupOrder[position]];
					}
					catch (IndexOutOfRangeException)
					{
						throw new InvalidOperationException();
					}
				}
			}

			public SortedPieceGroupsEnumerator(Dictionary<PieceClassification, List<GameObject>> pieceGroupLists)
			{
				this.pieceGroupLists = pieceGroupLists;
			}

			public bool MoveNext()
			{
				position++;
				return position < PieceGroupOrder.Count;
			}

			public void Reset()
			{
				position = -1;
			}
		}

		private readonly Dictionary<PieceClassification, List<GameObject>> pieceGroupLists;

		private static readonly List<PieceClassification> _pieceGroupOrder = new List<PieceClassification>();

		private static List<PieceClassification> PieceGroupOrder => GetPieceGroupOrder();

		private static List<PieceClassification> GetPieceGroupOrder()
		{
			if (_pieceGroupOrder.Count > 0)
			{
				return _pieceGroupOrder;
			}
			foreach (PieceClassification value in Enum.GetValues(typeof(PieceClassification)))
			{
				if (value != PieceClassification.None)
				{
					_pieceGroupOrder.Add(value);
				}
			}
			return _pieceGroupOrder;
		}

		public SortedPieceGroups()
		{
			pieceGroupLists = new Dictionary<PieceClassification, List<GameObject>>();
			foreach (PieceClassification item in PieceGroupOrder)
			{
				pieceGroupLists[item] = new List<GameObject>();
			}
		}

		public void Add(PrefabConfig prefabConfig)
		{
			PieceClassification pieceGroup = PieceClassifier.GetPieceGroup(prefabConfig);
			pieceGroupLists[pieceGroup].Add(prefabConfig.Prefab);
		}

		public bool IsEmpty()
		{
			foreach (List<GameObject> value in pieceGroupLists.Values)
			{
				if (value.Count != 0)
				{
					return false;
				}
			}
			return true;
		}

		public IEnumerator GetEnumerator()
		{
			return new SortedPieceGroupsEnumerator(pieceGroupLists);
		}
	}
	internal class PieceClassifier
	{
		private static readonly Dictionary<string, PieceClassification> Cache = new Dictionary<string, PieceClassification>();

		internal static PieceClassification GetPieceGroup(PrefabConfig prefabConfig)
		{
			if (Cache.ContainsKey(prefabConfig.Name))
			{
				return Cache[prefabConfig.Name];
			}
			if (prefabConfig.PieceGroup != PieceClassification.None)
			{
				Cache[prefabConfig.Name] = prefabConfig.PieceGroup;
				return prefabConfig.PieceGroup;
			}
			PieceClassification pieceClassification = DetectPieceGroup(prefabConfig.Prefab);
			Cache[prefabConfig.Name] = pieceClassification;
			return pieceClassification;
		}

		internal static PieceClassification GetPieceGroup(GameObject prefab)
		{
			if (Cache.ContainsKey(prefab.name))
			{
				return Cache[prefab.name];
			}
			PieceClassification pieceClassification = DetectPieceGroup(prefab);
			Cache[prefab.name] = pieceClassification;
			return pieceClassification;
		}

		private static PieceClassification DetectPieceGroup(GameObject prefab)
		{
			try
			{
				string text = prefab.name.ToLower();
				if (!prefab.TryGetComponent<Piece>(out var component) || !component)
				{
					return PieceClassification.None;
				}
				if ((bool)prefab.GetComponent<PrivateArea>())
				{
					return PieceClassification.Ward;
				}
				if ((bool)prefab.GetComponent<Ship>())
				{
					return PieceClassification.Ship;
				}
				if ((bool)prefab.GetComponent<Vagon>())
				{
					return PieceClassification.Cart;
				}
				if ((bool)prefab.GetComponent<TeleportWorld>())
				{
					return PieceClassification.Portal;
				}
				if ((bool)prefab.GetComponent<Bed>() || text.Contains("bed"))
				{
					return PieceClassification.Bed;
				}
				if (prefab.HasAnyComponent("CreatureSpawner", "SpawnArea", "TriggerSpawner"))
				{
					return PieceClassification.Spawner;
				}
				if (prefab.HasAnyComponent("CraftingStation", "StationExtension", "CookingStation", "Fermenter", "Smelter", "WispSpawner", "Beehive"))
				{
					return PieceClassification.Crafting;
				}
				if (text.Contains("chest") && (bool)prefab.GetComponent<Container>())
				{
					return PieceClassification.Chest;
				}
				if (component.m_comfortGroup == Piece.ComfortGroup.Fire || (bool)prefab.GetComponent<Fireplace>() || BuildingPieces.Extensions.TransformExtensions.FindDeepChild(prefab.transform, "FireWarmth") != null || (bool)prefab.GetComponentInChildren<Demister>(includeInactive: true))
				{
					if (text.Contains("brazier"))
					{
						return PieceClassification.Brazier;
					}
					if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "torch", "demister"))
					{
						return PieceClassification.Torch;
					}
					if (text.Contains("fire") || (bool)prefab.GetComponent<Fireplace>())
					{
						return PieceClassification.Fire;
					}
				}
				if (text.Contains("armorstand") || (bool)prefab.GetComponent<ArmorStand>())
				{
					return PieceClassification.ArmorStand;
				}
				if (text.EndsWith("pile") || text.EndsWith("stack"))
				{
					return PieceClassification.Stack;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "iron", "rusty") && !prefab.GetComponent<CookingStation>())
				{
					return PieceClassification.Iron;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "dvergr", "dverger"))
				{
					return PieceClassification.Dvergr;
				}
				if (prefab.HasAnyComponent(typeof(WearNTear), typeof(Door)))
				{
					if (text.Contains("darkwood"))
					{
						return PieceClassification.Darkwood;
					}
					if (text.Contains("ashwood"))
					{
						return PieceClassification.Ashwood;
					}
					if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "wood", "turf"))
					{
						return PieceClassification.Wood;
					}
					if (text.Contains("stone"))
					{
						return PieceClassification.Stone;
					}
				}
				if (((bool)prefab.GetComponent<Chair>() || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "chair", "throne", "bench", "stool") || component.m_comfortGroup == Piece.ComfortGroup.Chair) && !prefab.HasAnyComponent("CraftingStation", "StationExtension", "Barber"))
				{
					return PieceClassification.Chair;
				}
				if (component.m_comfortGroup == Piece.ComfortGroup.Banner || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "banner", "curtain", "drape", "cloth_hanging"))
				{
					return PieceClassification.Banner;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "minerock") || (bool)prefab.GetComponent<MineRock>())
				{
					return PieceClassification.Ore;
				}
				if (component.m_comfortGroup == Piece.ComfortGroup.Table || (text.Contains("table") && !prefab.HasAnyComponent("CraftingStation", "StationExtension", "MapTable")))
				{
					return PieceClassification.Table;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "onion", "carrot", "turnip", "mushroom", "barley", "flax", "berry", "thistle", "dandelion") && (bool)prefab.GetComponent<Pickable>())
				{
					return PieceClassification.Plant;
				}
				if (component.m_comfortGroup == Piece.ComfortGroup.Carpet || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "rug", "carpet"))
				{
					return PieceClassification.Rug;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "bush", "root", "shrub", "stubbe", "vines", "tree") || prefab.HasAnyComponent("TreeBase", "TreeLog") || (prefab.TryGetComponent<Destructible>(out var component2) && component2.m_destructibleType == DestructibleType.Tree))
				{
					return PieceClassification.Flora;
				}
				if (text.Contains("ice"))
				{
					return PieceClassification.Ice;
				}
				if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "rock", "cliff"))
				{
					return PieceClassification.Rock;
				}
				if (text.Contains("blackmarble"))
				{
					return PieceClassification.BlackMarble;
				}
				if (text.Contains("goblin"))
				{
					return PieceClassification.Goblin;
				}
				if (text.Contains("statue"))
				{
					return PieceClassification.Statue;
				}
				return PieceClassification.Misc;
			}
			catch (Exception arg)
			{
				Log.LogWarning($"Failed to detect piece group for prefab {prefab.name}: {arg}");
			}
			return PieceClassification.None;
		}
	}
	internal static class PieceReqsManager
	{
		public static Piece.Requirement[] ConfigurePieceRequirements(PrefabConfig prefabConfig)
		{
			Piece.Requirement[] array = CreateRequirementsArray(prefabConfig);
			if (prefabConfig.Piece.TryGetComponent<MineRock>(out var component))
			{
				array = AddMineRockDropsToRequirements(array, component);
			}
			if (prefabConfig.Piece.TryGetComponent<MineRock5>(out var component2))
			{
				array = AddMineRock5DropsToRequirements(array, component2);
			}
			if (prefabConfig.Piece.TryGetComponent<Pickable>(out var component3))
			{
				array = AddPickableToRequirements(array, component3);
			}
			return array;
		}

		internal static Piece.Requirement[] CreateRequirementsArray(PrefabConfig config)
		{
			List<Piece.Requirement> list = new List<Piece.Requirement>();
			foreach (RequirementConfig reqConfig in config.ReadRequirements())
			{
				if (!string.IsNullOrWhiteSpace(reqConfig.Item))
				{
					ItemDrop itemDrop = ObjectDB.instance.GetItemPrefab(reqConfig.Item)?.GetComponent<ItemDrop>();
					if (!itemDrop)
					{
						config.ResourcesAvailable = false;
						Log.LogWarning(Loc.T("PieceTables.Missing_resource_Building_paused", reqConfig.Item, config.Name));
						continue;
					}
					Piece.Requirement item = new Piece.Requirement
					{
						m_resItem = itemDrop,
						m_amount = reqConfig.Amount,
						m_recover = true
					};
					list.Add(item);
				}
			}
			return list.ToArray();
		}

		internal static Piece.Requirement[] AddPickableToRequirements(Piece.Requirement[] requirements, Pickable pickable)
		{
			if (requirements == null || !pickable || !pickable.m_itemPrefab || !pickable.m_itemPrefab.TryGetComponent<ItemDrop>(out var component) || !component || component.m_itemData == null)
			{
				return requirements;
			}
			int scaledDropAmount = pickable.GetScaledDropAmount();
			foreach (Piece.Requirement requirement in requirements)
			{
				if (requirement.m_resItem.m_itemData.m_shared.m_name == component.m_itemData.m_shared.m_name)
				{
					if (requirement.m_amount < scaledDropAmount)
					{
						requirement.m_amount = scaledDropAmount;
						return requirements;
					}
					return requirements;
				}
			}
			Piece.Requirement item = new Piece.Requirement
			{
				m_resItem = component,
				m_amount = scaledDropAmount,
				m_recover = true
			};
			List<Piece.Requirement> list = requirements.ToList();
			list.Add(item);
			return list.ToArray();
		}

		internal static Piece.Requirement[] RemovePickableFromRequirements(Piece.Requirement[] requirements, Pickable pickable)
		{
			if (requirements == null || !pickable || !pickable.m_picked)
			{
				return requirements;
			}
			if (!pickable.m_itemPrefab || !pickable.m_itemPrefab.TryGetComponent<ItemDrop>(out var component))
			{
				return requirements;
			}
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData == null)
			{
				return requirements;
			}
			for (int i = 0; i < requirements.Length; i++)
			{
				Piece.Requirement requirement = requirements[i];
				if (requirement.m_resItem.m_itemData.m_shared.m_name == itemData.m_shared.m_name)
				{
					var array = DismantleRefund.Copy(requirements);
					int scaledDropAmount = pickable.GetScaledDropAmount();
					array[i].m_amount = Mathf.Clamp(requirement.m_amount - scaledDropAmount, 0, requirement.m_amount);
					return array;
				}
			}
			return requirements;
		}

		internal static Piece.Requirement[] AddMineRockDropsToRequirements(Piece.Requirement[] requirements, MineRock mineRock)
		{
			if (requirements == null || mineRock == null)
			{
				return requirements;
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock.GetAvgDrops();
			List<Piece.Requirement> list = requirements.ToList();
			foreach (DropTableExtensions.AvgItemDrop item2 in avgDrops)
			{
				string name = item2.item.m_itemData.m_shared.m_name;
				int amount = (int)Mathf.Round(item2.amount);
				bool flag = false;
				foreach (Piece.Requirement item3 in list)
				{
					if (item3.m_resItem.m_itemData.m_shared.m_name == name)
					{
						flag = true;
						if ((float)item3.m_amount < item2.amount)
						{
							item3.m_amount = amount;
						}
					}
				}
				if (!flag)
				{
					Piece.Requirement item = new Piece.Requirement
					{
						m_resItem = item2.item,
						m_amount = amount,
						m_recover = true
					};
					list.Add(item);
				}
			}
			return list.ToArray();
		}

		internal static Piece.Requirement[] RemoveMineRockDropsFromRequirements(Piece.Requirement[] requirements, MineRock mineRock)
		{
			if (requirements == null || mineRock == null)
			{
				return requirements;
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock.GetAvgDrops();
			var array = DismantleRefund.Copy(requirements);
			foreach (DropTableExtensions.AvgItemDrop item in avgDrops)
			{
				string name = item.item.m_itemData.m_shared.m_name;
				int num = (int)Mathf.Round(item.amount);
				Piece.Requirement[] array2 = array;
				foreach (Piece.Requirement requirement in array2)
				{
					if (requirement.m_resItem.m_itemData.m_shared.m_name == name)
					{
						requirement.m_amount = Mathf.Clamp(requirement.m_amount - num, 0, requirement.m_amount);
					}
				}
			}
			return array;
		}

		internal static Piece.Requirement[] AddMineRock5DropsToRequirements(Piece.Requirement[] requirements, MineRock5 mineRock5)
		{
			if (requirements == null || mineRock5 == null)
			{
				return requirements;
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock5.GetAvgDrops();
			List<Piece.Requirement> list = requirements.ToList();
			foreach (DropTableExtensions.AvgItemDrop item2 in avgDrops)
			{
				string name = item2.item.m_itemData.m_shared.m_name;
				int amount = (int)Mathf.Round(item2.amount);
				bool flag = false;
				foreach (Piece.Requirement item3 in list)
				{
					if (item3.m_resItem.m_itemData.m_shared.m_name == name)
					{
						flag = true;
						if ((float)item3.m_amount < item2.amount)
						{
							item3.m_amount = amount;
						}
					}
				}
				if (!flag)
				{
					Piece.Requirement item = new Piece.Requirement
					{
						m_resItem = item2.item,
						m_amount = amount,
						m_recover = true
					};
					list.Add(item);
				}
			}
			return list.ToArray();
		}

		internal static Piece.Requirement[] RemoveMineRock5DropsFromRequirements(Piece.Requirement[] requirements, MineRock5 mineRock5)
		{
			if (requirements == null || mineRock5 == null)
			{
				return requirements;
			}
			List<DropTableExtensions.AvgItemDrop> avgDrops = mineRock5.GetAvgDrops();
			var array = DismantleRefund.Copy(requirements);
			foreach (DropTableExtensions.AvgItemDrop item in avgDrops)
			{
				string name = item.item.m_itemData.m_shared.m_name;
				int num = (int)Mathf.Round(item.amount);
				Piece.Requirement[] array2 = array;
				foreach (Piece.Requirement requirement in array2)
				{
					if (requirement.m_resItem.m_itemData.m_shared.m_name == name)
					{
						requirement.m_amount = Mathf.Clamp(requirement.m_amount - num, 0, requirement.m_amount);
					}
				}
			}
			return array;
		}
	}
	[HarmonyPatch]
	internal static class PieceTableManager
	{
		private sealed class PieceTableConfig
		{
			public bool HideAdvancedMenu;

			public bool CanRemovePieces;

			public PieceTableConfig(bool hideAdvancedMenu, bool canRemovePieces)
			{
				HideAdvancedMenu = hideAdvancedMenu;
				CanRemovePieces = canRemovePieces;
			}
		}

		private static readonly Dictionary<PieceTable, List<GameObject>> AddedPrefabs = new Dictionary<PieceTable, List<GameObject>>();

		private static readonly Dictionary<PieceTable, HashSet<int>> AddedPrefabsHashMap = new Dictionary<PieceTable, HashSet<int>>();

		private static readonly Dictionary<PieceTable, PieceTableConfig> DefaultPieceTableValuesMap = new Dictionary<PieceTable, PieceTableConfig>();

		private static readonly HashSet<PieceTable> PieceTablesCache = new HashSet<PieceTable>();

		[HarmonyPostfix]
		[HarmonyPriority(800)]
		[HarmonyPatch(typeof(ZNetScene), "Awake")]
		private static void InitPieceTableDefaults()
		{
			Initialize();
		}

		public static void Initialize()
		{
			Log.LogInfo("Initializing PieceTableManager");
			if (PieceTablesCache.Count == 0)
			{
				PieceTablesCache.UnionWith(UnityEngine.Resources.FindObjectsOfTypeAll<PieceTable>());
			}
			else
			{
				PieceTablesCache.UnionWith(PieceManager.Instance.GetPieceTables());
			}
			foreach (PieceTable item in PieceTablesCache)
			{
				Log.LogInfo("Found piece table: " + item.name, Log.InfoLevel.Medium);
				if (!DefaultPieceTableValuesMap.ContainsKey(item))
				{
					Log.LogInfo("Initializing default values for piece table: " + item.name, Log.InfoLevel.Medium);
					DefaultPieceTableValuesMap.Add(item, new PieceTableConfig(item.m_hideAdvancedMenu, item.m_canRemovePieces));
				}
			}
		}

		public static bool WasPieceAddedToPieceTable(PieceTable pieceTable, Piece piece)
		{
			if (!piece)
			{
				Log.LogWarning("Could not check if piece was added to piece table because piece is not valid.");
				return false;
			}
			if (AddedPrefabsHashMap.TryGetValue(pieceTable, out var value))
			{
				return value.Contains(piece.gameObject.GetPrefabName().GetStableHashCode());
			}
			return false;
		}

		public static bool CanToolRemovePiece(PieceTable pieceTable, Piece piece)
		{
			if (WasPieceAddedToPieceTable(pieceTable, piece))
			{
				return true;
			}
			if (pieceTable.m_canRemoveFeasts && (bool)piece && ((bool)piece.GetComponent<Feast>() || (piece.TryGetComponent<ItemDrop>(out var component) && (bool)component && component.IsPiece())))
			{
				return true;
			}
			if (DefaultPieceTableValuesMap.TryGetValue(pieceTable, out var value))
			{
				return value.CanRemovePieces;
			}
			return pieceTable.m_canRemovePieces;
		}

		internal static void Restore()
		{
			foreach (var pair in DefaultPieceTableValuesMap)
			{
				var table = pair.Key;
				if (!table) continue;
				RemoveAllCustomPiecesFromPieceTable(table);
				table.m_hideAdvancedMenu = pair.Value.HideAdvancedMenu;
				table.m_canRemovePieces = pair.Value.CanRemovePieces;
			}
			AddedPrefabs.Clear();
			AddedPrefabsHashMap.Clear();
			PieceTablesCache.Clear();
			DefaultPieceTableValuesMap.Clear();
		}

		internal static string TableName(PrefabConfig config) => PieceTables.GetInternalName(config.Rule.PieceTable);

		internal static void UpdatePieceTable(PieceTable pieceTable, IEnumerable<PrefabConfig> prefabConfigs)
		{
			RemoveAllCustomPiecesFromPieceTable(pieceTable);
			var sortedPieceGroups = new SortedPieceGroups();
			foreach (var config in prefabConfigs) sortedPieceGroups.Add(config);
			if (!DefaultPieceTableValuesMap.ContainsKey(pieceTable))
			{
				Log.LogInfo("Initializing default values for piece table: " + pieceTable.name, Log.InfoLevel.Medium);
				DefaultPieceTableValuesMap.Add(pieceTable, new PieceTableConfig(pieceTable.m_hideAdvancedMenu, pieceTable.m_canRemovePieces));
			}
			if (!sortedPieceGroups.IsEmpty())
			{
				pieceTable.m_hideAdvancedMenu = false;
				pieceTable.m_canRemovePieces = true;
			}
			else if (pieceTable.name == "_CultivatorPieceTable")
			{
				pieceTable.m_hideAdvancedMenu = DefaultPieceTableValuesMap[pieceTable].HideAdvancedMenu;
				pieceTable.m_canRemovePieces = true;
			}
			else
			{
				pieceTable.m_hideAdvancedMenu = DefaultPieceTableValuesMap[pieceTable].HideAdvancedMenu;
				pieceTable.m_canRemovePieces = DefaultPieceTableValuesMap[pieceTable].CanRemovePieces;
			}
			foreach (List<GameObject> item in sortedPieceGroups)
			{
				foreach (GameObject item2 in item)
				{
					AddPieceToPieceTable(item2, pieceTable);
				}
			}
		}

		private static bool AddPieceToPieceTable(GameObject prefab, PieceTable pieceTable)
		{
			return AddPieceToPieceTable(prefab.GetComponent<Piece>() ?? throw new Exception("Prefab " + prefab.name + " has no Piece component."), pieceTable);
		}

		private static bool AddPieceToPieceTable(Piece piece, PieceTable pieceTable)
		{
			if (!piece || !pieceTable || pieceTable.m_pieces == null || pieceTable.m_pieces.Contains(piece.gameObject))
			{
				return false;
			}
			GameObject gameObject = piece.gameObject;
			int stableHashCode = gameObject.name.GetStableHashCode();
			if ((bool)ZNetScene.instance && !ZNetScene.instance.m_namedPrefabs.ContainsKey(stableHashCode))
			{
				RegisterToZNetScene(gameObject);
			}
			pieceTable.m_pieces.Add(gameObject);
			if (!AddedPrefabs.ContainsKey(pieceTable))
			{
				AddedPrefabs.Add(pieceTable, new List<GameObject>());
				AddedPrefabsHashMap.Add(pieceTable, new HashSet<int>());
			}
			AddedPrefabs[pieceTable].Add(gameObject);
			AddedPrefabsHashMap[pieceTable].Add(stableHashCode);
			Log.LogInfo("Added Piece " + piece.m_name + " to PieceTable " + pieceTable.name, Log.InfoLevel.High);
			return true;
		}

		private static void RegisterToZNetScene(GameObject gameObject)
		{
			ZNetScene instance = ZNetScene.instance;
			if (!instance)
			{
				return;
			}
			string name = gameObject.name;
			int stableHashCode = name.GetStableHashCode();
			if (instance.m_namedPrefabs.ContainsKey(stableHashCode))
			{
				Log.LogDebug("Prefab " + name + " already in ZNetScene");
				return;
			}
			if (gameObject.GetComponent<ZNetView>() != null)
			{
				instance.m_prefabs.Add(gameObject);
			}
			else
			{
				instance.m_nonNetViewPrefabs.Add(gameObject);
			}
			instance.m_namedPrefabs.Add(stableHashCode, gameObject);
			Log.LogDebug("Added prefab " + name);
		}

		private static void RemoveAllCustomPiecesFromPieceTable(PieceTable pieceTable)
		{
			if (pieceTable == null)
			{
				Log.LogError("Piece table is null!");
			}
			if (!AddedPrefabs.TryGetValue(pieceTable, out var value) || !AddedPrefabsHashMap.TryGetValue(pieceTable, out var value2))
			{
				return;
			}
			int count = value.Count;
			if (count == 0)
			{
				return;
			}
			for (int num = count - 1; num > -1; num--)
			{
				if (!value[num]) continue;
				int stableHashCode = value[num].name.GetStableHashCode();
				if (RemovePieceFromPieceTable(value[num], pieceTable))
				{
					value2.Remove(stableHashCode);
					value.RemoveAt(num);
				}
			}
			Log.LogInfo($"Removed {count - value.Count} custom pieces", Log.InfoLevel.Medium);
		}

		private static bool RemovePieceFromPieceTable(GameObject prefab, PieceTable pieceTable)
		{
			try
			{
				if (pieceTable.m_pieces.Contains(prefab))
				{
					pieceTable.m_pieces.Remove(prefab);
					return true;
				}
				return false;
			}
			catch (Exception arg)
			{
				Log.LogInfo($"{prefab.name}: {arg}", Log.InfoLevel.Medium);
				return false;
			}
		}
	}
	internal class UsageTagManager
	{
		private static readonly Dictionary<string, Piece.UsageTagFlags> Cache = new Dictionary<string, Piece.UsageTagFlags>();

		internal static Piece.UsageTagFlags GetPieceUsage(PrefabConfig prefabConfig)
		{
			if (Cache.ContainsKey(prefabConfig.Name))
			{
				return Cache[prefabConfig.Name];
			}
			Piece.UsageTagFlags usageTagFlags = DetectUsageTag(prefabConfig.Prefab);
			Cache[prefabConfig.Name] = usageTagFlags;
			return usageTagFlags;
		}

		internal static Piece.UsageTagFlags GetPieceUsage(GameObject prefab)
		{
			if (Cache.ContainsKey(prefab.name))
			{
				return Cache[prefab.name];
			}
			Piece.UsageTagFlags usageTagFlags = DetectUsageTag(prefab);
			Cache[prefab.name] = usageTagFlags;
			return usageTagFlags;
		}

		private static Piece.UsageTagFlags DetectUsageTag(GameObject prefab)
		{
			string text = prefab.name.ToLower();
			Piece component = prefab.GetComponent<Piece>();
			Piece.UsageTagFlags usageTagFlags = component.m_category switch
			{
				Piece.PieceCategory.Misc => Piece.UsageTagFlags.Misc, 
				Piece.PieceCategory.Crafting => Piece.UsageTagFlags.Crafting, 
				Piece.PieceCategory.BuildingWorkbench => Piece.UsageTagFlags.Building, 
				Piece.PieceCategory.BuildingStonecutter => Piece.UsageTagFlags.Building, 
				Piece.PieceCategory.Furniture => Piece.UsageTagFlags.Furniture, 
				Piece.PieceCategory.DeepNorth => (Piece.UsageTagFlags)0, 
				Piece.PieceCategory.Feasts => Piece.UsageTagFlags.Feasts, 
				Piece.PieceCategory.Food => Piece.UsageTagFlags.Food, 
				Piece.PieceCategory.Meads => Piece.UsageTagFlags.Meads, 
				_ => (Piece.UsageTagFlags)0, 
			};
			if (text.Contains("chest") || (bool)prefab.GetComponent<Container>() || (bool)prefab.GetComponent<ItemStand>())
			{
				usageTagFlags |= Piece.UsageTagFlags.Storage;
			}
			if ((bool)prefab.GetComponent<Door>())
			{
				usageTagFlags |= Piece.UsageTagFlags.Doors;
			}
			if (component.m_comfortGroup == Piece.ComfortGroup.Fire || (bool)component.GetComponent<Fireplace>() || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "torch", "lantern", "demister") || (bool)BuildingPieces.Extensions.TransformExtensions.FindDeepChild(prefab.transform, "FireWarmth") || (bool)prefab.GetComponentInChildren<Demister>(includeInactive: true))
			{
				usageTagFlags |= Piece.UsageTagFlags.Lighting;
			}
			if (component.m_category != Piece.PieceCategory.Crafting && prefab.HasAnyComponent("CraftingStation", "StationExtension", "CookingStation", "Smelter", "Fermenter", "Beehive", "WispSpawner", "SapCollector"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Crafting;
			}
			if ((bool)prefab.GetComponent<Ship>() || (bool)prefab.GetComponent<Vagon>() || (bool)component.GetComponent<TeleportWorld>())
			{
				usageTagFlags |= Piece.UsageTagFlags.Transport;
			}
			if (text.Contains("armorstand") || (bool)prefab.GetComponent<ArmorStand>())
			{
				usageTagFlags |= Piece.UsageTagFlags.Decor;
			}
			else if (component.m_comfortGroup == Piece.ComfortGroup.Banner || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "banner", "curtain", "drape", "cloth_hanging"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Decor;
			}
			else if (text.Contains("statue"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Decor;
			}
			else if (component.m_comfortGroup == Piece.ComfortGroup.Carpet || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "rug", "carpet"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Decor;
			}
			else if ((bool)component.GetComponent<ItemStand>() || (bool)component.GetComponent<Sign>())
			{
				usageTagFlags |= Piece.UsageTagFlags.Decor;
			}
			if (component.m_comfort > 0)
			{
				usageTagFlags |= Piece.UsageTagFlags.Furniture;
			}
			else if (((bool)prefab.GetComponent<Chair>() || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "chair", "throne", "bench", "stool") || component.m_comfortGroup == Piece.ComfortGroup.Chair) && !prefab.HasAnyComponent("CraftingStation", "StationExtension"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Furniture;
			}
			else if (component.m_comfortGroup == Piece.ComfortGroup.Table || (text.Contains("table") && !prefab.HasAnyComponent("CraftingStation", "StationExtension", "MapTable")))
			{
				usageTagFlags |= Piece.UsageTagFlags.Furniture;
			}
			else if ((bool)prefab.GetComponent<Bed>() || text.Contains("bed"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Furniture;
			}
			if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "stair", "ladder", "ramp"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Stairs;
			}
			if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "wall", "window", "fence"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Wall;
			}
			if (text.EndsWith("pile") || text.EndsWith("stack"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Stacks;
			}
			if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "floor", "slap"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Floor;
			}
			if (text.Contains("roof"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Roof;
			}
			if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "beam", "pole", "pillar", "arch", "sharpstakes"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Building;
			}
			if (BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "pole", "beam", "cross", "pillar"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Architecture;
			}
			if (prefab.HasAnyComponent("PrivateArea", "ShieldGenerator", "Turret") || BuildingPieces.Extensions.StringExtensions.ContainsAny(text, "stakes", "spikes"))
			{
				usageTagFlags |= Piece.UsageTagFlags.Defense;
			}
			return usageTagFlags;
		}
	}
}
