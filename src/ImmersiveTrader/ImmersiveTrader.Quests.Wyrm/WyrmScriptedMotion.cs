using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader.Quests.Wyrm;

[HarmonyPatch(typeof(Character), "UpdateMotion")]
internal static class WyrmScriptedMotion
{
	internal static readonly HashSet<Character> Scripted = new HashSet<Character>();

	private static bool Prefix(Character __instance)
	{
		if (Scripted.Count != 0)
		{
			return !Scripted.Contains(__instance);
		}
		return true;
	}
}
