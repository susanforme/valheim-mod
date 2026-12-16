using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ItemDrop), "Interact")]
internal static class QuestItemAskedPatch
{
	private static void Prefix(ItemDrop __instance)
	{
		QuestItemTake questItemTake = (__instance ? __instance.GetComponent<QuestItemTake>() : null);
		if ((bool)questItemTake)
		{
			questItemTake.Asked = Time.time;
		}
	}
}
