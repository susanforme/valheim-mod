using System;
using System.Collections.Generic;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigDefaults
{
	internal static int Reset(StagedConfig staged, IEnumerable<string> keys)
	{
		ShippedDefaults shipped = new ShippedDefaults(staged.Get("BalanceConfigurationType", "balanced"));
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		int num = 0;
		foreach (string key in keys)
		{
			if (string.IsNullOrEmpty(key) || !hashSet.Add(key) || !staged.IsAvailable(key))
			{
				continue;
			}
			object raw = staged.GetRaw(key);
			foreach (ConfigSlot slot in QuickConfigBindings.Slots)
			{
				if (slot.Key != key)
				{
					continue;
				}
				object obj;
				try
				{
					obj = slot.DefaultFor(raw, shipped);
				}
				catch (Exception ex)
				{
					EpicLoot.LogWarning("Quick Configure could not find the default of " + key + ": " + ex.Message);
					obj = null;
				}
				if (obj != null)
				{
					if (!StagedConfig.ValuesEqual(obj, raw))
					{
						staged.Set(key, obj);
						num++;
					}
					break;
				}
			}
		}
		return num;
	}
}
