using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "GetHoverText")]
internal static class QuestTreasureHoverText
{
	private static void Postfix(ItemDrop __instance, ref string __result)
	{
		if ((bool)__instance && (bool)__instance.GetComponent<QuestTreasureSight>() && QuestTreasureSight.Others(__instance.gameObject))
		{
			__result = "";
		}
	}
}
