using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure.Feature;

[HarmonyPatch(typeof(Game), "SpawnPlayer")]
public static class Game_SpawnPlayer_Patch
{
	public static void Postfix()
	{
		if (ZRoutedRpc.instance != null && Player.m_localPlayer != null)
		{
			Player.m_localPlayer.StartCoroutine(WaitThenRequestKillLogs(Player.m_localPlayer));
		}
	}

	public static IEnumerator WaitThenRequestKillLogs(Player player)
	{
		yield return new WaitForSeconds(5f);
		long playerID = player.GetPlayerID();
		ZRoutedRpc.instance.InvokeRoutedRPC("RequestKillLogs", playerID);
	}
}
