using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "Damage")]
internal static class QuestGuardImmunePatch
{
	private static bool Prefix(Character __instance, HitData hit)
	{
		try
		{
			if (hit != null && hit.GetAttacker() is Player && QuestGuards.IsGuard(__instance))
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		return true;
	}
}
