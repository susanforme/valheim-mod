namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class GainOnBlockResource
{
	public static void GainOnBlock(Humanoid blocker, bool IsBlocked)
	{
		Player localPlayer = Player.m_localPlayer;
		if (IsBlocked && !(localPlayer == null) && !(blocker != localPlayer) && !localPlayer.IsDead())
		{
			localPlayer.Heal(localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.LifeGainOnBlock));
			localPlayer.AddStamina(localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StaminaGainOnBlock));
			localPlayer.AddEitr(localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.EitrGainOnBlock));
		}
	}
}
