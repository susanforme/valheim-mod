using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class BountiesValue
{
	internal readonly List<string> FileBiomes = new List<string>();

	internal readonly List<string> BiomeOrder = new List<string>();

	internal readonly Dictionary<string, List<BountyEntry>> Entries = new Dictionary<string, List<BountyEntry>>(StringComparer.Ordinal);

	internal List<BountyEntry> Get(string biome)
	{
		if (biome == null || !Entries.TryGetValue(biome, out var value))
		{
			return null;
		}
		return value;
	}

	internal BountiesValue Clone()
	{
		BountiesValue bountiesValue = new BountiesValue();
		bountiesValue.FileBiomes.AddRange(FileBiomes);
		bountiesValue.BiomeOrder.AddRange(BiomeOrder);
		foreach (KeyValuePair<string, List<BountyEntry>> entry in Entries)
		{
			bountiesValue.Entries[entry.Key] = entry.Value.Select((BountyEntry entry) => entry.Clone()).ToList();
		}
		return bountiesValue;
	}

	internal static bool Same(BountiesValue a, BountiesValue b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.BiomeOrder.Count != b.BiomeOrder.Count)
		{
			return false;
		}
		for (int i = 0; i < a.BiomeOrder.Count; i++)
		{
			string text = a.BiomeOrder[i];
			if (text != b.BiomeOrder[i])
			{
				return false;
			}
			List<BountyEntry> list = a.Get(text) ?? new List<BountyEntry>();
			List<BountyEntry> list2 = b.Get(text) ?? new List<BountyEntry>();
			if (list.Count != list2.Count)
			{
				return false;
			}
			for (int j = 0; j < list.Count; j++)
			{
				if (!BountyEntry.Same(list[j], list2[j]))
				{
					return false;
				}
			}
		}
		return true;
	}
}
