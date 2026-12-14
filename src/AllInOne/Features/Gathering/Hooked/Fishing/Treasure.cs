using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Hooked.Fishing;

public static class Treasure
{
	private readonly struct Entry(GameObject prefab, string name, int min, int max, float weight)
	{
		public readonly GameObject Prefab = prefab;

		public readonly string Name = name;

		public readonly int Min = min;

		public readonly int Max = max;

		public readonly float Weight = weight;
	}

	private static readonly List<Entry> Table = new List<Entry>();

	private static readonly Dictionary<Heightmap.Biome, List<Entry>> BiomeTables = new Dictionary<Heightmap.Biome, List<Entry>>();

	private static readonly List<Entry> Pool = new List<Entry>();

	private static bool parsed;

	public static void Invalidate()
	{
		parsed = false;
	}

	public static bool Roll(float skillFactor, float bonus)
	{
		if (HookedPlugin.treasureEnabled.Value == HookedPlugin.Toggle.Off)
		{
			return false;
		}
		return UnityEngine.Random.value < HookedPlugin.treasureChance.Value + skillFactor * HookedPlugin.treasureSkillBonus.Value + bonus;
	}

	public static string Award(Player player, Heightmap.Biome biome, int rollBonus)
	{
		if (!parsed)
		{
			ParseTables();
		}
		float weight = FillPool(player, biome);
		if (Pool.Count == 0)
		{
			return "";
		}
		List<string> list = new List<string>();
		int num = UnityEngine.Random.Range(HookedPlugin.treasureRollsMin.Value, HookedPlugin.treasureRollsMax.Value + 1) + rollBonus;
		for (int i = 0; i < num; i++)
		{
			Entry? entry = Pick(weight);
			if (entry.HasValue)
			{
				Entry valueOrDefault = entry.GetValueOrDefault();
				int num2 = UnityEngine.Random.Range(valueOrDefault.Min, valueOrDefault.Max + 1);
				if (num2 > 0)
				{
					list.Add($"{num2}x {valueOrDefault.Name}");
					Loot.Give(player, valueOrDefault.Prefab, num2);
				}
			}
		}
		return string.Join(" & ", list);
	}

	private static float FillPool(Player player, Heightmap.Biome biome)
	{
		Pool.Clear();
		bool knownOnly = HookedPlugin.treasureKnownOnly.Value == HookedPlugin.Toggle.On;
		List<Entry> value;
		List<Entry> list = ((HookedPlugin.treasureBiomeLoot.Value == HookedPlugin.Toggle.On && BiomeTables.TryGetValue(biome, out value)) ? value : null);
		bool num = list == null || HookedPlugin.treasureBiomeAddsToBase.Value == HookedPlugin.Toggle.On;
		float num2 = 0f;
		if (num)
		{
			num2 += Take(Table, player, knownOnly);
		}
		if (list != null)
		{
			num2 += Take(list, player, knownOnly);
		}
		if (Pool.Count > 0)
		{
			return num2;
		}
		return Take(Table, player, knownOnly: false);
	}

	private static float Take(List<Entry> source, Player player, bool knownOnly)
	{
		float num = 0f;
		foreach (Entry item in source)
		{
			if (!knownOnly || player.IsMaterialKnown(item.Name))
			{
				Pool.Add(item);
				num += item.Weight;
			}
		}
		return num;
	}

	private static Entry? Pick(float weight)
	{
		float num = UnityEngine.Random.Range(0f, weight);
		foreach (Entry item in Pool)
		{
			num -= item.Weight;
			if (num <= 0f)
			{
				return item;
			}
		}
		return null;
	}

	private static void ParseTables()
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		parsed = true;
		string[] blocklist = HookedPlugin.treasureBlocklist.Value.Split(new char[1] { ',' });
		Parse(HookedPlugin.treasureLoot.Value, blocklist, Table);
		BiomeTables.Clear();
		foreach (KeyValuePair<Heightmap.Biome, ConfigEntry<string>> treasureBiomeTable in HookedPlugin.treasureBiomeTables)
		{
			List<Entry> list = new List<Entry>();
			Parse(treasureBiomeTable.Value.Value, blocklist, list);
			if (list.Count > 0)
			{
				BiomeTables[treasureBiomeTable.Key] = list;
			}
		}
	}

	private static void Parse(string config, string[] blocklist, List<Entry> into)
	{
		into.Clear();
		string[] array = config.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length == 0)
			{
				continue;
			}
			string[] array2 = text.Split(new char[1] { ':' });
			if (array2.Length != 4)
			{
				HookedPlugin.HookedLogger.LogWarning("Ignoring treasure entry '" + text + "': expected 'Prefab:min:max:weight'.");
				continue;
			}
			string text2 = array2[0].Trim();
			GameObject prefab = ZNetScene.instance.GetPrefab(text2);
			if (!(prefab == null))
			{
				ItemDrop component = prefab.GetComponent<ItemDrop>();
				if ((object)component != null)
				{
					string text3 = Blocked(component, text2, blocklist);
					int value;
					int value2;
					float value3;
					if (text3 != null)
					{
						HookedPlugin.HookedLogger.LogWarning("Refusing treasure entry '" + text + "': " + text3 + ".");
					}
					else if (!Number(array2[1], out value) || !Number(array2[2], out value2) || !Weight(array2[3], out value3))
					{
						HookedPlugin.HookedLogger.LogWarning("Ignoring treasure entry '" + text + "': min, max and weight all have to be numbers.");
					}
					else
					{
						into.Add(new Entry(prefab, component.m_itemData.m_shared.m_name, value, Mathf.Max(value, value2), value3));
					}
					continue;
				}
			}
			HookedPlugin.HookedLogger.LogWarning("Ignoring treasure entry '" + text + "': no item prefab named '" + text2 + "'.");
		}
	}

	private static string? Blocked(ItemDrop drop, string prefabName, string[] blocklist)
	{
		for (int i = 0; i < blocklist.Length; i++)
		{
			if (string.Equals(blocklist[i].Trim(), prefabName, StringComparison.OrdinalIgnoreCase))
			{
				return "it is on the blocklist";
			}
		}
		if (HookedPlugin.treasureGuard.Value == HookedPlugin.Toggle.Off)
		{
			return null;
		}
		if (!drop.m_itemData.m_shared.m_teleportable)
		{
			return "it cannot go through a portal, which is how the game marks progression material";
		}
		if (drop.m_itemData.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Trophy)
		{
			return null;
		}
		return "trophies summon bosses";
	}

	private static bool Number(string text, out int value)
	{
		return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
	}

	private static bool Weight(string text, out float value)
	{
		return float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}
}
