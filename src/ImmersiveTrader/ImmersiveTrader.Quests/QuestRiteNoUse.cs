using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "Interact")]
internal static class QuestRiteNoUse
{
	private static bool Prefix(Player __instance)
	{
		return !QuestRite.Held(__instance);
	}
}
