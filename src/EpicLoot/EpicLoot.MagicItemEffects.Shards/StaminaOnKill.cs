using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StaminaOnKill
{
	private static readonly KillCredit _credit = new KillCredit();

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit != null && !(localPlayer == null) && !(__instance == localPlayer) && !(attacker != localPlayer) && !__instance.IsPlayer() && !__instance.IsTamed())
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StaminaOnKill, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f) && _credit.TryClaim(__instance, hit))
			{
				localPlayer.AddStamina(localPlayer.GetMaxStamina() * totalActiveMagicEffectValue);
			}
		}
	}
}
