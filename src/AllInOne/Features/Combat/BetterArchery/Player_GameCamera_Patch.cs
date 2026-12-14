using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

[HarmonyPatch(typeof(GameCamera), "GetCameraPosition")]
public static class Player_GameCamera_Patch
{
	[HarmonyPriority(100)]
	private static void Postfix(GameCamera __instance, float dt, Vector3 pos, Quaternion rot)
	{
		if (!(__instance == null) && BetterArchery.ConfigBowZoomEnabled.Value && BetterArchery.__BaseFov == 0f)
		{
			BetterArchery.__BaseFov = __instance.m_fov;
		}
	}
}
