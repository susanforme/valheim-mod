using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetMaxDurability", new Type[] { typeof(int) })]
public static class ModifyDurability_ItemData_GetMaxDurability_Patch
{
	public static void Postfix(ItemDrop.ItemData __instance, ref float __result)
	{
		if (__instance.m_customData.Count != 0 && __instance.IsMagic(out var magicItem) && magicItem.HasEffect(MagicEffectType.ModifyDurability, checkHealthCritical: false, includeSocketed: true))
		{
			float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.ModifyDurability, 0.01f);
			__result *= 1f + totalEffectValue;
		}
	}
}
