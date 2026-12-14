using System;
using Common;
using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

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
		if (localPlayer != __instance || BetterArchery.PlayerAudioSource != null) return;
		if (!BetterArchery.BowZoomSFXEnabled.Value)
		{
			return;
		}
		try
		{
			BetterArchery.PlayerAudioSource = localPlayer.transform.gameObject.AddComponent<AudioSource>();
			localPlayer.transform.gameObject.AddComponent<ZSFX>();
		}
		catch (Exception ex)
		{
			BetterArchery.Log(ex.ToString(), 0);
		}
	}

}
