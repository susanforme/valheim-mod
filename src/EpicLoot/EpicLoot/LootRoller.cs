using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Common;
using EpicLoot.Biomes;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.GatedItemType;
using EpicLoot.General;
using EpicLoot.LegendarySystem;
using EpicLoot.Magic.MagicItemEffects;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using JetBrains.Annotations;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot;

public static class LootRoller
{
	private sealed class LootOutput
	{
		public readonly List<GameObject> Objects;

		public readonly List<ItemDrop.ItemData> Items;

		private LootOutput(List<GameObject> objects, List<ItemDrop.ItemData> items)
		{
			Objects = objects;
			Items = items;
		}

		public static LootOutput ForObjects()
		{
			return new LootOutput(new List<GameObject>(), null);
		}

		public static LootOutput ForItems()
		{
			return new LootOutput(null, new List<ItemDrop.ItemData>());
		}

		public ItemDrop.ItemData Create(GameObject prefab, Vector3 dropPoint, out ItemDrop itemDrop)
		{
			if (Objects != null)
			{
				GameObject gameObject = SpawnLootForDrop(prefab, dropPoint, initializeObject: true);
				Objects.Add(gameObject);
				itemDrop = gameObject.GetComponent<ItemDrop>();
				if (!(itemDrop != null))
				{
					return null;
				}
				return itemDrop.m_itemData;
			}
			itemDrop = null;
			ItemDrop.ItemData itemData = CreateLootItemData(prefab);
			if (itemData != null)
			{
				Items.Add(itemData);
			}
			return itemData;
		}
	}

	public static LootConfig Config;

	public static readonly Dictionary<string, LootItemSet> ItemSets = new Dictionary<string, LootItemSet>();

	public static readonly Dictionary<string, List<LootTable>> LootTables = new Dictionary<string, List<LootTable>>();

	private static readonly Dictionary<string, LootTable> CreatureOverrides = new Dictionary<string, LootTable>();

	private static readonly HashSet<string> _aliasKeys = new HashSet<string>();

	private static readonly HashSet<string> _warnedLootTables = new HashSet<string>();

	private const string DefaultShardStoneSet = "ShardStone_None";

	public const int MaxSocketCount = 6;

	private static readonly Dictionary<ItemRarity, float[][]> DefaultSocketCounts = new Dictionary<ItemRarity, float[][]>
	{
		{
			ItemRarity.Magic,
			new float[2][]
			{
				new float[2] { 0f, 90f },
				new float[2] { 1f, 10f }
			}
		},
		{
			ItemRarity.Rare,
			new float[2][]
			{
				new float[2] { 0f, 75f },
				new float[2] { 1f, 25f }
			}
		},
		{
			ItemRarity.Epic,
			new float[3][]
			{
				new float[2] { 0f, 50f },
				new float[2] { 1f, 45f },
				new float[2] { 2f, 5f }
			}
		},
		{
			ItemRarity.Legendary,
			new float[3][]
			{
				new float[2] { 0f, 15f },
				new float[2] { 1f, 55f },
				new float[2] { 2f, 30f }
			}
		},
		{
			ItemRarity.Mythic,
			new float[4][]
			{
				new float[2] { 0f, 5f },
				new float[2] { 1f, 30f },
				new float[2] { 2f, 40f },
				new float[2] { 3f, 25f }
			}
		},
		{
			ItemRarity.Ancient,
			new float[4][]
			{
				new float[2] { 1f, 20f },
				new float[2] { 2f, 40f },
				new float[2] { 3f, 30f },
				new float[2] { 4f, 10f }
			}
		}
	};

	private static readonly Dictionary<ItemRarity, float[][]> DefaultMagicEffectsCount = new Dictionary<ItemRarity, float[][]>
	{
		{
			ItemRarity.Magic,
			new float[3][]
			{
				new float[2] { 1f, 80f },
				new float[2] { 2f, 18f },
				new float[2] { 3f, 2f }
			}
		},
		{
			ItemRarity.Rare,
			new float[3][]
			{
				new float[2] { 2f, 80f },
				new float[2] { 3f, 18f },
				new float[2] { 4f, 2f }
			}
		},
		{
			ItemRarity.Epic,
			new float[3][]
			{
				new float[2] { 3f, 80f },
				new float[2] { 4f, 18f },
				new float[2] { 5f, 2f }
			}
		},
		{
			ItemRarity.Legendary,
			new float[3][]
			{
				new float[2] { 4f, 80f },
				new float[2] { 5f, 18f },
				new float[2] { 6f, 2f }
			}
		},
		{
			ItemRarity.Mythic,
			new float[3][]
			{
				new float[2] { 5f, 80f },
				new float[2] { 6f, 18f },
				new float[2] { 7f, 2f }
			}
		},
		{
			ItemRarity.Ancient,
			new float[3][]
			{
				new float[2] { 6f, 80f },
				new float[2] { 7f, 18f },
				new float[2] { 8f, 2f }
			}
		}
	};

	private static readonly HashSet<ItemRarity> _warnedMissingSocketCounts = new HashSet<ItemRarity>();

	private static readonly HashSet<ItemRarity> _warnedInvalidSocketCounts = new HashSet<ItemRarity>();

	private static readonly HashSet<ItemRarity> _warnedMissingEffectCounts = new HashSet<ItemRarity>();

	private static readonly HashSet<ItemRarity> _warnedInvalidEffectCounts = new HashSet<ItemRarity>();

	private static WeightedRandomCollection<KeyValuePair<int, float>> _weightedDropCountTable;

	private static WeightedRandomCollection<LootDrop> _weightedLootTable;

	private static WeightedRandomCollection<KeyValuePair<LootDropType, float>> _weightedDropTypeTable;

	private static WeightedRandomCollection<MagicItemEffectDefinition> _weightedEffectTable;

	private static WeightedRandomCollection<KeyValuePair<int, float>> _weightedEffectCountTable;

	private static WeightedRandomCollection<KeyValuePair<int, float>> _weightedSocketCountTable;

	private static WeightedRandomCollection<KeyValuePair<ItemRarity, float>> _weightedRarityTable;

	private static WeightedRandomCollection<LegendaryInfo> _weightedUniqueTable;

	public static bool CheatRollingItem = false;

	public static int CheatEffectCount;

	public static int CheatSocketCount = -1;

	public static bool CheatDisableGating;

	public static bool CheatForceMagicEffect;

	public static int CheatEffectRarityTier;

	public static bool CheatEffectRarityFirstOnly;

	public static string ForcedMagicEffect = "";

	public static string CheatForceUniqueID;

	public static ItemRarity? CheatForceUniqueRarity;

	public const string LuckZdoValueKey = "el-luck";

	private static float GlobalStarLootScaling
	{
		get
		{
			if (ELConfig.StarLootScaling != null)
			{
				return Mathf.Clamp(ELConfig.StarLootScaling.Value, 0f, 3f);
			}
			return 1f;
		}
	}

	public static event Action OnSetupLootTables;

	public static void Initialize(LootConfig lootConfig)
	{
		if (lootConfig == null)
		{
			EpicLoot.LogWarning("LootRoller.Initialize called with a null config; keeping the currently loaded loot tables.");
			return;
		}
		Config = lootConfig;
		_weightedDropCountTable = new WeightedRandomCollection<KeyValuePair<int, float>>();
		_weightedLootTable = new WeightedRandomCollection<LootDrop>();
		_weightedDropTypeTable = new WeightedRandomCollection<KeyValuePair<LootDropType, float>>();
		_weightedEffectTable = new WeightedRandomCollection<MagicItemEffectDefinition>();
		_weightedEffectCountTable = new WeightedRandomCollection<KeyValuePair<int, float>>();
		_weightedSocketCountTable = new WeightedRandomCollection<KeyValuePair<int, float>>();
		_weightedRarityTable = new WeightedRandomCollection<KeyValuePair<ItemRarity, float>>();
		_weightedUniqueTable = new WeightedRandomCollection<LegendaryInfo>();
		ItemSets.Clear();
		LootTables.Clear();
		CreatureOverrides.Clear();
		_aliasKeys.Clear();
		_warnedLootTables.Clear();
		_warnedMissingSocketCounts.Clear();
		_warnedInvalidSocketCounts.Clear();
		_warnedMissingEffectCounts.Clear();
		_warnedInvalidEffectCounts.Clear();
		AddItemSets(lootConfig.ItemSets);
		AddLootTables(lootConfig.LootTables);
		EliteRunestoneTables.OnLootTablesLoaded();
		OnSetupLootTables?.Invoke();
	}

	public static LootConfig GetCFG()
	{
		return Config;
	}

	private static void AddItemSets([NotNull] IEnumerable<LootItemSet> itemSets)
	{
		foreach (LootItemSet itemSet in itemSets)
		{
			if (string.IsNullOrEmpty(itemSet.Name))
			{
				EpicLoot.LogWarning("Tried to add ItemSet with no name!");
			}
			else if (!ItemSets.ContainsKey(itemSet.Name))
			{
				if (LootDenyList.ManualOnly(itemSet.Name)) continue;
				ItemSets.Add(itemSet.Name, new LootItemSet
				{
					Name = itemSet.Name,
					Loot = itemSet.Loot.Where(LootDenyList.RandomCandidate).ToArray()
				});
			}
		}
	}

