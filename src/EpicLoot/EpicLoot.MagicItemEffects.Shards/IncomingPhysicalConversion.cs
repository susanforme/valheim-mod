using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IncomingPhysicalConversion
{
	public static void ModifyIncoming(Character __instance, HitData hit, bool IsBlocked = false)
	{
		if (__instance != Player.m_localPlayer)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		float num = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToFire, 0.01f);
		float num2 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToFrost, 0.01f);
		float num3 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToPoison, 0.01f);
		float num4 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToLightning, 0.01f);
		if (IsBlocked)
		{
			float num5 = 1f - Mathf.Min(1f, num + num2 + num3 + num4);
			if (num5 <= 0f)
			{
				return;
			}
			num = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToFireOnBlock, 0.01f) / num5;
			num2 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToFrostOnBlock, 0.01f) / num5;
			num3 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToPoisonOnBlock, 0.01f) / num5;
			num4 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PhysToLightningOnBlock, 0.01f) / num5;
		}
		float num6 = num + num2 + num3 + num4;
		if (num6 <= 0f)
		{
			return;
		}
		float num7 = hit.m_damage.m_blunt + hit.m_damage.m_slash + hit.m_damage.m_pierce;
		if (!(num7 <= 0f))
		{
			if (num6 > 1f)
			{
				float num8 = 1f / num6;
				num *= num8;
				num2 *= num8;
				num3 *= num8;
				num4 *= num8;
				num6 = 1f;
			}
			hit.m_damage.m_fire += num7 * num;
			hit.m_damage.m_frost += num7 * num2;
			hit.m_damage.m_poison += num7 * num3;
			hit.m_damage.m_lightning += num7 * num4;
			DamageConversionHelper.RemovePhysicalShare(ref hit.m_damage, num6);
		}
	}
}
