using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(Thunder), "DoFlash")]
internal static class SeaThunderFlash
{
	private static bool Prefix(Thunder __instance)
	{
		try
		{
			SeaEventClient instance = SeaEventClient.Instance;
			Player localPlayer = Player.m_localPlayer;
			if (instance == null || localPlayer == null || instance.Inside < 0 || !SeaEventClient.IsDischarge(instance.Inside))
			{
				return true;
			}
			Vector3 vector = (instance.LastDischarge.HasValue ? instance.LastDischarge.Value : localPlayer.transform.position);
			Traverse traverse = Traverse.Create(__instance);
			traverse.Field("m_flashPos").SetValue(vector + Vector3.up * __instance.m_flashAltitude);
			traverse.Field("m_thunderTimer").SetValue(UnityEngine.Random.Range(__instance.m_thunderDelayMin, __instance.m_thunderDelayMax));
			return false;
		}
		catch (Exception ex)
		{
			SeaLog.Limited("storm.flash", "the game's flash could not be moved to a discharge: " + ex.Message);
			return true;
		}
	}
}
