using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "Awake")]
internal static class QuestLootAwakePatch
{
	private static void Postfix(ItemDrop __instance)
	{
		string text = QuestLoot.TagOf(__instance.gameObject);
		if (text != null)
		{
			__instance.m_autoPickup = QuestLoot.Mine(text);
		}
	}
}
