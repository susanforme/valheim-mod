using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "Interact")]
internal static class QuestTreasureUse
{
	private static bool Prefix(ItemDrop __instance, ref bool __result)
	{
		if (!__instance || !__instance.GetComponent<QuestTreasureSight>() || !QuestTreasureSight.Others(__instance.gameObject))
		{
			return true;
		}
		__result = false;
		return false;
	}
}
