using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ReduceArmorIncreaseDamage
{
	public static void ModifyArmor(Player player, ref float armor)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ReduceArmorIncreaseDamage, 0.01f);
		if (totalActiveMagicEffectValue > 0f)
		{
			armor *= Mathf.Max(0f, 1f - totalActiveMagicEffectValue);
		}
	}

	public static void ModifyWeaponDamage(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.IsItemEquiped(__instance))
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ReduceArmorIncreaseDamage, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				__result.Modify(1f + totalActiveMagicEffectValue);
			}
		}
	}
}
