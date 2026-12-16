using System;
using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class EnhancementStatusSession
{
	private static readonly Dictionary<string, float> Pending = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	internal static void Snapshot(Player player)
	{
		Pending.Clear();
		string[] ids = EnhancementStatusRegistry.Ids;
		foreach (string text in ids)
		{
			if (text == "rested")
			{
				if (EnhancementStatusRegistry.RestedGrantedByEnhancement)
				{
					StatusEffect statusEffect = EnhancementStatusRegistry.RestedTemplate();
					StatusEffect statusEffect2 = ((statusEffect == null) ? null : player.GetSEMan().GetStatusEffect(statusEffect));
					if (statusEffect2 != null)
					{
						Pending[text] = Math.Max(0.1f, EnhancementStatusTime.Remaining(statusEffect2));
					}
				}
			}
			else
			{
				StatusEffect statusEffect3 = EnhancementStatusRegistry.Template(text);
				StatusEffect statusEffect4 = ((statusEffect3 == null) ? null : player.GetSEMan().GetStatusEffect(statusEffect3));
				if (statusEffect4 != null)
				{
					Pending[text] = Math.Max(0.1f, EnhancementStatusTime.Remaining(statusEffect4));
				}
			}
		}
	}

	internal static void Restore(Player player)
	{
		if (Pending.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<string, float> item in Pending)
		{
			EnhancementStatusRegistry.Apply(player, item.Key, item.Value, out string _);
			EnhancementStatusRegistry.SetRemaining(player, item.Key, item.Value);
		}
		Pending.Clear();
	}

	internal static void Logout()
	{
		Pending.Clear();
		EnhancementStatusRegistry.MarkRestedEnhancement(value: false);
	}
}
