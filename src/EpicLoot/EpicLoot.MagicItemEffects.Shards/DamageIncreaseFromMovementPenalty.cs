using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DamageIncreaseFromMovementPenalty
{
	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.IsItemEquiped(__instance))
		{
			return;
		}
		float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(localPlayer, __instance, MagicEffectType.DamageIncreaseFromMovementPenalty, 0.01f);
		if (totalActiveMagicEffectValueForWeapon != 0f)
		{
			float num = totalActiveMagicEffectValueForWeapon * PenaltyScaling.MovementPenaltyFactor(localPlayer);
			if (num != 0f)
			{
				__result.Modify(1f + num);
			}
		}
	}
}
