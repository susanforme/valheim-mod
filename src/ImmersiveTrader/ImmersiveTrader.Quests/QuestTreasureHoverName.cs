using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "GetHoverName")]
internal static class QuestTreasureHoverName
{
	private static void Postfix(ItemDrop __instance, ref string __result)
	{
		if ((bool)__instance && (bool)__instance.GetComponent<QuestTreasureSight>() && QuestTreasureSight.Others(__instance.gameObject))
		{
			__result = "";
		}
	}
}
