using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IcyWeight
{
	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.IsItemEquiped(__instance))
		{
			return;
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.IcyWeight, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		float num = totalActiveMagicEffectValue * PenaltyScaling.MovementPenaltyFactor(localPlayer);
		if (!(num <= 0f))
		{
			float num2 = __result.EpicLootGetTotalDamage() * num;
			if (num2 > 0f)
			{
				__result.m_frost += num2;
			}
		}
	}
}
