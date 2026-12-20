using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
{
	typeof(Vector3),
	typeof(float)
})]
public class DiscoveryRadiusIncrease_Minimap_Explore_Patch
{
	[UsedImplicitly]
	private static void Prefix(Minimap __instance, ref float radius)
	{
		if (Player.m_localPlayer != null)
		{
			float num = 1f + Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyDiscoveryRadius, 0.01f);
			radius *= num;
		}
	}
}
