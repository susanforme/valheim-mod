using System.Collections.Generic;
using System.Linq;
using EpicLoot_UnityLib;

namespace EpicLoot.QuickConfig;

internal sealed class UpgradeCostsValue
{
	internal readonly Dictionary<EnchantingFeature, List<List<CostEntry>>> Levels = new Dictionary<EnchantingFeature, List<List<CostEntry>>>();

	internal List<List<CostEntry>> Get(EnchantingFeature feature)
	{
		if (!Levels.TryGetValue(feature, out var value))
		{
			return null;
		}
		return value;
	}

	internal UpgradeCostsValue Clone()
	{
		UpgradeCostsValue upgradeCostsValue = new UpgradeCostsValue();
		foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level in Levels)
		{
			upgradeCostsValue.Levels[level.Key] = level.Value.Select((List<CostEntry> level) => level?.Select((CostEntry entry) => entry.Clone()).ToList()).ToList();
		}
		return upgradeCostsValue;
	}

	internal static bool SameLevel(List<CostEntry> a, List<CostEntry> b)
	{
		if (a == b)
		{
			return true;
		}
		if ((a == null || a.Count == 0) && (b == null || b.Count == 0))
		{
			return true;
		}
		if (a == null || b == null || a.Count != b.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Count; i++)
		{
			if (a[i].Item != b[i].Item || a[i].Amount != b[i].Amount)
			{
				return false;
			}
		}
		return true;
	}

	internal static bool Same(UpgradeCostsValue a, UpgradeCostsValue b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Levels.Count != b.Levels.Count)
		{
			return false;
		}
		foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level in a.Levels)
		{
			List<List<CostEntry>> list = b.Get(level.Key);
			if (list == null || list.Count != level.Value.Count)
			{
				return false;
			}
			for (int i = 0; i < level.Value.Count; i++)
			{
				if (!SameLevel(level.Value[i], list[i]))
				{
					return false;
				}
			}
		}
		return true;
	}
}
