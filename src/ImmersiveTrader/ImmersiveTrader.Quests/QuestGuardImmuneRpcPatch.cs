using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class QuestGuardImmuneRpcPatch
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
