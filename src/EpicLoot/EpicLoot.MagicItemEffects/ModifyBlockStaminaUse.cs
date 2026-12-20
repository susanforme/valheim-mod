using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class ModifyBlockStaminaUse
{
	[HarmonyPatch(typeof(Player), "GetEquipmentBlockStaminaModifier")]
	private static class ModifyBlockStaminaUse_Player_GetEquipmentBlockStaminaModifier_Patch
	{
		private static void Postfix(Player __instance, ref float __result)
		{
			__result -= __instance.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyBlockStaminaUse, 0.01f);
		}
	}

	public static float GetModifyBlockStaminaValue(ItemDrop.ItemData item)
	{
		if (item.HasMagicEffect(MagicEffectType.ModifyBlockStaminaUse))
		{
			return item.m_shared.m_blockStaminaModifier - item.GetMagicItem().GetTotalEffectValue(MagicEffectType.ModifyBlockStaminaUse, 0.01f);
		}
		return item.m_shared.m_blockStaminaModifier;
	}
}
