using UnityEngine;

namespace AllInOne.SkillFeatures;

// Movement owns the base. A percentage bonus and a flat bonus compete for
// the same effect, so neither reads a speed already modified by the other.
internal static class SneakSpeedBonus
{
	private static Player actor;
	private static float baseline, applied;

	internal static float BaseSpeed(Player player) =>
		player == actor && Mathf.Approximately(player.m_crouchSpeed, applied)
			? baseline : player.m_crouchSpeed;

	internal static void SetBaseSpeed(Player player, float speed)
	{
		if (player == actor) Apply(player, speed);
		else player.m_crouchSpeed = speed;
	}

	internal static void OnPlayerStatsUpdate(Player player)
	{
		if (player != actor) ResetRuntimeState();
		if (player == null || player != Player.m_localPlayer) return;
		Apply(player, BaseSpeed(player));
	}

	private static void Apply(Player player, float speed)
	{
		actor = null;
		player.m_crouchSpeed = speed;
		if (!Settings.Ready || !player.IsCrouching() || player.IsDead() || player.InCutscene() ||
			player.InIntro() || player.IsEncumbered()) return;

		float bonus = 0f;
		var settings = SkillServices.Settings;
		if (settings?.SneakSpeedBonusEnabled.Value == true)
		{
			float fraction = Mathf.Clamp(SkillRuntime.GetLevel(player, Skills.SkillType.Sneak) / 100f, -1f, 1f);
			bonus = speed * Mathf.Max(-.75f, settings.SneakSpeedBonusAt100.Value * fraction);
		}
		if (PerkConfig.EnableStealth.Value && bonus >= 0f)
		{
			float factor = player.GetBonusSkillFactor(Skills.SkillType.Sneak, PerkConfig.SneakBonusesPastLevel100);
			bonus = Mathf.Max(bonus, PerkConfig.SneakSpeedFactor.Value * (factor * 100f));
		}
		if (bonus == 0f || float.IsNaN(bonus) || float.IsInfinity(bonus)) return;
		actor = player;
		baseline = speed;
		player.m_crouchSpeed = applied = speed + bonus;
	}

	internal static void ResetRuntimeState()
	{
		if (actor != null) actor.m_crouchSpeed = BaseSpeed(actor);
		actor = null;
	}
}
