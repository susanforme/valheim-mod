using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IncreaseHarvestDamage
{
	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.IsItemEquiped(__instance))
		{
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(localPlayer, __instance, MagicEffectType.IncreaseHarvestDamage, 0.01f);
			if (totalActiveMagicEffectValueForWeapon != 0f)
			{
				__result.m_chop *= 1f + totalActiveMagicEffectValueForWeapon;
				__result.m_pickaxe *= 1f + totalActiveMagicEffectValueForWeapon;
			}
		}
	}
}
