using System;
using System.Collections.Generic;
using EpicLoot;
using EpicLoot.Biomes;
using EpicLoot.Crafting;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot_UnityLib;

public static class StashCatalog
{
	public static readonly string[] MaterialFamilies = new string[5] { "Dust", "Essence", "Reagent", "Shard", "Runestone" };

	private const string OtherFamily = "Other";

	private static readonly Dictionary<string, StashItemKind> ByPrefab = new Dictionary<string, StashItemKind>();

	private static readonly Dictionary<string, StashItemKind> ByShared = new Dictionary<string, StashItemKind>();

	private static readonly List<StashItemKind> MaterialGridKinds = new List<StashItemKind>();

	private static readonly List<StashItemKind> ShardstoneGridKinds = new List<StashItemKind>();

	private static ObjectDB _builtFor;

	private static int _builtItemCount;

	public static IReadOnlyList<StashItemKind> MaterialGrid
	{
		get
		{
			Ensure();
			return MaterialGridKinds;
		}
	}

	public static IReadOnlyList<StashItemKind> ShardstoneGrid
	{
		get
		{
			Ensure();
			return ShardstoneGridKinds;
		}
	}

	public static bool TryGetByPrefab(string prefabName, out StashItemKind kind)
	{
		Ensure();
		kind = null;
		if (prefabName != null)
		{
			return ByPrefab.TryGetValue(prefabName, out kind);
		}
		return false;
	}

	public static bool TryGetBySharedName(string sharedName, out StashItemKind kind)
	{
		Ensure();
		kind = null;
		if (sharedName != null)
		{
			return ByShared.TryGetValue(sharedName, out kind);
		}
		return false;
	}

