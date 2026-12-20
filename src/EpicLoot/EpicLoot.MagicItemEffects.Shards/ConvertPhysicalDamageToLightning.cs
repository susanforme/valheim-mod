using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ConvertPhysicalDamageToLightning
{
	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		if (!ModifyDamage.RunGetDamagePatch(__instance))
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ConvertPhysicalDamageToLightning, 0.01f);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			totalActiveMagicEffectValue = Mathf.Clamp01(totalActiveMagicEffectValue);
			float num = __result.m_blunt + __result.m_slash + __result.m_pierce;
			if (!(num <= 0f))
			{
				__result.m_lightning += num * totalActiveMagicEffectValue;
				DamageConversionHelper.RemovePhysicalShare(ref __result, totalActiveMagicEffectValue);
			}
		}
	}
}
