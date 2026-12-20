using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public static class LifeAfterKill
{
	private static readonly KillCredit _credit = new KillCredit();

	public static void OnDamageDealt(Character target, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit == null || localPlayer == null || target == localPlayer || attacker != localPlayer || target.IsPlayer() || target.IsTamed() || localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.LifeAfterKill) <= 0f || !_credit.TryClaim(target, hit))
		{
			return;
		}
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(localPlayer);
		if (activeWeapon != null)
		{
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(localPlayer, activeWeapon, MagicEffectType.LifeAfterKill);
			if (!(totalActiveMagicEffectValueForWeapon <= 0f))
			{
				localPlayer.Heal(totalActiveMagicEffectValueForWeapon);
			}
		}
	}
}
