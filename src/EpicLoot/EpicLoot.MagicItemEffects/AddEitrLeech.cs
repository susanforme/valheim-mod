using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public static class AddEitrLeech
{
	public static void OnDamageDealt(HitData hit, Character attacker, float healthBeforeHit)
	{
		if (!(attacker == null) && attacker is Player player)
		{
			ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(player);
			if (activeWeapon != null && activeWeapon.IsMagic() && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, activeWeapon, MagicEffectType.EitrLeech, out var effectValue, 0.01f))
			{
				player.AddEitr(MagicEffectsHelper.GetCountedDamage(hit, healthBeforeHit) * effectValue);
			}
		}
	}
}
