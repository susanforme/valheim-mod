using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class StagedConfig
{
	internal static readonly string[] JsonFileOrder = new string[6] { "loottables.json", "shardstones.json", "adventuredata.json", "iteminfo.json", "enchantingupgrades.json", "magiceffects.json" };

	private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);

	private readonly HashSet<string> available = new HashSet<string>(StringComparer.Ordinal);

	internal string PresetPressed;

	internal static StagedConfig Snapshot()
	{
		StagedConfig stagedConfig = new StagedConfig();
		stagedConfig.Reload(null);
		return stagedConfig;
	}

	internal void Reload(Func<ConfigSlot, bool> filter)
	{
		foreach (ConfigSlot slot in QuickConfigBindings.Slots)
		{
			if (filter == null || filter(slot))
			{
				object obj = null;
				try
				{
					obj = slot.ReadLive();
				}
				catch (Exception ex)
				{
					EpicLoot.LogWarning("Quick Configure could not read " + slot.Key + ": " + ex.Message);
				}
				if (obj == null)
				{
					available.Remove(slot.Key);
					values.Remove(slot.Key);
				}
				else
				{
					available.Add(slot.Key);
					values[slot.Key] = obj;
				}
			}
		}
	}

	internal void CopyFrom(StagedConfig other)
	{
		values.Clear();
		available.Clear();
		foreach (KeyValuePair<string, object> value in other.values)
		{
			values[value.Key] = CloneValue(value.Value);
		}
		foreach (string item in other.available)
		{
			available.Add(item);
		}
		PresetPressed = other.PresetPressed;
	}

	internal void TakeFrom(StagedConfig other, Func<ConfigSlot, bool> filter)
	{
		foreach (IGrouping<string, ConfigSlot> item in from slot in QuickConfigBindings.Slots
			group slot by slot.Key)
		{
			if (item.All(filter) && other.values.TryGetValue(item.Key, out var value))
			{
				values[item.Key] = CloneValue(value);
				available.Add(item.Key);
			}
		}
	}

	internal bool IsAvailable(string key)
	{
		return available.Contains(key);
	}

	internal object GetRaw(string key)
	{
		if (!values.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	internal T Get<T>(string key, T fallback = default(T))
	{
		if (values.TryGetValue(key, out var value) && value is T)
		{
			return (T)value;
		}
		return fallback;
	}

	internal void Set(string key, object value)
	{
		if (value != null)
		{
			values[key] = value;
			available.Add(key);
		}
	}

	internal bool Matches(StagedConfig other)
	{
		if (other == null)
		{
			return false;
		}
		if (PresetPressed != other.PresetPressed)
		{
			return false;
		}
		foreach (ConfigSlot slot in QuickConfigBindings.Slots)
		{
			if (!ValuesEqual(GetRaw(slot.Key), other.GetRaw(slot.Key)))
			{
				return false;
			}
		}
		return true;
	}

	internal string ValidationError()
	{
		bool flag = QuickConfigBindings.CanEditFiles();
		foreach (Binding item in QuickConfigBindings.All)
		{
			if (item.Validate != null && IsAvailable(item.Key) && (!item.EditsFiles || flag))
			{
				string text;
				try
				{
					text = item.Validate(this);
				}
				catch (Exception ex)
				{
					text = item.DisplayName + ": " + ex.Message;
				}
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
		}
		return null;
	}

	internal int ApplyTo(StagedConfig baseline)
	{
		int num = 0;
		foreach (ConfigSlot slot in QuickConfigBindings.Slots)
		{
			if (slot is CfgSlot { Write: not null } cfgSlot)
			{
				object raw = GetRaw(slot.Key);
				if (raw != null && !ValuesEqual(raw, baseline?.GetRaw(slot.Key)))
				{
					cfgSlot.Write(raw);
					num++;
				}
			}
		}
		return num;
	}

	internal List<string> DirtyJsonFiles(StagedConfig baseline)
	{
		List<string> list = new List<string>();
		string[] jsonFileOrder = JsonFileOrder;
		foreach (string text in jsonFileOrder)
		{
			if (DirtyJsonSlots(text, baseline).Count > 0)
			{
				list.Add(text);
			}
		}
		return list;
	}

	internal List<JsonSlot> DirtyJsonSlots(string file, StagedConfig baseline)
	{
		List<JsonSlot> list = new List<JsonSlot>();
		foreach (ConfigSlot slot in QuickConfigBindings.Slots)
		{
			if (slot is JsonSlot jsonSlot && !(jsonSlot.File != file) && jsonSlot.CanWrite)
			{
				object raw = GetRaw(slot.Key);
				if (raw != null && IsAvailable(slot.Key) && jsonSlot.IsDirty(raw, baseline?.GetRaw(slot.Key)))
				{
					list.Add(jsonSlot);
				}
			}
		}
		return list;
	}

	internal static bool ValuesEqual(object a, object b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null)
		{
			return false;
		}
		if (a is EffectConfigsValue a2 && b is EffectConfigsValue b2)
		{
			return EffectConfigsValue.Same(a2, b2);
		}
		if (a is BountiesValue a3 && b is BountiesValue b3)
		{
			return BountiesValue.Same(a3, b3);
		}
		if (a is List<BiomeCostEntry> list && b is List<BiomeCostEntry> list2)
		{
			if (list.Count != list2.Count)
			{
				return false;
			}
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].Biome != list2[i].Biome || list[i].Cost != list2[i].Cost || list[i].ForestTokens != list2[i].ForestTokens)
				{
					return false;
				}
			}
			return true;
		}
		if (a is ItemCategoriesValue a4 && b is ItemCategoriesValue b4)
		{
			return ItemCategoriesValue.Same(a4, b4);
		}
		if (a is List<BiomeDropRow> list3 && b is List<BiomeDropRow> list4)
		{
			if (list3.Count != list4.Count)
			{
				return false;
			}
			for (int j = 0; j < list3.Count; j++)
			{
				if (!BiomeDropRow.Same(list3[j], list4[j]))
				{
					return false;
				}
			}
			return true;
		}
		if (a is RarityCountsValue a5 && b is RarityCountsValue b5)
		{
			return RarityCountsValue.Same(a5, b5);
		}
		if (a is UpgradeCostsValue a6 && b is UpgradeCostsValue b6)
		{
			return UpgradeCostsValue.Same(a6, b6);
		}
		return a.Equals(b);
	}

	private static object CloneValue(object value)
	{
		if (!(value is EffectConfigsValue effectConfigsValue))
		{
			if (!(value is BountiesValue bountiesValue))
			{
				if (!(value is List<BiomeCostEntry> source))
				{
					if (!(value is ItemCategoriesValue itemCategoriesValue))
					{
						if (!(value is List<BiomeDropRow> source2))
						{
							if (!(value is RarityCountsValue rarityCountsValue))
							{
								if (value is UpgradeCostsValue upgradeCostsValue)
								{
									return upgradeCostsValue.Clone();
								}
								return value;
							}
							return rarityCountsValue.Clone();
						}
						return source2.Select((BiomeDropRow row) => row.Clone()).ToList();
					}
					return itemCategoriesValue.Clone();
				}
				return source.Select((BiomeCostEntry entry) => entry.Clone()).ToList();
			}
			return bountiesValue.Clone();
		}
		return effectConfigsValue.Clone();
	}
}
