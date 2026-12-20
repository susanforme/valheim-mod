using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetWeaponLoadingTime")]
public class Quickdraw_Player_GetWeaponLoadingTime
{
	private static void Postfix(ItemDrop.ItemData __instance, ref float __result)
	{
		if (!(Player.m_localPlayer != null))
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.QuickDraw, 0.01f);
		if (totalActiveMagicEffectValue > 0f)
		{
			if (__instance.m_shared.m_attack.m_requiresReload)
			{
				__result *= 1f - totalActiveMagicEffectValue;
			}
			else if (__instance.m_shared.m_secondaryAttack.m_requiresReload)
			{
				__result = __instance.m_shared.m_secondaryAttack.m_reloadTime * (1f - totalActiveMagicEffectValue);
			}
		}
	}
}
