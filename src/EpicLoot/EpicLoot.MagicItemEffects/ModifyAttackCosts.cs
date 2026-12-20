using System;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.Transformation;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyAttackCosts
{
	[HarmonyPatch]
	private static class ModifyAttackCost_Patches
	{
		[HarmonyPostfix]
		[HarmonyPatch(typeof(Attack), "GetAttackHealth")]
		private static void GetAttackHealth_Postfix(Attack __instance, ref float __result)
		{
			DoPostfix(__instance.m_character, __instance.m_weapon, MagicEffectType.ModifyAttackHealthUse, KillsReduceNextBloodCost.GetNextCostShare(__instance.m_character), ref __result);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
		private static void GetAttackStamina_Postfix(Attack __instance, ref float __result)
		{
			DoPostfix(__instance.m_character, __instance.m_weapon, MagicEffectType.ModifyAttackStaminaUse, 1f, ref __result);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[]
		{
			typeof(Character),
			typeof(ItemDrop.ItemData)
		})]
		private static void GetAttackEitr_Postfix(Character character, ItemDrop.ItemData weapon, ref float __result)
		{
			DoPostfix(character, HexenForm.CostWeapon(character, weapon), MagicEffectType.ModifyAttackEitrUse, ReduceEitrCost.GetCostShare(character), ref __result);
		}
	}

	[HarmonyPatch]
	private static class MovementCostFloor_Patches
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyPatch(typeof(Player), "GetEquipmentDodgeStaminaModifier")]
		private static void GetEquipmentDodgeStaminaModifier_Postfix(Player __instance, ref float __result)
		{
			__result = Mathf.Max(__result, CostFloor - 1f + __instance.GetEquipmentMovementModifier());
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyPatch(typeof(Player), "GetEquipmentJumpStaminaModifier")]
		private static void GetEquipmentJumpStaminaModifier_Postfix(Player __instance, ref float __result)
		{
			__result = Mathf.Max(__result, CostFloor - 1f + __instance.GetEquipmentMovementModifier());
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyPatch(typeof(SEMan), "ModifyDodgeStaminaUsage")]
		private static void ModifyDodgeStaminaUsage_Postfix(SEMan __instance, ref float staminaUse, bool minZero)
		{
			if (minZero && __instance.m_character is Player player)
			{
				staminaUse = Mathf.Max(staminaUse, CostFloor * player.m_dodgeStaminaUsage);
			}
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyPatch(typeof(SEMan), "ModifyJumpStaminaUsage")]
		private static void ModifyJumpStaminaUsage_Postfix(SEMan __instance, ref float staminaUse, bool minZero)
		{
			if (minZero && __instance.m_character is Player player)
			{
				staminaUse = Mathf.Max(staminaUse, CostFloor * player.m_jumpStaminaUsage);
			}
		}
	}

	public const float DefaultCostFloorPercent = 10f;

	public static float CostFloor { get; private set; } = 0.099999994f;

	public static void RefreshGlobalConfig()
	{
		CostFloor = Mathf.Clamp01(EffectConfig.Global("CostFloorPercent", 10f) * 0.01f);
	}

	private static void DoPostfix(Character character, ItemDrop.ItemData weapon, string magicEffect, float laterShare, ref float __result)
	{
		if (__result != 0f && !(character != Player.m_localPlayer))
		{
			float modifyAttackValue = GetModifyAttackValue(Player.m_localPlayer, weapon, magicEffect);
			__result *= ((laterShare > 0f) ? Mathf.Max(modifyAttackValue, CostFloor / laterShare) : modifyAttackValue);
		}
	}

	public static float GetModifyAttackValue(Player player, ItemDrop.ItemData item, string magicEffect)
	{
		return GetEffectPercentage(MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, item, magicEffect, 0.01f));
	}

	public static float GetEffectPercentage(float effectValue)
	{
		return Mathf.Max(CostFloor, 1f - effectValue);
	}
}
