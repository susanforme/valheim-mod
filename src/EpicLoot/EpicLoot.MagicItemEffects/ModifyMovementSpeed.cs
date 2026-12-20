using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyMovementSpeed
{
	[HarmonyPatch(typeof(Player), "GetEquipmentMovementModifier")]
	private static class ModifyMovementSpeed_Player_GetEquipmentMovementModifier_Patch
	{
		private static void Postfix(Player __instance, ref float __result)
		{
			float modifyMovementSpeedAmount = GetModifyMovementSpeedAmount(__instance);
			__result += modifyMovementSpeedAmount;
		}
	}

	private const string PenaltyRefundCacheKey = "~RemoveSpeedPenaltyRefund";

	private static float GetModifyMovementSpeedAmount(Player __instance)
	{
		if (!EquipmentEffectCache.TryGetValue(__instance, "~RemoveSpeedPenaltyRefund", out var value) || !value.HasValue)
		{
			float num = 0f;
			foreach (ItemDrop.ItemData item in __instance.GetMagicEquipment())
			{
				num -= GetSpeedPenaltyAmount(item);
			}
			value = num;
			EquipmentEffectCache.Store(__instance, "~RemoveSpeedPenaltyRefund", value);
		}
		return value.Value + ModifyWithLowHealth.Sum(__instance, MagicEffectType.ModifyMovementSpeed);
	}

	private static float GetSpeedPenaltyAmount(ItemDrop.ItemData item)
	{
		if (item != null && item.HasMagicEffect(MagicEffectType.RemoveSpeedPenalty))
		{
			return Mathf.Clamp(item.m_shared.m_movementModifier, float.MinValue, 0f);
		}
		return 0f;
	}

	public static float GetItemMovementModifier(ItemDrop.ItemData item)
	{
		if (item != null && item.HasMagicEffect(MagicEffectType.RemoveSpeedPenalty))
		{
			return Mathf.Max(0f, item.m_shared.m_movementModifier);
		}
		if (item.HasMagicEffect(MagicEffectType.ModifyMovementSpeed))
		{
			return item.m_shared.m_movementModifier + item.GetMagicItem().GetTotalEffectValue(MagicEffectType.ModifyMovementSpeed, 0.01f);
		}
		return item.m_shared.m_movementModifier;
	}
}
