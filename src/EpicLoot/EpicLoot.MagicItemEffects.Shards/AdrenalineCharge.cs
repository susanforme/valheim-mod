namespace EpicLoot.MagicItemEffects.Shards;

public static class AdrenalineCharge
{
	private const float CooldownFloor = 1f;

	public static void OnAdrenalineActivated(Player player)
	{
		if (player.m_guardianSE == null || player.m_guardianPowerCooldown <= 0f)
		{
			return;
		}
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.AdrenalineCharge, 0.01f);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			player.m_guardianPowerCooldown *= 1f - totalActiveMagicEffectValue;
			if (player.m_guardianPowerCooldown < 1f)
			{
				player.m_guardianPowerCooldown = 0f;
			}
		}
	}
}
