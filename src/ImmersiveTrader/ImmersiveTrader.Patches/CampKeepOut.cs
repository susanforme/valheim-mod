using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(WorldGenerator), "GetTerrainDelta")]
internal static class CampKeepOut
{
	private static void Postfix(Vector3 center, ref float delta)
	{
		ZoneSystem.ZoneLocation asking = CampGeneration.Asking;
		if (asking != null && !(asking.m_prefabName ?? string.Empty).StartsWith("ImmersiveTrader_", StringComparison.Ordinal) && TraderCampSpacingPatch.KeepsOut(center, asking))
		{
			delta = 999999f;
		}
	}
}
