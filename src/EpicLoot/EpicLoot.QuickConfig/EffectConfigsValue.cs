using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class EffectConfigsValue
{
	internal readonly List<string> Order = new List<string>();

	internal readonly Dictionary<string, EffectConfigSet> Effects = new Dictionary<string, EffectConfigSet>(StringComparer.Ordinal);

	internal EffectConfigSet Get(string type)
	{
		if (type == null || !Effects.TryGetValue(type, out var value))
		{
			return null;
		}
		return value;
	}

	internal EffectConfigsValue Clone()
	{
		EffectConfigsValue effectConfigsValue = new EffectConfigsValue();
		effectConfigsValue.Order.AddRange(Order);
		foreach (KeyValuePair<string, EffectConfigSet> effect in Effects)
		{
			effectConfigsValue.Effects[effect.Key] = effect.Value.Clone();
		}
		return effectConfigsValue;
	}

	internal List<EffectConfigSet> PickerOrder()
	{
		return Effects.Values.OrderBy((EffectConfigSet set) => (set.Source == EffectSource.ReadOnly) ? 1 : 0).ThenBy((EffectConfigSet set) => set.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
	}

	internal bool PartChanged(EffectConfigsValue before, EffectSource source)
	{
		foreach (EffectConfigSet value in Effects.Values)
		{
			if (value.Source == source && !EffectConfigSet.SameEntries(value, before?.Get(value.Type)))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool Same(EffectConfigsValue a, EffectConfigsValue b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Order.Count != b.Order.Count)
		{
			return false;
		}
		foreach (string item in a.Order)
		{
			if (!EffectConfigSet.SameEntries(a.Get(item), b.Get(item)))
			{
				return false;
			}
		}
		return true;
	}
}
