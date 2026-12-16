using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "UseHotbarItem")]
internal static class QuestRiteNoHotbar
{
	private static bool Prefix(Player __instance)
	{
		return !QuestRite.Held(__instance);
	}
}
