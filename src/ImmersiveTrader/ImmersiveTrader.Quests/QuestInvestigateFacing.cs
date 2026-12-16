using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "UpdateRotation")]
internal static class QuestInvestigateFacing
{
	private static bool Prefix(Character __instance, ref float __result)
	{
		if (!QuestInvestigate.Holds(__instance))
		{
			return true;
		}
		__result = 0f;
		return false;
	}
}
