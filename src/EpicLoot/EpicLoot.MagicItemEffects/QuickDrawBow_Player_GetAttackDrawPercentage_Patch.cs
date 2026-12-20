using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Humanoid), "GetAttackDrawPercentage")]
public class QuickDrawBow_Player_GetAttackDrawPercentage_Patch
{
	private static void Postfix(Humanoid __instance, ref float __result)
	{
		if (__instance is Player player && player.HasActiveMagicEffect(MagicEffectType.QuickDraw, out var effectValue, 0.01f))
		{
			float num = Math.Min(1f, __result *= 1f + effectValue);
			__result = num;
		}
	}
}
