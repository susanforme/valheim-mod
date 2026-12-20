using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IncreaseDamageDuringNighttime
{
	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && EnvMan.IsNight() && localPlayer.IsItemEquiped(__instance))
		{
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(localPlayer, __instance, MagicEffectType.IncreaseDamageDuringNighttime, 0.01f);
			if (totalActiveMagicEffectValueForWeapon != 0f)
			{
				__result.Modify(1f + totalActiveMagicEffectValueForWeapon);
			}
		}
	}
}
