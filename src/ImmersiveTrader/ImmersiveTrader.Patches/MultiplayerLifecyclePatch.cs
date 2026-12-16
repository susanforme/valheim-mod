using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "OnSpawned")]
internal static class MultiplayerLifecyclePatch
{
	[HarmonyPostfix]
	private static void Postfix(Player __instance)
	{
		if (!(__instance == null) && !(__instance != Player.m_localPlayer) && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			__instance.StartCoroutine(DelayedHandshake(__instance));
		}
	}

	private static IEnumerator DelayedHandshake(Player player)
	{
		yield return new WaitForSeconds(2f);
		if (!(player == null) && !(player != Player.m_localPlayer) && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			MultiplayerNetwork.SendHandshake();
		}
	}
}
