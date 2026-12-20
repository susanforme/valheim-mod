using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ReduceStaggerTaken
{
	[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
	private static class Character_AddStaggerDamage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance, ref float damage)
		{
			if (!(__instance != Player.m_localPlayer) && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ReduceStaggerTaken, out var effectValue, 0.01f))
			{
				damage *= 1f - Mathf.Clamp(effectValue, 0f, 0.9f);
			}
		}
	}

	private const float MaxReduction = 0.9f;
}
