using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(GameCamera), "GetCameraPosition")]
public static class Player_GameCamera_Patch
{
	[HarmonyPriority(100)]
	private static void Postfix(GameCamera __instance, float dt, Vector3 pos, Quaternion rot)
	{
		if (!(__instance == null) && ArcheryModule.ConfigBowZoomEnabled.Value && ArcheryModule.__BaseFov == 0f)
		{
			ArcheryModule.__BaseFov = __instance.m_fov;
		}
	}
}
