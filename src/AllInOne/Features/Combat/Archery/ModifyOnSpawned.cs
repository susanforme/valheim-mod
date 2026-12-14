using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Player), "OnSpawned")]
public static class ModifyOnSpawned
{
	private static void Prefix(Player __instance, bool spawnValkyrie)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		if (localPlayer != __instance || ArcheryModule.PlayerAudioSource != null) return;
		if (!ArcheryModule.BowZoomSFXEnabled.Value)
		{
			return;
		}
		try
		{
			ArcheryModule.PlayerAudioSource = localPlayer.transform.gameObject.AddComponent<AudioSource>();
			localPlayer.transform.gameObject.AddComponent<ZSFX>();
		}
		catch (Exception ex)
		{
			ArcheryModule.Log(ex.ToString(), 0);
		}
	}

}
