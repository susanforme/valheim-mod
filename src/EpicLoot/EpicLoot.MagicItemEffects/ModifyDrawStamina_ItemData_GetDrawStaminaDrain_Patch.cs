using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetDrawStaminaDrain")]
public static class ModifyDrawStamina_ItemData_GetDrawStaminaDrain_Patch
{
	public static void Prefix(ItemDrop.ItemData __instance, ref float __state)
	{
		__state = __instance.m_shared.m_attack.m_drawStaminaDrain;
		float num = 0f;
		if (__instance.IsMagic(out var magicItem) && magicItem.HasEffect(MagicEffectType.ModifyDrawStaminaUse, checkHealthCritical: false, includeSocketed: true))
		{
			num = magicItem.GetTotalEffectValue(MagicEffectType.ModifyDrawStaminaUse, 0.01f);
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && localPlayer.IsItemEquiped(__instance))
		{
			num += MagicEffectsHelper.GetTotalActiveSetEffectValue(localPlayer, MagicEffectType.ModifyDrawStaminaUse, 0.01f);
		}
		if (num > 0f)
		{
			__instance.m_shared.m_attack.m_drawStaminaDrain *= ModifyAttackCosts.GetEffectPercentage(num);
		}
	}

	public static void Finalizer(ItemDrop.ItemData __instance, float __state)
	{
		__instance.m_shared.m_attack.m_drawStaminaDrain = __state;
	}
}
