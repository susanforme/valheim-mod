namespace EpicLoot.MagicItemEffects.Shards;

public static class NecroticFire
{
	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.NecroticFire, (float value) => new object[1] { value * 100f });
	}

	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		if (!ModifyDamage.RunGetDamagePatch(__instance))
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.NecroticFire);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			float num = __result.m_blunt + __result.m_slash + __result.m_pierce;
			if (!(num <= 0f))
			{
				DamageConversionHelper.RemovePhysicalShare(ref __result, 1f);
				__result.m_fire += num * totalActiveMagicEffectValue;
				__result.m_poison += num * totalActiveMagicEffectValue;
			}
		}
	}
}
