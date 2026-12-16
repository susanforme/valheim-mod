using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class QuestRiteDrakeBarShown
{
	private static void Postfix(Character c, ref bool __result)
	{
		if (!__result && (bool)c && (bool)Player.m_localPlayer && (bool)c.GetComponent<QuestRiteDrake>() && Vector3.Distance(c.transform.position, Player.m_localPlayer.transform.position) < 30f)
		{
			__result = true;
		}
	}
}