	public static void AddLootTables([NotNull] IEnumerable<LootTable> lootTables)
	{
		foreach (LootTable item in lootTables.Where((LootTable x) => x.RefObject == null || x.RefObject == ""))
		{
			AddLootTable(item);
		}
		foreach (LootTable item2 in lootTables.Where((LootTable x) => x.RefObject != null && x.RefObject != ""))
		{
			AddLootTable(item2);
		}
	}

	public static void RemoveLootTables([NotNull] IEnumerable<LootTable> lootTables)
	{
		foreach (LootTable lootTable in lootTables)
		{
			if (lootTable != null && lootTable.Object != null && LootTables.TryGetValue(lootTable.Object, out var value))
			{
				value.Remove(lootTable);
			}
		}
	}

	public static void AddLootTable([NotNull] LootTable lootTable)
	{
		string text = lootTable.Object;
		if (string.IsNullOrEmpty(text))
		{
			EpicLoot.LogError("Loot table missing Object name!");
			return;
		}
		if (LootTableMigration.Normalize(lootTable) && _warnedLootTables.Add("flat:" + text))
		{
			EpicLoot.LogWarningForce("Loot table '" + text + "' uses the deprecated flat Drops/Loot form. It was converted to LeveledLoot level 1; please update it to LeveledLoot.");
		}
		if (!LootTables.ContainsKey(text))
		{
			LootTables.Add(text, new List<LootTable>());
		}
		string refObject = lootTable.RefObject;
		if (string.IsNullOrEmpty(refObject))
		{
			if (_aliasKeys.Remove(text))
			{
				LootTables[text] = new List<LootTable>();
				CreatureOverrides.Remove(text);
			}
			LootTables[text].Add(lootTable);
		}
		else if (!LootTables.ContainsKey(refObject))
		{
			EpicLoot.LogError("Loot table '" + text + "' references missing RefObject '" + refObject + "'!");
		}
		else
		{
			LootTables[text] = LootTables[refObject];
			_aliasKeys.Add(text);
			if (lootTable.StarMultiplier.HasValue || lootTable.Modifiers != null || lootTable.StarScaling != null)
			{
				CreatureOverrides[text] = lootTable;
			}
			else
			{
				CreatureOverrides.Remove(text);
			}
		}
	}

	public static LootTable GetCreatureOverride(string objectName)
	{
		if (objectName == null || !CreatureOverrides.TryGetValue(objectName, out var value))
		{
			return null;
		}
		return value;
	}

	public static List<GameObject> RollLootTableAndSpawnObjects(List<LootTable> lootTables, int level, string objectName, Vector3 dropPoint)
	{
		return RollLootTableAndSpawnObjects(lootTables, level, objectName, dropPoint, allowBonusRolls: true);
	}

	public static List<GameObject> RollLootTableAndSpawnObjects(List<LootTable> lootTables, int level, string objectName, Vector3 dropPoint, bool allowBonusRolls)
	{
		LootOutput lootOutput = LootOutput.ForObjects();
		RollLootTableInternal(lootTables, level, objectName, dropPoint, lootOutput, allowBonusRolls);
		return lootOutput.Objects;
	}

	public static List<GameObject> RollLootTableAndSpawnObjects(LootTable lootTable, int level, string objectName, Vector3 dropPoint)
	{
		LootOutput lootOutput = LootOutput.ForObjects();
		RollLootTableInternal(lootTable, level, objectName, dropPoint, lootOutput);
		return lootOutput.Objects;
	}

	public static List<ItemDrop.ItemData> RollLootTable(List<LootTable> lootTables, int level, string objectName, Vector3 dropPoint)
	{
		LootOutput lootOutput = LootOutput.ForItems();
		RollLootTableInternal(lootTables, level, objectName, dropPoint, lootOutput, allowBonusRolls: true);
		return lootOutput.Items;
	}

	public static List<ItemDrop.ItemData> RollLootTable(LootTable lootTable, int level, string objectName, Vector3 dropPoint)
	{
		return RollLootTable(new List<LootTable> { lootTable }, level, objectName, dropPoint);
	}

	public static List<ItemDrop.ItemData> RollLootTable(string lootTableName, int level, string objectName, Vector3 dropPoint)
	{
		List<LootTable> lootTable = GetLootTable(lootTableName);
		if (lootTable == null)
		{
			return new List<ItemDrop.ItemData>();
		}
		return RollLootTable(lootTable, level, objectName, dropPoint);
	}

	internal static List<ItemDrop.ItemData> RollLootTable(List<LootTable> lootTables, int level, string objectName, Vector3 dropPoint, LootRollOptions options)
	{
		LootOutput lootOutput = LootOutput.ForItems();
		RollLootTableInternal(lootTables, level, objectName, dropPoint, lootOutput, options.BonusRolls, options);
		return lootOutput.Items;
	}

	internal static List<GameObject> RollLootTableAndSpawnObjects(List<LootTable> lootTables, int level, string objectName, Vector3 dropPoint, LootRollOptions options)
	{
		LootOutput lootOutput = LootOutput.ForObjects();
		RollLootTableInternal(lootTables, level, objectName, dropPoint, lootOutput, options.BonusRolls, options);
		return lootOutput.Objects;
	}

	private static void RollLootTableInternal(IEnumerable<LootTable> lootTables, int level, string objectName, Vector3 dropPoint, LootOutput output, bool allowBonusRolls, LootRollOptions options = null)
	{
		List<LootTable> list = lootTables.ToList();
		int num = options?.Rolls ?? 1;
		if (allowBonusRolls && !AnyItemSpawnCheatsActive())
		{
			int num2 = Prosperity.RollBonusRolls(dropPoint);
			if (num2 > 0)
			{
				EpicLoot.Log($"Prosperity: {num2} bonus loot rolls for {objectName}.");
				num += num2;
			}
		}
		for (int i = 0; i < num; i++)
		{
			foreach (LootTable item in list)
			{
				RollLootTableInternal(item, level, objectName, dropPoint, output, options);
			}
		}
	}

	internal static ItemDrop.ItemData CreateLootItemData(GameObject prefab)
	{
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component == null || component.m_itemData == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = component.m_itemData.Clone();
		itemData.m_dropPrefab = prefab;
		itemData.m_worldLevel = Game.m_worldLevel;
		itemData.InitializeCustomData();
		global::EpicLoot.Crafting.ItemDrop_Awake_Patch.InitializeItemData(itemData, out var _);
		return itemData;
	}

	public static bool AnyItemSpawnCheatsActive()
	{
		if (!CheatRollingItem && !CheatDisableGating && !CheatForceMagicEffect && string.IsNullOrEmpty(CheatForceUniqueID) && CheatEffectCount <= 0)
		{
			return CheatEffectRarityTier > 0;
		}
		return true;
	}

	public static Dictionary<string, float> GetLootTableChances(Vector3 location, List<LootTable> LootTables)
	{
		Dictionary<string, float> results = new Dictionary<string, float>();
		foreach (LootTable LootTable in LootTables)
		{
			LootDrop[] levelOneLoot = GetLevelOneLoot(LootTable);
			foreach (LootDrop ld in levelOneLoot)
			{
				if (!LootDenyList.RandomCandidate(ld)) continue;
				if (ItemSets.ContainsKey(ld.Item))
				{
					ItemSets[ld.Item].Loot.ToList().ForEach((LootDrop x) =>
					{
						if (!LootDenyList.RandomCandidate(x)) return;
						if (results.ContainsKey(x.Item))
						{
							results[x.Item] += ld.Weight;
						}
						else
						{
							results.Add(x.Item, ld.Weight);
						}
					});
				}
				if (results.ContainsKey(ld.Item))
				{
					results[ld.Item] += ld.Weight;
				}
				else
				{
					results.Add(ld.Item, ld.Weight);
				}
			}
		}
		return results;
	}

