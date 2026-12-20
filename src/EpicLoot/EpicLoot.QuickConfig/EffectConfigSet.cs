using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class EffectConfigSet
{
	internal string Type = "";

	internal string DisplayName = "";

	internal EffectSource Source;

	internal bool OpenKeys;

	internal List<EffectConfigEntry> Entries = new List<EffectConfigEntry>();

	internal string PickerName
	{
		get
		{
			if (Source != EffectSource.ReadOnly)
			{
				return DisplayName;
			}
			return DisplayName + " (read-only)";
		}
	}

	internal EffectConfigSet Clone()
	{
		return new EffectConfigSet
		{
			Type = Type,
			DisplayName = DisplayName,
			Source = Source,
			OpenKeys = OpenKeys,
			Entries = Entries.Select((EffectConfigEntry entry) => entry.Clone()).ToList()
		};
	}

	internal static bool SameEntries(EffectConfigSet a, EffectConfigSet b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Entries.Count != b.Entries.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Entries.Count; i++)
		{
			if (a.Entries[i].Key != b.Entries[i].Key || a.Entries[i].Value != b.Entries[i].Value)
			{
				return false;
			}
		}
		return true;
	}
}
