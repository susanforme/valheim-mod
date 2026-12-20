using System;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetArmor", new Type[]
{
	typeof(int),
	typeof(float)
})]
public static class ModifyArmor_ItemData_GetArmor_Patch
{
	public static void Postfix(ItemDrop.ItemData __instance, ref float __result)
	{
		Player playerWithEquippedItem = PlayerExtensions.GetPlayerWithEquippedItem(__instance);
		float num = __instance.GetMagicItem()?.GetTotalEffectValue(MagicEffectType.ModifyArmor, 0.01f) ?? 0f;
		if (playerWithEquippedItem != null)
		{
			num += MagicEffectsHelper.GetTotalActiveSetEffectValue(playerWithEquippedItem, MagicEffectType.ModifyArmor, 0.01f);
			if (ModifyWithLowHealth.PlayerHasLowHealth(playerWithEquippedItem))
			{
				num += MagicEffectsHelper.GetTotalActiveMagicEffectValue(playerWithEquippedItem, __instance, ModifyWithLowHealth.EffectNameWithLowHealth(MagicEffectType.ModifyArmor), 0.01f);
			}
		}
		__result *= 1f + num;
		if (playerWithEquippedItem != null)
		{
			DayArmor.ModifyArmor(playerWithEquippedItem, ref __result);
			ArmorFromMovementPenalty.ModifyArmor(playerWithEquippedItem, ref __result);
			ReduceArmorIncreaseDamage.ModifyArmor(playerWithEquippedItem, ref __result);
		}
	}
}
