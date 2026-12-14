using UnityEngine;

namespace BalrondExtraSkills;

internal static class SneakSpeedBonus
{
	private const float MultiplierRefreshSeconds = 0.15f;

	private static Player s_player;

	private static bool s_applied;

	private static float s_baselineCrouchSpeed;

	private static float s_appliedCrouchSpeed;

	private static float s_nextMultiplierRefreshAt;

	private static float s_cachedMultiplier = 1f;

	private static float GetSpeedMultiplier(Player player)
	{
		if (player == null)
		{
			return 1f;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null && !settings.SneakSpeedBonusEnabled.Value)
		{
			return 1f;
		}
		float num = Mathf.Clamp(SkillRuntime.GetLevel(player, Skills.SkillType.Sneak) / 100f, -1f, 1f);
		float b = settings?.SneakSpeedBonusAt100.Value ?? 0.2f;
		return Mathf.Max(0.25f, 1f + Mathf.Max(0f, b) * num);
	}

	// Movement supplies the base rate. An active skill multiplies that rate once,
	// independent of which update ran first in the current frame.
	internal static float BaseSpeed(Player player) =>
		s_applied && player == s_player && Mathf.Approximately(player.m_crouchSpeed, s_appliedCrouchSpeed)
			? s_baselineCrouchSpeed : player.m_crouchSpeed;

	internal static void SetBaseSpeed(Player player, float speed)
	{
		if (s_applied && player == s_player)
		{
			s_baselineCrouchSpeed = speed;
			s_appliedCrouchSpeed = speed * s_cachedMultiplier;
			speed = s_appliedCrouchSpeed;
		}
		player.m_crouchSpeed = speed;
	}

	internal static void OnPlayerStatsUpdate(Player player)
	{
		if (!AllInOne.Settings.Ready || player == null || player != Player.m_localPlayer)
		{
			return;
		}
		if (s_player != player)
		{
			Restore();
			s_player = player;
			s_nextMultiplierRefreshAt = 0f;
			s_cachedMultiplier = 1f;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if ((settings != null && !settings.SneakSpeedBonusEnabled.Value) || !player.IsCrouching() || player.IsDead() || player.InCutscene() || player.InIntro())
		{
			Restore();
			return;
		}
		if (s_applied && !Mathf.Approximately(player.m_crouchSpeed, s_appliedCrouchSpeed))
		{
			s_baselineCrouchSpeed = player.m_crouchSpeed;
			s_applied = false;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime >= s_nextMultiplierRefreshAt)
		{
			s_nextMultiplierRefreshAt = unscaledTime + 0.15f;
			s_cachedMultiplier = GetSpeedMultiplier(player);
		}
		if (Mathf.Approximately(s_cachedMultiplier, 1f))
		{
			Restore();
			return;
		}
		if (!s_applied)
		{
			s_baselineCrouchSpeed = player.m_crouchSpeed;
		}
		s_appliedCrouchSpeed = s_baselineCrouchSpeed * s_cachedMultiplier;
		if (!Mathf.Approximately(player.m_crouchSpeed, s_appliedCrouchSpeed))
		{
			player.m_crouchSpeed = s_appliedCrouchSpeed;
		}
		s_applied = true;
	}

	internal static void ResetRuntimeState()
	{
		Restore();
		s_player = null;
		s_nextMultiplierRefreshAt = 0f;
		s_cachedMultiplier = 1f;
	}

	private static void Restore()
	{
		if (s_applied && s_player != null && Mathf.Approximately(s_player.m_crouchSpeed, s_appliedCrouchSpeed))
		{
			s_player.m_crouchSpeed = s_baselineCrouchSpeed;
		}
		s_applied = false;
		s_appliedCrouchSpeed = 0f;
	}
}
