using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public static class AddLifeSteal
{
	public static void CheckAndDoLifeSteal(HitData hit, Character attacker, float healthBeforeHit)
	{
		if (attacker == null)
		{
			return;
		}
		Player player = attacker as Player;
		if ((object)player == null)
		{
			return;
		}
		ItemDrop.ItemData weapon = MagicEffectsHelper.GetActiveWeapon(player);
		if (weapon != null)
		{
			float lifeStealMultiplier = 0f;
			ModifyWithLowHealth.Apply(player, MagicEffectType.LifeSteal, (string effect) =>
			{
				lifeStealMultiplier += MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, weapon, effect, 0.01f);
			});
			if (lifeStealMultiplier != 0f)
			{
				attacker.Heal(MagicEffectsHelper.GetCountedDamage(hit, healthBeforeHit) * lifeStealMultiplier);
			}
		}
	}
}
