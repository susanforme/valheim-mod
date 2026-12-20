using EpicLoot.General;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DamageTakenGivesAdrenaline
{
	public static void OnDamageTaken(Character __instance, HitData hit)
	{
		if (hit != null && !(__instance != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DamageTakenGivesAdrenaline);
			if (!(totalActiveMagicEffectValue <= 0f) && hit.m_damage.EpicLootGetTotalDamageAgainstPlayer() > 0f)
			{
				Player.m_localPlayer.AddAdrenaline(totalActiveMagicEffectValue);
			}
		}
	}
}