	public static List<ItemDrop.ItemData> RollLootNoTableWithSpecifics(Vector3 location, List<LootTable> lootTables, int numResults = 1, ItemRarity rarity = ItemRarity.Magic, bool luckUpgradesRarity = true, int luckUpgradesRarityFactor = 2, float powerLevelMod = 1f)
	{
		float luckFactor = GetLuckFactor(location);
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		new HashSet<string>();
		int num = 0;
		if (lootTables == null || lootTables.Count == 0)
		{
			EpicLoot.LogWarning("RollLootNoTableWithSpecifics called with no loot tables; returning no loot.");
			return list;
		}
		int num2 = numResults / lootTables.Count;
		if (num2 < 1)
		{
			num2 = 1;
		}
		int num3 = -1;
		int num4 = 0;
		while (list.Count < numResults)
		{
			if (list.Count == num3)
			{
				num4++;
				if (num4 >= 3)
				{
					EpicLoot.LogWarningForce($"Loot roll stalled after {list.Count}/{numResults} results " + $"({num} failures); returning what was rolled. Check iteminfo/loottables for invalid items.");
					break;
				}
			}
			else
			{
				num4 = 0;
			}
			num3 = list.Count;
			foreach (LootTable item in lootTables.shuffleList())
			{
				if (list.Count >= numResults)
				{
					break;
				}
				ItemRarity rarity2 = rarity;
				if (luckUpgradesRarity)
				{
					LootDrop lootDrop = new LootDrop
					{
						Rarity = new float[Rarities.Count]
					};
					if (rarity == Rarities.Highest)
					{
						lootDrop.Rarity[(int)rarity] = 100f;
					}
					else
					{
						lootDrop.Rarity[(int)rarity] = 100 - luckUpgradesRarityFactor;
						lootDrop.Rarity[(int)(rarity + 1)] = luckUpgradesRarityFactor;
					}
					rarity2 = RollItemRarity(lootDrop, luckFactor);
				}
				LootDrop[] levelOneLoot = GetLevelOneLoot(item);
				List<LootDrop> list2 = new List<LootDrop>();
				LootDrop[] array = levelOneLoot;
				foreach (LootDrop lootDrop2 in array)
				{
					if (!LootDenyList.RandomCandidate(lootDrop2)) continue;
					list2.Add(new LootDrop
					{
						Item = lootDrop2.Item,
						Weight = lootDrop2.Weight,
						Rarity = new float[1] { 1f }
					});
				}
				if (list2.Count == 0) continue;
				_weightedLootTable.Setup(list2, (LootDrop x) => x.Weight);
				List<LootDrop> list3 = _weightedLootTable.Roll(Math.Min(num2, numResults - list.Count));
				EpicLoot.Log($"Available Loot ({levelOneLoot.Length}) for table: {item.Object}");
				array = levelOneLoot;
				foreach (LootDrop obj in array)
				{
					string arg = obj?.Item ?? "Invalid/Null";
					float num5 = obj?.Weight ?? (-1f);
					EpicLoot.Log($"Item: {arg} - Rarity Count: {rarity} - Weight: {num5}");
				}
				EpicLoot.Log($"Selected Drops from: {item.Object} - {list3.Count}");
				foreach (LootDrop item2 in list3)
				{
					if (list.Count >= numResults)
					{
						break;
					}
					string text = ((!string.IsNullOrEmpty(item2?.Item)) ? item2.Item : "Invalid Item Name");
					int num6;
					if (item2 != null)
					{
						float[] rarity3 = item2.Rarity;
						if (rarity3 != null)
						{
							_ = rarity3.Length;
							if (true)
							{
								num6 = item2.Rarity.Length;
								goto IL_02fa;
							}
						}
					}
					num6 = -1;
					goto IL_02fa;
					IL_02fa:
					int num7 = num6;
					EpicLoot.Log($"Item: {text} - Rarity Count: {num7} - Weight: {item2.Weight}");
					if (text == "Invalid Item Name")
					{
						num++;
						continue;
					}
					string text2 = (CheatDisableGating ? GatedItemTypeHelper.GetGatedItemNameFromItemOrType(item2.Item, GatedItemTypeMode.Unlimited) : GatedItemTypeHelper.GetGatedItemNameFromItemOrType(item2.Item, EpicLoot.GetGatedItemTypeMode()));
					if (string.IsNullOrEmpty(text2))
					{
						num++;
						continue;
					}
					if (PrefabManager.Instance.GetPrefab(text2) == null)
					{
						num++;
						continue;
					}
					GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(text2);
					if (itemPrefab == null)
					{
						num++;
						continue;
					}
					ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
					if (component == null || !EpicLoot.CanBeMagicItem(component.m_itemData))
					{
						num++;
						continue;
					}
					ItemDrop.ItemData itemData = CreateLootItemData(itemPrefab);
					if (itemData == null)
					{
						num++;
						continue;
					}
					MagicItem magicItem = RollMagicItem(rarity2, itemData, luckFactor, powerLevelMod);
					if (CheatForceMagicEffect)
					{
						AddDebugMagicEffects(magicItem);
					}
					API.WithChangeReason("LootRoll", () =>
					{
						itemData.SaveMagicItem(magicItem);
					});
					InitializeMagicItem(itemData);
					API.RaiseLootGenerated(itemData);
					list.Add(itemData);
				}
			}
		}
		if (num > 0)
		{
			EpicLoot.LogWarningForce($"{num} during item selection, this may have triggered a fallback. " + "Ensure your iteminfo does not have invalid items.");
		}
		return list;
	}

	private static void RollLootTableInternal(LootTable lootTable, int level, string objectName, Vector3 dropPoint, LootOutput output, LootRollOptions options = null)
	{
		if (lootTable == null || level <= 0 || string.IsNullOrEmpty(objectName))
		{
			return;
		}
		LootTableMigration.Normalize(lootTable);
		float luckFactor = options?.Luck ?? GetLuckFactor(dropPoint);
		LootResultKind lootResultKind = options?.Blocked ?? LootResultKind.None;
		LootRollPlan lootRollPlan = PlanRoll(lootTable, level, objectName);
		if (lootRollPlan.DropsAnchor == null)
		{
			if (_warnedLootTables.Add($"nodrops:{lootTable.Object}:{lootRollPlan.Scaling.EffectiveLevel}"))
			{
				EpicLoot.LogWarning("Loot table (" + lootTable.Object + ") has no Drops at or below level " + $"{lootRollPlan.Scaling.EffectiveLevel:0.##} (rolled for {objectName}); nothing drops.");
			}
			return;
		}
		List<KeyValuePair<int, float>> list = LootScalingMath.ScaleDropChance(ToDropList(lootRollPlan.DropsAnchor.Drops), lootRollPlan.DropChanceAdd);
		if (EpicLoot.AlwaysDropCheat)
		{
			list = list.Where((KeyValuePair<int, float> x) => x.Key > 0).ToList();
		}
		else
		{
			float rate = Mathf.Clamp(ELConfig.GlobalDropRateModifier.Value, 0f, 4f) * lootRollPlan.DropRate;
			list = LootScalingMath.ApplyDropRate(list, rate);
		}
		_weightedDropCountTable.Setup(list, (KeyValuePair<int, float> dropPair) => dropPair.Value);
		if (_weightedDropCountTable.TotalWeight <= 0f)
		{
			return;
		}
		int key = _weightedDropCountTable.Roll().Key;
		key = LootScalingMath.AddBonusDrops(key, lootRollPlan.BonusDrops, UnityEngine.Random.value, lootRollPlan.Scaling.Scaling.MaxDrops);
		if (key <= 0)
		{
			return;
		}
		LootDrop[] array = lootRollPlan.LootAnchor?.Loot ?? Array.Empty<LootDrop>();
		float lootSteps = lootRollPlan.Scaling.LootSteps;
		bool flag = EpicLoot.IsLogEnabled(LogLevel.Info);
		if (flag)
		{
			EpicLoot.Log($"Available Loot ({array.Length}) for table: {lootTable.Object} for level {level} " + $"(effective {lootRollPlan.Scaling.EffectiveLevel:0.##}, {lootSteps:0.##} past level {lootRollPlan.LootAnchor?.Level})");
			LootDrop[] array2 = array;
			foreach (LootDrop obj in array2)
			{
				string arg = obj?.Item ?? "Invalid/Null";
				int num2 = obj?.Rarity?.Length ?? (-1);
				float num3 = LootScalingMath.ScaledWeight(obj, lootSteps);
				EpicLoot.Log($"Item: {arg} - Rarity Count: {num2} - Weight: {num3}");
			}
		}
		_weightedLootTable.Setup(array.Where(LootDenyList.RandomCandidate), (LootDrop x) => LootScalingMath.ScaledWeight(x, lootSteps));
		if (_weightedLootTable.TotalWeight <= 0f)
		{
			EpicLoot.Log($"Every loot entry of ({lootTable.Object}) weighs 0 at level {level}; nothing drops.");
			return;
		}
		List<LootDrop> list2 = _weightedLootTable.Roll(key);
		if (flag)
		{
			EpicLoot.Log($"Selected Drops: {lootTable.Object} for level {level}");
			using List<LootDrop>.Enumerator enumerator = list2.GetEnumerator();
			int num5;
			int num4;
			string arg2;
			LootDrop current;
			for (; enumerator.MoveNext(); num5 = num4, EpicLoot.Log($"Item: {arg2} - Rarity Count: {num5} - Weight: {current.Weight}"))
			{
				current = enumerator.Current;
				arg2 = ((!string.IsNullOrEmpty(current?.Item)) ? current.Item : "Invalid Item Name");
				if (current != null)
				{
					float[] rarity = current.Rarity;
					if (rarity != null)
					{
						_ = rarity.Length;
						if (true)
						{
							num4 = current.Rarity.Length;
							continue;
						}
					}
				}
				num4 = -1;
			}
		}
		bool cheatsActive = AnyItemSpawnCheatsActive();
		foreach (LootDrop item in list2)
		{
			if (item == null)
			{
				continue;
			}
			LootDrop lootDrop = ResolveLootDrop(item, luckFactor, consumeRarityItems: true, lootRollPlan.Scaling);
			if (!LootDenyList.RandomCandidate(lootDrop) || ValheimCommon.ContentRules.IsItemDisabled(lootDrop.Item)) continue;
			if (LootDenyList.IsDenied(lootDrop?.Item))
			{
				EpicLoot.Log("Skipping denied prop item " + lootDrop.Item + " for (" + objectName + ").");
				continue;
			}
			string arg3 = ((!string.IsNullOrEmpty(lootDrop?.Item)) ? lootDrop.Item : "Invalid Item Name");
			int num6;
			if (lootDrop != null)
			{
				float[] rarity2 = lootDrop.Rarity;
				if (rarity2 != null)
				{
					_ = rarity2.Length;
					if (true)
					{
						num6 = lootDrop.Rarity.Length;
						goto IL_0501;
					}
				}
			}
			num6 = -1;
			goto IL_0501;
			IL_0501:
			int num7 = num6;
			EpicLoot.Log($"Item: {arg3} - Rarity Count: {num7} - Weight: {lootDrop.Weight}");
			bool flag2 = lootDrop.Item != null && lootDrop.Item.EndsWith(Shards.ShardIndicator, StringComparison.Ordinal);
			bool keepAsIs = flag2 || IsKeptAsIsDrop(lootDrop);
			LootResultKind lootResultKind2 = ((lootResultKind == LootResultKind.None) ? LootResultKind.Items : GetOwnKind(lootDrop, flag2));
			LootDropType lootDropType = SelectDropType(lootDrop, keepAsIs, cheatsActive, lootResultKind2, lootResultKind);
			EpicLoot.Log($"Drop type for {lootDrop.Item}: {lootDropType}");
			if (lootDropType != LootDropType.None)
			{
				bool flag3 = false;
				switch (lootDropType)
				{
				case LootDropType.ShardStone:
					flag3 = TrySpawnBiomeShard(lootDrop, ref dropPoint, luckFactor, output);
					break;
				case LootDropType.Unidentified:
					flag3 = TrySpawnUnidentified(lootDrop, ref dropPoint, luckFactor, output);
					break;
				case LootDropType.Materials:
					flag3 = TrySpawnMaterials(lootDrop, dropPoint, luckFactor, output);
					break;
				}
				if (!flag3 && (lootResultKind & lootResultKind2) == 0)
				{
					SpawnNormalItem(lootDrop, objectName, dropPoint, luckFactor, output);
				}
			}
		}
	}

