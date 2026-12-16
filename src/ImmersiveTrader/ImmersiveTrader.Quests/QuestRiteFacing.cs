using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "UpdateRotation")]
internal static class QuestRiteFacing
{
	private static bool Prefix(Character __instance, ref float __result)
	{
		if (!QuestRite.Held(__instance))
		{
			return true;
		}
		__result = 0f;
		return false;
	}
}
