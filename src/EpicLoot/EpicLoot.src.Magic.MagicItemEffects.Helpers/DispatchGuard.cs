using System;
using System.Collections.Generic;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

internal static class DispatchGuard
{
	private static readonly HashSet<string> Reported = new HashSet<string>();

	public static void Report(string stage, Exception e)
	{
		if (Reported.Count < 256 && Reported.Add(stage + "|" + e.GetType().Name + "|" + e.Message))
		{
			EpicLoot.LogErrorForce($"[{stage}] an Epic Loot effect handler failed and was skipped: {e}");
		}
	}
}
