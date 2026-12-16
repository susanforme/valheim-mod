using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "AutoStackItems")]
internal static class QuestLootStackPatch
{
	private static bool Prefix(ItemDrop __instance)
	{
		return QuestLoot.TagOf(__instance.gameObject) == null;
	}
}
