using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Humanoid), "Pickup", new Type[]
{
	typeof(GameObject),
	typeof(bool),
	typeof(bool)
})]
internal static class QuestLootPickupPatch
{
	private static bool Prefix(Humanoid __instance, GameObject go, ref bool __result, out int __state)
	{
		__state = 0;
		if (__instance != Player.m_localPlayer || !go)
		{
			return true;
		}
		string text = QuestLoot.TagOf(go);
		if (text == null)
		{
			return true;
		}
		if (!QuestLoot.Mine(text))
		{
			__instance.Message(MessageHud.MessageType.Center, Tr.T("This belongs to someone else's task."));
			__result = false;
			return false;
		}
		if (text == "midka_q5_ectoplasm" && Utils.GetPrefabName(go) == "Ectoplasm")
		{
			__state = QuestObjectives.ItemCount("Ectoplasm") + 1;
		}
		return true;
	}

	private static void Postfix(Humanoid __instance, int __state)
	{
		if (__state <= 0 || __instance != Player.m_localPlayer)
		{
			return;
		}
		try
		{
			QuestDungeon.EctoTaken(QuestObjectives.ItemCount("Ectoplasm") - (__state - 1));
		}
		catch (Exception)
		{
		}
	}
}
