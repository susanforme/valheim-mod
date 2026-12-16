using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "Awake")]
internal static class QuestItemMarkerPatch
{
	private static void Postfix(ItemDrop __instance)
	{
		try
		{
			QuestMarkers.ForItem(__instance);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest item marker: " + ex.Message);
		}
	}
}