	private static LootDropType SelectDropType(LootDrop lootDrop, bool keepAsIs, bool cheatsActive, LootResultKind ownKind, LootResultKind blocked)
	{
		LootDropType lootDropType = (((blocked & ownKind) != 0) ? LootDropType.None : LootDropType.Item);
		if (cheatsActive)
		{
			return lootDropType;
		}
		List<KeyValuePair<LootDropType, float>> list = new List<KeyValuePair<LootDropType, float>>();
		if (lootDropType == LootDropType.Item)
		{
			AddDropTypeCandidate(list, LootDropType.Item, ELConfig.ItemDropRatio.Value);
		}
		if (!keepAsIs)
		{
			if ((blocked & LootResultKind.Shards) == 0)
			{
				AddDropTypeCandidate(list, LootDropType.ShardStone, ELConfig.ShardStoneDropRatio.Value);
			}
			if ((blocked & LootResultKind.Materials) == 0)
			{
				AddDropTypeCandidate(list, LootDropType.Materials, ELConfig.MaterialsDropRatio.Value);
			}
		}
		if ((blocked & LootResultKind.Unidentified) == 0 && IsAllowedUnidentifiedDrop(lootDrop))
		{
			AddDropTypeCandidate(list, LootDropType.Unidentified, ELConfig.ItemsUnidentifiedDropRatio.Value);
		}
		if (list.Count == 0)
		{
			return lootDropType;
		}
		_weightedDropTypeTable.Setup(list, (KeyValuePair<LootDropType, float> x) => x.Value);
		return _weightedDropTypeTable.Roll().Key;
	}

	private static void AddDropTypeCandidate(List<KeyValuePair<LootDropType, float>> candidates, LootDropType dropType, float weight)
	{
		if (weight > 0f)
		{
			candidates.Add(new KeyValuePair<LootDropType, float>(dropType, weight));
		}
	}

