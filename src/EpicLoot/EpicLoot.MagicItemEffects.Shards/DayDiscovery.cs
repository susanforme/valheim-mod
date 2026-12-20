using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DayDiscovery
{
	[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
	{
		typeof(Vector3),
		typeof(float)
	})]
	private static class Explore_Patch
	{
		[UsedImplicitly]
		private static void Prefix(ref float radius)
		{
			if (!(Player.m_localPlayer == null) && EnvMan.IsDay())
			{
				float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DayDiscovery, 0.01f);
				if (totalActiveMagicEffectValue != 0f)
				{
					radius *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}
}