	public static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null)
		{
			return null;
		}
		if (item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name;
		}
		if (!TryGetBySharedName(item.m_shared.m_name, out var kind))
		{
			return null;
		}
		return kind.PrefabName;
	}

	public static bool IsStashable(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null || item.m_quality > 1 || !TryGetByPrefab(GetPrefabName(item), out var kind))
		{
			return false;
		}
		switch (kind.Kind)
		{
		case StashKind.Runestone:
		{
			if (item.IsMagic(out var magicItem2))
			{
				if (magicItem2.Effects == null || magicItem2.Effects.Count == 0)
				{
					return string.IsNullOrEmpty(magicItem2.SetID);
				}
				return false;
			}
			return true;
		}
		case StashKind.Unidentified:
		{
			if (item.IsMagic(out var magicItem) && magicItem.IsUnidentified)
			{
				return magicItem.Rarity == kind.Rarity;
			}
			return false;
		}
		default:
			return true;
		}
	}

	private static void Ensure()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || (_builtFor == instance && _builtItemCount == instance.m_items.Count))
		{
			return;
		}
		_builtFor = instance;
		_builtItemCount = instance.m_items.Count;
		ByPrefab.Clear();
		ByShared.Clear();
		MaterialGridKinds.Clear();
		ShardstoneGridKinds.Clear();
		List<StashItemKind> list = new List<StashItemKind>();
		foreach (GameObject item in instance.m_items)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			if (component == null || component.m_itemData?.m_shared == null)
			{
				continue;
			}
			StashItemKind stashItemKind = Classify(item, component.m_itemData);
			if (stashItemKind != null && !ByPrefab.ContainsKey(stashItemKind.PrefabName))
			{
				ByPrefab[stashItemKind.PrefabName] = stashItemKind;
				if (!ByShared.ContainsKey(stashItemKind.SharedName))
				{
					ByShared[stashItemKind.SharedName] = stashItemKind;
				}
				list.Add(stashItemKind);
			}
		}
		BuildMaterialGrid(list);
		BuildShardstoneGrid(list);
	}

	private static StashItemKind Classify(GameObject prefab, ItemDrop.ItemData data)
	{
		string name = prefab.name;
		StashItemKind stashItemKind = new StashItemKind
		{
			PrefabName = name,
			SharedName = data.m_shared.m_name,
			Prefab = prefab
		};
		if (Shards.IsShard(data))
		{
			ShardType shardColor = Shards.GetShardColor(data);
			if (shardColor == ShardType.None)
			{
				return null;
			}
			stashItemKind.Kind = StashKind.Shardstone;
			stashItemKind.Color = shardColor;
			stashItemKind.Rarity = Shards.GetShardRarity(data);
			stashItemKind.Family = "Shardstone";
			return stashItemKind;
		}
		if (data.IsShardSlotChisel())
		{
			stashItemKind.Kind = StashKind.Chisel;
			stashItemKind.Rarity = (data.IsMagic(out var magicItem) ? magicItem.Rarity : ItemRarity.Magic);
			stashItemKind.Family = "Chisel";
			return stashItemKind;
		}
		if (data.IsUnidentified())
		{
			string[] array = name.Split(new char[1] { '_' });
			if (array.Length != 3 || array[0].Length == 0 || array[2] != "Unidentified" || !Enum.TryParse<ItemRarity>(array[1], out var result))
			{
				return null;
			}
			stashItemKind.Kind = StashKind.Unidentified;
			stashItemKind.Rarity = result;
			stashItemKind.Family = array[0];
			return stashItemKind;
		}
		if (data.IsRunestone())
		{
			if (name.StartsWith("Etched"))
			{
				return null;
			}
			stashItemKind.Kind = StashKind.Runestone;
			stashItemKind.Rarity = data.GetRunestoneRarity();
			stashItemKind.Family = "Runestone";
			return stashItemKind;
		}
		if (data.IsMagicCraftingMaterial())
		{
			stashItemKind.Kind = StashKind.Material;
			stashItemKind.Rarity = data.GetCraftingMaterialRarity();
			stashItemKind.Family = "Other";
			string[] materialFamilies = MaterialFamilies;
			foreach (string text in materialFamilies)
			{
				if (name.StartsWith(text))
				{
					stashItemKind.Family = text;
					break;
				}
			}
			return stashItemKind;
		}
		if (Array.IndexOf(global::EpicLoot.EpicLoot.ItemNames, name) >= 0)
		{
			stashItemKind.Kind = StashKind.Token;
			stashItemKind.Family = "Token";
			return stashItemKind;
		}
		return null;
	}

	private static void BuildMaterialGrid(List<StashItemKind> kinds)
	{
		string[] materialFamilies = MaterialFamilies;
		foreach (string family in materialFamilies)
		{
			ItemRarity[] all = Rarities.All;
			foreach (ItemRarity rarity in all)
			{
				StashItemKind stashItemKind = kinds.Find((StashItemKind x) => (x.Kind == StashKind.Material || x.Kind == StashKind.Runestone) && x.Family == family && x.Rarity == rarity);
				if (stashItemKind != null)
				{
					MaterialGridKinds.Add(stashItemKind);
				}
			}
		}
		foreach (string biome in GetUnidentifiedBiomesInOrder(kinds))
		{
			ItemRarity[] all = Rarities.All;
			foreach (ItemRarity rarity2 in all)
			{
				StashItemKind stashItemKind2 = kinds.Find((StashItemKind x) => x.Kind == StashKind.Unidentified && x.Family == biome && x.Rarity == rarity2);
				if (stashItemKind2 != null)
				{
					MaterialGridKinds.Add(stashItemKind2);
				}
			}
		}
		List<StashItemKind> list = kinds.FindAll((StashItemKind x) => x.Kind == StashKind.Chisel);
		list.Sort((StashItemKind a, StashItemKind b) => a.Rarity.CompareTo(b.Rarity));
		materialFamilies = global::EpicLoot.EpicLoot.ItemNames;
		foreach (string token in materialFamilies)
		{
			StashItemKind stashItemKind3 = kinds.Find((StashItemKind x) => x.Kind == StashKind.Token && x.PrefabName == token);
			if (stashItemKind3 != null)
			{
				list.Add(stashItemKind3);
			}
		}
		list.AddRange(kinds.FindAll((StashItemKind x) => x.Kind == StashKind.Material && x.Family == "Other"));
		MaterialGridKinds.AddRange(list);
	}

	private static List<string> GetUnidentifiedBiomesInOrder(List<StashItemKind> kinds)
	{
		List<string> list = new List<string>();
		foreach (StashItemKind kind in kinds)
		{
			if (kind.Kind == StashKind.Unidentified && !list.Contains(kind.Family))
			{
				list.Add(kind.Family);
			}
		}
		Dictionary<string, int> order = new Dictionary<string, int>();
		foreach (string item in list)
		{
			order[item] = int.MaxValue;
			if (!BiomeDataManager.TryResolve(item, out var biome))
			{
				continue;
			}
			foreach (BiomeDefinition item2 in BiomeDataManager.BiomesInOrder)
			{
				if (item2.Biome == biome)
				{
					order[item] = item2.Index;
					break;
				}
			}
		}
		list.Sort((string a, string b) =>
		{
			int num = order[a].CompareTo(order[b]);
			return (num == 0) ? string.CompareOrdinal(a, b) : num;
		});
		return list;
	}

	private static void BuildShardstoneGrid(List<StashItemKind> kinds)
	{
		List<ShardType> list = new List<ShardType>(Shards.ShardDefinitions.ShardEffects.Keys);
		foreach (StashItemKind kind in kinds)
		{
			if (kind.Kind == StashKind.Shardstone && !list.Contains(kind.Color))
			{
				list.Add(kind.Color);
			}
		}
		foreach (ShardType color in list)
		{
			List<StashItemKind> list2 = kinds.FindAll((StashItemKind x) => x.Kind == StashKind.Shardstone && x.Color == color);
			list2.Sort((StashItemKind a, StashItemKind b) => a.Rarity.CompareTo(b.Rarity));
			ShardstoneGridKinds.AddRange(list2);
		}
	}
}