	private static bool IsKeptAsIsDrop(LootDrop lootDrop)
	{
		if (lootDrop.Item.IsNullOrWhiteSpace() || ObjectDB.instance == null)
		{
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(lootDrop.Item);
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (itemDrop != null)
		{
			if (!itemDrop.m_itemData.IsRunestone() && !itemDrop.m_itemData.IsMagicCraftingMaterial())
			{
				return itemDrop.m_itemData.IsShardSlotChisel();
			}
			return true;
		}
		return false;
	}

	private static LootResultKind GetOwnKind(LootDrop lootDrop, bool isShardDrop)
	{
		if (isShardDrop)
		{
			return LootResultKind.Shards;
		}
		if (lootDrop.Item.IsNullOrWhiteSpace() || ObjectDB.instance == null)
		{
			return LootResultKind.Items;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(lootDrop.Item);
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (!(itemDrop != null) || !itemDrop.m_itemData.IsMagicCraftingMaterial())
		{
			return LootResultKind.Items;
		}
		return LootResultKind.Materials;
	}

	private static bool IsAllowedUnidentifiedDrop(LootDrop lootDrop)
	{
		if (lootDrop.Item.IsNullOrWhiteSpace() || ObjectDB.instance == null)
		{
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(lootDrop.Item);
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (itemDrop != null)
		{
			return EpicLoot.IsAllowedMagicItemType(itemDrop.m_itemData);
		}
		return false;
	}

	private static bool TrySpawnBiomeShard(LootDrop lootDrop, ref Vector3 dropPoint, float luckFactor, LootOutput output)
	{
		ZoneSystem.instance.GetGroundData(ref dropPoint, out var _, out var biome, out var _, out var _);
		string text = "ShardStone_" + BiomeDataManager.GetName(biome);
		if (!ItemSets.ContainsKey(text))
		{
			EpicLoot.LogWarning($"No shard stone item set found for biome {biome} " + "(" + text + "), falling back to ShardStone_None.");
			text = "ShardStone_None";
		}
		if (!ItemSets.ContainsKey(text))
		{
			EpicLoot.LogWarning("Tried to spawn a shard stone but no item set named ShardStone_None exists! Dropping " + lootDrop.Item + " instead.");
			return false;
		}
		LootDrop lootDrop2 = ResolveLootDrop(new LootDrop
		{
			Item = text,
			Weight = 1f
		}, luckFactor);
		GameObject gameObject = null;
		if (lootDrop2 != null && !lootDrop2.Item.IsNullOrWhiteSpace())
		{
			gameObject = ObjectDB.instance.GetItemPrefab(lootDrop2.Item);
		}
		if (gameObject == null)
		{
			EpicLoot.LogWarning("Tried to spawn shard stone (" + (lootDrop2?.Item ?? text) + ") for biome " + $"{biome} but the item prefab was not found! Dropping {lootDrop.Item} instead.");
			return false;
		}
		EpicLoot.Log($"Adding {lootDrop2.Item} shard stone for biome {biome}");
		ItemDrop.ItemData itemData = output.Create(gameObject, dropPoint, out var itemDrop);
		if (itemData == null)
		{
			return false;
		}
		Shards.EnsureShardMetadata(itemData);
		if (itemDrop != null)
		{
			itemDrop.Save();
		}
		return true;
	}

	private static bool TrySpawnUnidentified(LootDrop lootDrop, ref Vector3 dropPoint, float luckFactor, LootOutput output)
	{
		ItemRarity itemRarity = RollItemRarity(lootDrop, luckFactor);
		GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(lootDrop.Item, out var value);
		List<Heightmap.Biome> list = new List<Heightmap.Biome>();
		if (value != null)
		{
			foreach (string requiredBoss in value.RequiredBosses)
			{
				Heightmap.Biome firstBiomeForBossKey = BiomeDataManager.GetFirstBiomeForBossKey(requiredBoss);
				if (firstBiomeForBossKey != Heightmap.Biome.None)
				{
					list.Add(firstBiomeForBossKey);
				}
			}
		}
		if (list.Count <= 0)
		{
			ZoneSystem.instance.GetGroundData(ref dropPoint, out var _, out var biome, out var _, out var _);
			list.Add(biome);
		}
		string name = BiomeDataManager.GetName(list.First());
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab($"{name}_{itemRarity}_Unidentified");
		if (itemPrefab == null)
		{
			EpicLoot.LogWarning($"Tried to spawn unidentified item for {name}_{itemRarity}_Unidentified " + "but prefab was not found! Dropping " + lootDrop.Item + " instead.");
			return false;
		}
		EpicLoot.Log($"Adding {itemRarity} unidentified item");
		ItemDrop.ItemData itemData = output.Create(itemPrefab, dropPoint, out var itemDrop);
		if (itemData == null)
		{
			return false;
		}
		itemData.SaveMagicItem(new MagicItem
		{
			Rarity = itemRarity,
			IsUnidentified = true
		});
		if (itemDrop != null)
		{
			itemDrop.Save();
		}
		return true;
	}

	private static bool TrySpawnMaterials(LootDrop lootDrop, Vector3 dropPoint, float luckFactor, LootOutput output)
	{
		GameObject gameObject = null;
		if (!lootDrop.Item.IsNullOrWhiteSpace())
		{
			gameObject = ObjectDB.instance.GetItemPrefab(lootDrop.Item);
		}
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return false;
		}
		ItemRarity rarity = RollItemRarity(lootDrop, luckFactor);
		ItemDrop.ItemData.ItemType itemType = itemDrop.m_itemData.m_shared.m_itemType;
		List<ItemAmountConfig> sacrificeProducts = EnchantCostsHelper.GetSacrificeProducts(isMagic: true, itemType, rarity);
		if (sacrificeProducts == null)
		{
			return false;
		}
		bool result = false;
		foreach (ItemAmountConfig item in sacrificeProducts)
		{
			GameObject gameObject2 = null;
			if (item != null && !item.Item.IsNullOrWhiteSpace())
			{
				gameObject2 = ObjectDB.instance.GetItemPrefab(item.Item);
			}
			if (gameObject2 == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = output.Create(gameObject2, dropPoint, out var _);
			if (itemData != null)
			{
				itemData.m_stack = item.Amount;
				if (itemData.IsMagicCraftingMaterial())
				{
					itemData.m_variant = EpicLoot.GetRarityIconIndex(rarity);
				}
				result = true;
			}
		}
		return result;
	}

	private static void SpawnNormalItem(LootDrop lootDrop, string objectName, Vector3 dropPoint, float luckFactor, LootOutput output)
	{
		string text = (CheatDisableGating ? GatedItemTypeHelper.GetGatedItemNameFromItemOrType(lootDrop.Item, GatedItemTypeMode.Unlimited) : GatedItemTypeHelper.GetGatedItemNameFromItemOrType(lootDrop.Item, EpicLoot.GetGatedItemTypeMode()));
		if (string.IsNullOrEmpty(text) || LootDenyList.ManualOnly(text) || ValheimCommon.ContentRules.IsItemDisabled(text)) return;
		GameObject gameObject = null;
		if (!text.IsNullOrWhiteSpace())
		{
			gameObject = ObjectDB.instance.GetItemPrefab(text);
		}
		if (gameObject == null)
		{
			EpicLoot.LogError("Tried to spawn loot (" + text + ") for (" + objectName + "), but the item prefab was not found!");
			return;
		}
		ItemDrop.ItemData itemData = output.Create(gameObject, dropPoint, out var itemDrop);
		if (itemData != null && EpicLoot.CanBeMagicItem(itemData) && !ArrayUtils.IsNullOrEmpty(lootDrop.Rarity))
		{
			MagicItem magicItem = RollMagicItem(lootDrop, itemData, luckFactor);
			if (CheatForceMagicEffect)
			{
				AddDebugMagicEffects(magicItem);
			}
			API.WithChangeReason("LootRoll", () =>
			{
				itemData.SaveMagicItem(magicItem);
			});
			if (itemDrop != null)
			{
				itemDrop.Save();
			}
			InitializeMagicItem(itemData);
			API.RaiseLootGenerated(itemData);
		}
	}

	public static GameObject SpawnLootForDrop(GameObject itemPrefab, Vector3 dropPoint, bool initializeObject)
	{
		Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
		bool forceDisableInit = ZNetView.m_forceDisableInit;
		try
		{
			ZNetView.m_forceDisableInit = !initializeObject;
			return UnityEngine.Object.Instantiate(itemPrefab, dropPoint, rotation);
		}
		finally
		{
			ZNetView.m_forceDisableInit = forceDisableInit;
		}
	}

	public static LootDrop ResolveLootDrop(LootDrop lootDrop, float luckFactor = 0f, bool consumeRarityItems = true)
	{
		return ResolveLootDrop(lootDrop, luckFactor, consumeRarityItems, null);
	}

	public static LootDrop ResolveLootDrop(LootDrop lootDrop, float luckFactor, bool consumeRarityItems, LootScalingContext scaling)
	{
		LootDrop lootDrop2 = new LootDrop
		{
			Item = lootDrop.Item,
			Rarity = ArrayUtils.Copy(lootDrop.Rarity),
			Weight = lootDrop.Weight,
			RarityItems = lootDrop.RarityItems
		};
		LootScalingContext lootScalingContext = scaling;
		if (lootScalingContext != null && !ArrayUtils.IsNullOrEmpty(lootDrop2.Rarity))
		{
			lootDrop2.Rarity = lootScalingContext.Promote(lootDrop2.Rarity);
		}
		bool flag = true;
		int num = 0;
		List<string> list = new List<string>();
		while (flag)
		{
			list.Add(lootDrop2.Item);
			if (++num > 32)
			{
				EpicLoot.LogError($"ResolveLootDrop exceeded {32} steps resolving " + "'" + lootDrop.Item + "' -- the loot config almost certainly has a cycle. Chain: " + string.Join(" -> ", list));
				break;
			}
			if (consumeRarityItems && ResolveRarityItem(lootDrop2, luckFactor))
			{
				continue;
			}
			LootDrop[] lootList;
			LootScalingContext referenceContext;
			if (ItemSets.TryGetValue(lootDrop2.Item, out var value))
			{
				if (value.Loot.Length == 0) return null;
				_weightedLootTable.Setup(value.Loot.Where(LootDenyList.RandomCandidate), (LootDrop x) => x.Weight);
				if (_weightedLootTable.TotalWeight <= 0f) return null;
				LootDrop lootDrop3 = _weightedLootTable.Roll();
				lootDrop2.Item = lootDrop3.Item;
				lootDrop2.Weight = lootDrop3.Weight;
				lootDrop2.RarityItems = lootDrop3.RarityItems;
				if (ArrayUtils.IsNullOrEmpty(lootDrop2.Rarity))
				{
					lootDrop2.Rarity = ArrayUtils.Copy(lootDrop3.Rarity);
					if (lootScalingContext != null)
					{
						lootDrop2.Rarity = lootScalingContext.Promote(lootDrop2.Rarity);
					}
				}
			}
			else if (TryResolveTableReference(lootDrop2.Item, lootScalingContext, out lootList, out referenceContext))
			{
				if (lootList.Length == 0)
				{
					EpicLoot.LogError("Tried to roll using loot table reference (" + lootDrop2.Item + ") but its loot list was empty!");
					break;
				}
				float referenceSteps = referenceContext.LootSteps;
				_weightedLootTable.Setup(lootList.Where(LootDenyList.RandomCandidate), (LootDrop x) => LootScalingMath.ScaledWeight(x, referenceSteps));
				if (_weightedLootTable.TotalWeight <= 0f)
				{
					return null;
				}
				LootDrop lootDrop4 = _weightedLootTable.Roll();
				lootDrop2.Item = lootDrop4.Item;
				lootDrop2.Weight = lootDrop4.Weight;
				lootDrop2.RarityItems = lootDrop4.RarityItems;
				if (ArrayUtils.IsNullOrEmpty(lootDrop2.Rarity))
				{
					lootDrop2.Rarity = referenceContext.Promote(ArrayUtils.Copy(lootDrop4.Rarity));
				}
				lootScalingContext = referenceContext;
			}
			else
			{
				flag = false;
			}
		}
		return LootDenyList.RandomCandidate(lootDrop2) ? lootDrop2 : null;
	}

	internal static bool TryResolveTableReference(string lootDropItem, LootScalingContext rolling, out LootDrop[] lootList, out LootScalingContext referenceContext)
	{
		lootList = null;
		referenceContext = null;
		string[] array = lootDropItem.Split(new char[1] { '.' });
		if (array.Length != 2)
		{
			return false;
		}
		string text = array[0];
		string text2 = array[1];
		float effectiveLevel;
		if (text2 == "*")
		{
			effectiveLevel = rolling?.EffectiveLevel ?? 1f;
		}
		else
		{
			if (!int.TryParse(text2, out var result))
			{
				EpicLoot.LogError("Tried to get a loot table reference from '" + lootDropItem + "' but could not parse the level value (" + text2 + ")!");
				return false;
			}
			effectiveLevel = LootScalingMath.EffectiveLevel(result, GlobalStarLootScaling);
		}
		if (!LootTables.TryGetValue(text, out var value))
		{
			return false;
		}
		LootTable lootTable = value.FirstOrDefault();
		if (lootTable == null)
		{
			EpicLoot.LogError("UNLIKELY: LootTables contains entry for " + text + " but no valid loot tables! Weird!");
			return false;
		}
		LootTableMigration.Normalize(lootTable);
		LootRollPlan lootRollPlan = PlanRollAt(lootTable, effectiveLevel, null, rolling?.RarityExtra ?? 0f);
		lootList = lootRollPlan.LootAnchor?.Loot ?? Array.Empty<LootDrop>();
		referenceContext = lootRollPlan.Scaling;
		return true;
	}

	internal static LootRollPlan PlanRoll(LootTable lootTable, int level, string objectName)
	{
		LootTable lootTable2 = GetCreatureOverride(objectName);
		if (lootTable2 == lootTable)
		{
			lootTable2 = null;
		}
		float multiplier = (lootTable2?.StarMultiplier ?? 1f) * (lootTable.StarMultiplier ?? 1f) * GlobalStarLootScaling;
		return PlanRollAt(lootTable, LootScalingMath.EffectiveLevel(level, multiplier), lootTable2, 0f);
	}

	internal static LootRollPlan PlanRollAt(LootTable lootTable, float effectiveLevel, LootTable own, float inheritedRarityExtra)
	{
		LootScaling lootScaling = (EliteRunestoneTables.IsEliteRunestoneTable(lootTable) ? null : own?.StarScaling);
		LootScalingMath.ScalingParams scaling = LootScalingMath.MergeScaling(lootScaling, lootTable.StarScaling, Config?.DefaultStarScaling ?? LootScalingMath.CodeDefaultStarScaling);
		LeveledLootDef leveledLootDef = LootScalingMath.FindAnchor(lootTable.LeveledLoot, effectiveLevel, (LeveledLootDef def) => !ArrayUtils.IsNullOrEmpty(def.Drops));
		LeveledLootDef leveledLootDef2 = LootScalingMath.FindAnchor(lootTable.LeveledLoot, effectiveLevel, (LeveledLootDef def) => !ArrayUtils.IsNullOrEmpty(def.Loot));
		float num = ((leveledLootDef == null) ? 0f : LootScalingMath.Steps(effectiveLevel, leveledLootDef.Level));
		float lootSteps = ((leveledLootDef2 == null) ? 0f : LootScalingMath.Steps(effectiveLevel, leveledLootDef2.Level));
		return new LootRollPlan
		{
			DropsAnchor = leveledLootDef,
			LootAnchor = leveledLootDef2,
			DropChanceAdd = scaling.DropChance * num,
			DropRate = (own?.Modifiers?.DropRate ?? 1f) * (lootTable.Modifiers?.DropRate ?? 1f),
			BonusDrops = (own?.Modifiers?.BonusDrops).GetValueOrDefault() + (lootTable.Modifiers?.BonusDrops).GetValueOrDefault() + scaling.BonusDrops * num,
			Scaling = new LootScalingContext
			{
				EffectiveLevel = effectiveLevel,
				LootSteps = lootSteps,
				RarityExtra = inheritedRarityExtra + (own?.Modifiers?.RarityShift).GetValueOrDefault() + (lootTable.Modifiers?.RarityShift).GetValueOrDefault(),
				Scaling = scaling
			}
		};
	}

	public static MagicItem RollMagicItem(LootDrop lootDrop, ItemDrop.ItemData baseItem, float luckFactor, float powerlevelMod = 1f)
	{
		return RollMagicItem(RollItemRarity(lootDrop, luckFactor), baseItem, luckFactor, powerlevelMod);
	}

	public static MagicItem RollMagicItem(ItemRarity rarity, ItemDrop.ItemData baseItem, float luckFactor, float powerlevelMod = 1f)
	{
		LegendaryInfo legendaryInfo = null;
		if (!string.IsNullOrEmpty(CheatForceUniqueID))
		{
			UniqueLegendaryHelper.TryGetLegendaryInfo(CheatForceUniqueID, out legendaryInfo);
		}
		if (float.IsNaN(powerlevelMod) || powerlevelMod <= 0f)
		{
			powerlevelMod = 1f;
		}
		if (legendaryInfo != null && CheatForceUniqueRarity.HasValue)
		{
			rarity = CheatForceUniqueRarity.Value;
		}
		MagicItem magicItem = new MagicItem
		{
			Rarity = rarity
		};
		magicItem.SocketCount = (GatedItemTypeHelper.IsSocketable(baseItem) ? ((CheatSocketCount >= 0) ? CheatSocketCount : RollSocketCountPerRarity(magicItem.Rarity)) : 0);
		int num = ((CheatEffectCount >= 1) ? CheatEffectCount : RollEffectCountPerRarity(magicItem.Rarity));
		LegendaryInfo legendaryInfo2 = legendaryInfo ?? RollUniqueInfo(rarity, baseItem, magicItem);
		if (legendaryInfo2 != null)
		{
			magicItem.SetID = UniqueLegendaryHelper.GetSetForLegendaryItem(legendaryInfo2);
			if (!UniqueLegendaryHelper.IsGenericLegendary(legendaryInfo2))
			{
				magicItem.LegendaryID = legendaryInfo2.ID;
				magicItem.DisplayName = legendaryInfo2.Name;
				int num2 = ((legendaryInfo2.GuaranteedEffectCountPerRarity != null && legendaryInfo2.GuaranteedEffectCountPerRarity.TryGetValue(rarity, out var value)) ? value : legendaryInfo2.GuaranteedEffectCount);
				if (num2 > 0)
				{
					num = num2;
				}
				foreach (GuaranteedMagicEffect guaranteedMagicEffect in legendaryInfo2.GuaranteedMagicEffects)
				{
					if (!MagicItemEffectDefinitions.TryGet(guaranteedMagicEffect.Type, out var effectDef))
					{
						EpicLoot.LogError("Could not find magic effect (Type=" + guaranteedMagicEffect.Type + ") while creating unique item (ID=" + legendaryInfo2.ID + ")");
					}
					else
					{
						MagicItemEffect item = RollEffect(effectDef, rarity, UniqueLegendaryHelper.ResolveValues(guaranteedMagicEffect, rarity), powerlevelMod);
						magicItem.Effects.Add(item);
						num--;
					}
				}
			}
		}
		for (int i = 0; i < num; i++)
		{
			List<MagicItemEffectDefinition> availableEffects = MagicItemEffectDefinitions.GetAvailableEffects(baseItem, magicItem);
			if (availableEffects.Count == 0)
			{
				EpicLoot.LogWarning("Tried to add more effects to magic item (" + baseItem.m_shared.m_name + ") but there were no more available effects. Current Effects: " + string.Join(", ", magicItem.Effects.Select((MagicItemEffect x) => x.EffectType.ToString())));
				break;
			}
			_weightedEffectTable.Setup(NarrowToCheatRarity(availableEffects, i), (MagicItemEffectDefinition x) => x.SelectionWeight);
			MagicItemEffect item2 = RollEffect(_weightedEffectTable.Roll(), magicItem.Rarity, null, powerlevelMod);
			magicItem.Effects.Add(item2);
		}
		if (string.IsNullOrEmpty(magicItem.DisplayName))
		{
			magicItem.DisplayName = MagicItemNames.GetNameForItem(baseItem, magicItem);
		}
		return magicItem;
	}

	private static LegendaryInfo RollUniqueInfo(ItemRarity rarity, ItemDrop.ItemData baseItem, MagicItem magicItem)
	{
		if (UniqueLegendaryHelper.AnySetEnabledAt(rarity))
		{
			float num = UnityEngine.Random.Range(0f, 1f);
			bool flag = num < ELConfig.SetItemDropChance.Value;
			EpicLoot.Log($"Rolling {rarity} unique: set={flag} ({num:#.##}/{ELConfig.SetItemDropChance.Value})");
			if (flag)
			{
				List<LegendaryInfo> availableSetPieces = UniqueLegendaryHelper.GetAvailableSetPieces(baseItem, magicItem, rarity);
				if (availableSetPieces.Count > 0)
				{
					EpicLoot.Log(string.Format("Available {0} set pieces: {1}", rarity, string.Join(", ", availableSetPieces.Select((LegendaryInfo x) => x.ID))));
					_weightedUniqueTable.Setup(availableSetPieces, (LegendaryInfo x) => x.SelectionWeight);
					return _weightedUniqueTable.Roll();
				}
				EpicLoot.Log($"No {rarity} set piece fits {baseItem.m_shared.m_name}; rolling a regular unique instead.");
			}
		}
		if (!UniqueLegendaryHelper.AnyUniqueEnabledAt(rarity))
		{
			return null;
		}
		float num2 = UnityEngine.Random.Range(0f, 1f);
		bool flag2 = num2 < ELConfig.UniqueItemDropChance.Value;
		EpicLoot.Log($"Rolling {rarity} unique: unique={flag2} ({num2:#.##}/{ELConfig.UniqueItemDropChance.Value})");
		if (!flag2)
		{
			return null;
		}
		List<LegendaryInfo> availableUniques = UniqueLegendaryHelper.GetAvailableUniques(baseItem, magicItem, rarity);
		EpicLoot.Log(string.Format("Available {0} uniques: {1}", rarity, string.Join(", ", availableUniques.Select((LegendaryInfo x) => x.ID))));
		if (availableUniques.Count == 0)
		{
			return null;
		}
		_weightedUniqueTable.Setup(availableUniques, (LegendaryInfo x) => x.SelectionWeight);
		return _weightedUniqueTable.Roll();
	}

	internal static void InitializeMagicItem(ItemDrop.ItemData baseItem)
	{
		if (baseItem.m_shared.m_useDurability)
		{
			baseItem.m_durability = UnityEngine.Random.Range(0.2f, 1f) * baseItem.GetMaxDurability();
		}
	}

	public static int RollEffectCountPerRarity(ItemRarity rarity)
	{
		List<KeyValuePair<int, float>> effectCountsPerRarity = GetEffectCountsPerRarity(rarity, useEnchantingUpgrades: true);
		if (effectCountsPerRarity.Count == 0)
		{
			return 0;
		}
		_weightedEffectCountTable.Setup(effectCountsPerRarity, (KeyValuePair<int, float> x) => x.Value);
		return _weightedEffectCountTable.Roll().Key;
	}

	public static int RollSocketCountPerRarity(ItemRarity rarity)
	{
		List<KeyValuePair<int, float>> socketCountsPerRarity = GetSocketCountsPerRarity(rarity);
		if (socketCountsPerRarity.Count == 0)
		{
			return 0;
		}
		_weightedSocketCountTable.Setup(socketCountsPerRarity, (KeyValuePair<int, float> x) => x.Value);
		return _weightedSocketCountTable.Roll().Key;
	}

	public static List<KeyValuePair<int, float>> GetSocketCountsPerRarity(ItemRarity rarity)
	{
		float[][] array = GetConfiguredSocketCounts(rarity);
		if (ArrayUtils.IsNullOrEmpty(array))
		{
			if (_warnedMissingSocketCounts.Add(rarity))
			{
				EpicLoot.LogWarning($"loottables.json has no SocketCounts entry for {rarity}, " + "using the built-in default distribution. Accept the config update prompt on startup, or add a \"SocketCounts\" block to loottables.json, to configure it.");
			}
			array = DefaultSocketCounts[rarity];
		}
		List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>();
		bool flag = false;
		float[][] array2 = array;
		foreach (float[] array3 in array2)
		{
			if (array3 == null || array3.Length < 2)
			{
				flag = true;
				continue;
			}
			int num = (int)array3[0];
			if (num < 0 || num > 6 || array3[1] < 0f)
			{
				flag = true;
			}
			else
			{
				list.Add(new KeyValuePair<int, float>(num, array3[1]));
			}
		}
		if (flag && _warnedInvalidSocketCounts.Add(rarity))
		{
			EpicLoot.LogWarning($"SocketCounts entries for {rarity} in loottables.json were ignored: " + $"each entry must be [count, weight] with a count between 0 and {6} " + "and a weight of 0 or more.");
		}
		return list;
	}

	public static int GetMaxSocketCountForRarity(ItemRarity rarity)
	{
		int num = 0;
		foreach (KeyValuePair<int, float> item in GetSocketCountsPerRarity(rarity))
		{
			if (item.Value > 0f && item.Key > num)
			{
				num = item.Key;
			}
		}
		return Mathf.Min(num, 6);
	}

	private static float[][] GetConfiguredSocketCounts(ItemRarity rarity)
	{
		SocketCountsConfig socketCountsConfig = Config?.SocketCounts;
		if (socketCountsConfig == null)
		{
			return null;
		}
		return rarity switch
		{
			ItemRarity.Magic => socketCountsConfig.Magic,
			ItemRarity.Rare => socketCountsConfig.Rare,
			ItemRarity.Epic => socketCountsConfig.Epic,
			ItemRarity.Legendary => socketCountsConfig.Legendary,
			ItemRarity.Mythic => socketCountsConfig.Mythic,
			ItemRarity.Ancient => socketCountsConfig.Ancient,
			_ => throw new ArgumentOutOfRangeException("rarity", rarity, null),
		};
	}

	private static float[][] GetConfiguredEffectCounts(ItemRarity rarity)
	{
		MagicEffectsCountConfig magicEffectsCountConfig = Config?.MagicEffectsCount;
		if (magicEffectsCountConfig == null)
		{
			return null;
		}
		return rarity switch
		{
			ItemRarity.Magic => magicEffectsCountConfig.Magic,
			ItemRarity.Rare => magicEffectsCountConfig.Rare,
			ItemRarity.Epic => magicEffectsCountConfig.Epic,
			ItemRarity.Legendary => magicEffectsCountConfig.Legendary,
			ItemRarity.Mythic => magicEffectsCountConfig.Mythic,
			ItemRarity.Ancient => magicEffectsCountConfig.Ancient,
			_ => throw new ArgumentOutOfRangeException("rarity", rarity, null),
		};
	}

	public static List<KeyValuePair<int, float>> GetEffectCountsPerRarity(ItemRarity rarity, bool useEnchantingUpgrades)
	{
		float[][] array = GetConfiguredEffectCounts(rarity);
		if (ArrayUtils.IsNullOrEmpty(array))
		{
			if (_warnedMissingEffectCounts.Add(rarity))
			{
				EpicLoot.LogWarning($"loottables.json has no MagicEffectsCount entry for {rarity}, " + "using the built-in default distribution. Accept the config update prompt on " + $"startup, or add a \"{rarity}\" row to the \"MagicEffectsCount\" block in " + "loottables.json, to configure it.");
			}
			array = DefaultMagicEffectsCount[rarity];
		}
		List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>();
		bool flag = false;
		float[][] array2 = array;
		foreach (float[] array3 in array2)
		{
			if (array3 == null || array3.Length < 2)
			{
				flag = true;
				continue;
			}
			int num = (int)array3[0];
			if (num < 0 || array3[1] < 0f)
			{
				flag = true;
			}
			else
			{
				list.Add(new KeyValuePair<int, float>(num, array3[1]));
			}
		}
		if (flag && _warnedInvalidEffectCounts.Add(rarity))
		{
			EpicLoot.LogWarning($"MagicEffectsCount entries for {rarity} in loottables.json were " + "ignored: each entry must be [count, weight] with a count of 0 or more and a weight of 0 or more.");
		}
		Tuple<float, float> tuple = ((useEnchantingUpgrades && (bool)EnchantingTableUI.instance && (bool)EnchantingTableUI.instance.SourceTable) ? EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Enchant) : new Tuple<float, float>(float.NaN, float.NaN));
		float num2 = (float.IsNaN(tuple.Item1) ? 0f : tuple.Item1);
		float num3 = (float.IsNaN(tuple.Item2) ? 0f : tuple.Item2);
		if (list.Count > 0)
		{
			KeyValuePair<int, float> keyValuePair = list[list.Count - 1];
			list[list.Count - 1] = new KeyValuePair<int, float>(keyValuePair.Key, keyValuePair.Value + num2);
		}
		if (list.Count > 1)
		{
			KeyValuePair<int, float> keyValuePair2 = list[list.Count - 2];
			list[list.Count - 2] = new KeyValuePair<int, float>(keyValuePair2.Key, keyValuePair2.Value + num3);
		}
		if (list.Count > 2)
		{
			KeyValuePair<int, float> keyValuePair3 = list[0];
			list[0] = new KeyValuePair<int, float>(keyValuePair3.Key, keyValuePair3.Value - num2 - num3);
		}
		return list;
	}

	public static MagicItemEffect RollEffect(MagicItemEffectDefinition effectDef, ItemRarity itemRarity, MagicItemEffectDefinition.ValueDef valuesOverride = null, float powerlevelMod = 1f)
	{
		float num = 1f;
		MagicItemEffectDefinition.ValueDef valueDef = valuesOverride ?? effectDef.GetValuesForRarity(itemRarity);
		if (valueDef != null)
		{
			num = valueDef.MinValue;
			if (valueDef.Increment != 0f)
			{
				EpicLoot.Log($"RollEffect: {effectDef.Type} {itemRarity} value={num} " + $"(min={valueDef.MinValue} max={valueDef.MaxValue})");
				num = valueDef.MinValue + (float)UnityEngine.Random.Range(0, valueDef.GetStepCount() + 1) * valueDef.Increment;
				num *= powerlevelMod;
			}
		}
		return new MagicItemEffect(effectDef.Type, num);
	}

	private static List<MagicItemEffectDefinition> NarrowToCheatRarity(List<MagicItemEffectDefinition> availableEffects, int effectIndex)
	{
		if (CheatEffectRarityTier <= 0 || (CheatEffectRarityFirstOnly && effectIndex > 0))
		{
			return availableEffects;
		}
		List<MagicItemEffectDefinition> list = availableEffects.Where((MagicItemEffectDefinition x) => MagicEffectRarity.GetTier(x) >= CheatEffectRarityTier).ToList();
		if (list.Count > 0)
		{
			return list;
		}
		EpicLoot.LogWarningForce($"[cheatrarity] no available effect reaches {CheatEffectRarityTier} " + $"star(s) for this item; rolling from the normal pool of {availableEffects.Count} instead");
		return availableEffects;
	}

	public static List<MagicItemEffect> RollEffects(List<MagicItemEffectDefinition> availableEffects, ItemRarity itemRarity, int count, bool removeOnSelect = true)
	{
		List<MagicItemEffect> list = new List<MagicItemEffect>();
		_weightedEffectTable.Setup(NarrowToCheatRarity(availableEffects, 0), (MagicItemEffectDefinition x) => x.SelectionWeight, removeOnSelect);
		foreach (MagicItemEffectDefinition item in _weightedEffectTable.Roll(count))
		{
			if (item == null)
			{
				EpicLoot.LogError($"EffectDef was null! RollEffects({itemRarity}, {count})");
			}
			else
			{
				list.Add(RollEffect(item, itemRarity));
			}
		}
		return list;
	}

	private static bool ResolveRarityItem(LootDrop lootDrop, float luckFactor)
	{
		if (lootDrop?.RarityItems == null || lootDrop.RarityItems.Count == 0)
		{
			return false;
		}
		ItemRarity rarity = RollItemRarity(lootDrop, luckFactor);
		string text = SelectRarityItem(lootDrop.RarityItems, rarity, out var usedRarity);
		lootDrop.RarityItems = null;
		lootDrop.Rarity = GetSingleRarityWeights(usedRarity);
		if (!text.IsNullOrWhiteSpace())
		{
			lootDrop.Item = text;
		}
		return true;
	}

	private static string SelectRarityItem(Dictionary<ItemRarity, string> rarityItems, ItemRarity rarity, out ItemRarity usedRarity)
	{
		usedRarity = rarity;
		if (rarityItems.TryGetValue(rarity, out var value))
		{
			return value;
		}
		int num = int.MaxValue;
		string text = null;
		foreach (KeyValuePair<ItemRarity, string> rarityItem in rarityItems)
		{
			int num2 = Math.Abs(rarityItem.Key - rarity);
			if (num2 < num || (num2 == num && rarityItem.Key < usedRarity))
			{
				num = num2;
				text = rarityItem.Value;
				usedRarity = rarityItem.Key;
			}
		}
		EpicLoot.Log($"Rarity {rarity} has no entry in a RarityItems map; using {usedRarity} ({text}).");
		return text;
	}

	internal static float[] GetSingleRarityWeights(ItemRarity rarity)
	{
		float[] array = new float[Rarities.Count];
		array[(int)rarity] = 1f;
		return array;
	}

	public static ItemRarity RollItemRarity(LootDrop lootDrop, float luckFactor)
	{
		if (lootDrop.Rarity == null || lootDrop.Rarity.Length == 0)
		{
			return ItemRarity.Magic;
		}
		Dictionary<ItemRarity, float> rarityWeights = GetRarityWeights(lootDrop.Rarity, luckFactor);
		_weightedRarityTable.Setup(rarityWeights, (KeyValuePair<ItemRarity, float> x) => x.Value);
		return _weightedRarityTable.Roll().Key;
	}

	public static Dictionary<ItemRarity, float> GetRarityWeights(float[] rarity, float luckFactor)
	{
		Dictionary<ItemRarity, float> dictionary = new Dictionary<ItemRarity, float>();
		ItemRarity[] all = Rarities.All;
		foreach (ItemRarity itemRarity in all)
		{
			int num = (int)itemRarity;
			dictionary[itemRarity] = ((rarity.Length > num) ? rarity[num] : 0f);
		}
		return ModifyRarityByLuck(dictionary, luckFactor);
	}

	public static List<LootTable> GetLootTable(string objectName)
	{
		List<LootTable> list = new List<LootTable>();
		if (LootTables.TryGetValue(objectName, out var value))
		{
			foreach (LootTable item in value)
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static List<LootTable> GetFullyResolvedLootTable(string name)
	{
		List<LootTable> list = new List<LootTable>();
		if (LootTables.TryGetValue(name, out var value))
		{
			foreach (LootTable item2 in value)
			{
				list.Add(item2);
			}
		}
		List<LootDrop> current_results = new List<LootDrop>();
		CheckForSet(name, current_results, out var results);
		LootTable item = LootTable.Simple(name, new float[1][] { new float[2] { 1f, 1f } }, results.ToArray());
		list.Add(item);
		EpicLoot.Log($"GetFullyResolvedLootTable({name}) found {list.Count} loot tables");
		return list;
	}

	private static bool CheckForSet(string lootdrop, List<LootDrop> current_results, out List<LootDrop> results)
	{
		return CheckForSet(lootdrop, current_results, out results, null);
	}

	private static bool CheckForSet(string lootdrop, List<LootDrop> current_results, out List<LootDrop> results, HashSet<string> visited)
	{
		results = current_results;
		if (!ItemSets.TryGetValue(lootdrop, out var value))
		{
			return false;
		}
		if (visited == null)
		{
			visited = new HashSet<string>();
		}
		if (!visited.Add(lootdrop))
		{
			EpicLoot.LogWarningForce("Item set '" + lootdrop + "' references itself (directly or via a cycle); skipping the repeated expansion.");
			return true;
		}
		LootDrop[] loot = value.Loot;
		foreach (LootDrop lootDrop in loot)
		{
			if (!CheckForSet(lootDrop.Item, current_results, out results, visited))
			{
				results.Add(lootDrop);
			}
		}
		return true;
	}

	public static bool LootSetContainsEntry(string lootdrop)
	{
		return ItemSets.ContainsKey(lootdrop);
	}

	public static KeyValuePair<string, List<LootTable>> GetLootTableOrDefault(string objectName)
	{
		KeyValuePair<string, List<LootTable>> result = LootTables.FirstOrDefault((KeyValuePair<string, List<LootTable>> x) => x.Key == objectName);
		if (result.Key != objectName)
		{
			if (result.Key == null)
			{
				result = LootTables.First();
			}
			EpicLoot.LogWarning("Requested Loot table (" + objectName + ") does not exist, defaulting to (" + result.Key + ")");
		}
		return result;
	}

	private static LeveledLootDef FindLevel(LootTable lootTable, int level, bool orBelow, Func<LeveledLootDef, bool> has)
	{
		LootTableMigration.Normalize(lootTable);
		if (orBelow)
		{
			return LootScalingMath.FindAnchor(lootTable.LeveledLoot, level, has);
		}
		return lootTable.LeveledLoot?.Find((LeveledLootDef def) => def != null && def.Level == level && has(def));
	}

	internal static LootDrop[] GetLevelOneLoot(LootTable lootTable)
	{
		return FindLevel(lootTable, 1, orBelow: true, (LeveledLootDef def) => !ArrayUtils.IsNullOrEmpty(def.Loot))?.Loot ?? Array.Empty<LootDrop>();
	}

	private static List<KeyValuePair<int, float>> ToDropList(float[][] drops)
	{
		return drops.Select((float[] x) => new KeyValuePair<int, float>((int)x[0], x[1])).ToList();
	}

	public static LootDrop[] GetLootForLevel([NotNull] LootTable lootTable, int level, bool useNextHighestIfNotPresent = true)
	{
		LeveledLootDef leveledLootDef = FindLevel(lootTable, level, useNextHighestIfNotPresent, (LeveledLootDef def) => !ArrayUtils.IsNullOrEmpty(def.Loot));
		if (leveledLootDef != null)
		{
			return leveledLootDef.Loot.ToArray();
		}
		if (useNextHighestIfNotPresent)
		{
			EpicLoot.LogError($"Could not find any leveled loot for ({lootTable.Object} lvl {level}), " + "but a loot table exists for this object!");
		}
		return null;
	}

	public static List<MagicItemEffect> RollAugmentEffects(ItemDrop.ItemData item, MagicItem magicItem, int effectIndex)
	{
		List<MagicItemEffect> list = new List<MagicItemEffect>();
		if (item == null || magicItem == null)
		{
			EpicLoot.LogError($"[RollAugmentEffects] Null inputs: item={item}, magicItem={magicItem}");
			return list;
		}
		if (effectIndex < 0 || effectIndex >= magicItem.Effects.Count)
		{
			EpicLoot.LogError($"[RollAugmentEffects] Bad effect index ({effectIndex}), " + $"effects count: {magicItem.Effects.Count}");
			return list;
		}
		ItemRarity rarity = magicItem.Rarity;
		MagicItemEffect item2 = magicItem.Effects[effectIndex];
		List<MagicItemEffectDefinition> availableEffects = MagicItemEffectDefinitions.GetAvailableEffects(item, magicItem, effectIndex);
		int num = 2;
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Augment);
		if (!float.IsNaN(featureCurrentValue.Item1))
		{
			num = (int)featureCurrentValue.Item1;
		}
		List<string> list2 = new List<string>();
		for (int i = 0; i < num && i < availableEffects.Count; i++)
		{
			int num2 = 0;
			MagicItemEffect newEffect = RollEffects(availableEffects, rarity, 1).FirstOrDefault();
			while (newEffect != null && list2.Contains(newEffect.EffectType) && num2 < 5)
			{
				EpicLoot.LogWarning("Rolled a duplicate effect: " + newEffect.EffectType + " for item: " + item.m_shared.m_name + ", retrying...");
				num2++;
				MagicItemEffect magicItemEffect = RollEffects(availableEffects, rarity, 1).FirstOrDefault();
				if (magicItemEffect != null)
				{
					newEffect = magicItemEffect;
				}
			}
			if (newEffect == null)
			{
				break;
			}
			list.Add(newEffect);
			list2.Add(newEffect.EffectType);
			if (MagicItemEffectDefinitions.IsValuelessEffect(newEffect.EffectType))
			{
				availableEffects.RemoveAll((MagicItemEffectDefinition x) => x.Type == newEffect.EffectType);
			}
		}
		list.Add(item2);
		list.Reverse();
		return list;
	}

	public static void AddDebugMagicEffects(MagicItem item)
	{
		if (string.IsNullOrEmpty(ForcedMagicEffect))
		{
			return;
		}
		string[] array = ForcedMagicEffect.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0 && !item.HasEffect(text) && MagicItemEffectDefinitions.TryGet(text, out var effectDef))
			{
				EpicLoot.Log("AddDebugMagicEffect " + text);
				item.Effects.Add(RollEffect(effectDef, item.Rarity));
			}
		}
	}

	public static float GetLuckFactor(Vector3 fromPoint)
	{
		float num = EpicLoot.GetWorldLuckFactor();
		List<Player> list = new List<Player>();
		Player.GetPlayersInRange(fromPoint, 100f, list);
		foreach (Player item in list)
		{
			ZDO zDO = ((Character)item)?.m_nview?.GetZDO();
			if (zDO != null)
			{
				num += zDO.GetFloat("el-luck") * 0.01f;
			}
		}
		return num;
	}

	public static Dictionary<ItemRarity, float> ModifyRarityByLuck(IReadOnlyDictionary<ItemRarity, float> rarityWeights, float luckFactor = 0f)
	{
		Dictionary<ItemRarity, float> dictionary = new Dictionary<ItemRarity, float>();
		for (ItemRarity itemRarity = ItemRarity.Magic; itemRarity <= Rarities.Highest; itemRarity++)
		{
			float skewFactor = GetSkewFactor(itemRarity);
			dictionary.Add(itemRarity, rarityWeights[itemRarity] * GetSkewedLuckFactor(luckFactor, skewFactor));
		}
		return dictionary;
	}

	public static float GetSkewFactor(ItemRarity rarity)
	{
		return rarity switch
		{
			ItemRarity.Magic => -0.2f,
			ItemRarity.Rare => 0f,
			ItemRarity.Epic => 0.2f,
			ItemRarity.Legendary => 1f,
			ItemRarity.Mythic => 1.1f,
			ItemRarity.Ancient => 1.2f,
			_ => throw new ArgumentOutOfRangeException("rarity", rarity, null),
		};
	}

	public static float GetSkewedLuckFactor(float luckFactor, float skewFactor)
	{
		return Mathf.Max(0f, 1f + luckFactor * skewFactor);
	}
}
