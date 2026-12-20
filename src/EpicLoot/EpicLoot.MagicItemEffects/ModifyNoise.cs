using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class ModifyNoise
{
	[HarmonyPatch(typeof(SEMan), "ModifyNoise")]
	public static class ModifyNoise_SEMan_ModifyNoise_Patch
	{
		public static void Postfix(SEMan __instance, float baseNoise, ref float noise)
		{
			if (__instance.m_character.IsPlayer())
			{
				float value = ModifyWithLowHealth.Sum(__instance.m_character as Player, MagicEffectType.ModifyNoise);
				noise -= baseNoise * Mathf.Clamp01(value);
			}
		}
	}
}
