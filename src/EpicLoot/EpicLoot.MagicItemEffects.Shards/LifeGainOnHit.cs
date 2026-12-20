using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class LifeGainOnHit
{
	public static void OnDamageDealt(HitData hit, Character attacker)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(player);
		if (activeWeapon != null && activeWeapon.IsMagic())
		{
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, activeWeapon, MagicEffectType.LifeGainOnHit);
			if (!(totalActiveMagicEffectValueForWeapon <= 0f) && !(hit.m_damage.EpicLootGetTotalDamage() <= 0f))
			{
				player.Heal(totalActiveMagicEffectValueForWeapon);
			}
		}
	}
}
