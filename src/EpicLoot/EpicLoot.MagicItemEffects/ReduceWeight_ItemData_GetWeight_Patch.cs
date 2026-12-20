using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetWeight")]
public static class ReduceWeight_ItemData_GetWeight_Patch
{
	public static void Postfix(ItemDrop.ItemData __instance, ref float __result)
	{
		if (__instance.HasMagicEffect(MagicEffectType.Weightless))
		{
			__result = 0f;
		}
		else if (__instance.HasMagicEffect(MagicEffectType.ReduceWeight))
		{
			float totalEffectValue = __instance.GetMagicItem().GetTotalEffectValue(MagicEffectType.ReduceWeight, 0.01f);
			__result *= 1f - Mathf.Clamp01(totalEffectValue);
		}
	}
}
