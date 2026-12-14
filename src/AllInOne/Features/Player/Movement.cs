// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using BepInEx.Configuration;
using AllInOne.SkillFeatures;
using UnityEngine;

namespace AllInOne;

internal static class Movement
{
	private static Player _swimPlayer;

	private static float _baseSwimSpeed, _baseSwimMin, _baseSwimMax;

	private static Player _regenPlayer;

	private static float _baseRegen;

	private static float _baseRegenDelay;

	private static bool _regenApplied;

	private static Player _landPlayer;

	private static float _baseJog;

	private static float _baseWalk;

	private static float _baseRun;

	private static float _baseCrouch;

	private static float _baseJump;

	private static float _baseRunDrain;

	private static float _baseSneakDrain;

	private static float _baseJumpStamina;

	private static bool _landApplied;

	internal static void ApplyRegen()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || AllInOnePlugin.StaminaRegenPercent == null || AllInOnePlugin.StaminaRegenDelayPercent == null)
		{
			return;
		}
		float num = Mathf.Clamp(AllInOnePlugin.StaminaRegenPercent.Value, 100f, 500f) / 100f;
		float num2 = Mathf.Clamp(AllInOnePlugin.StaminaRegenDelayPercent.Value, 0f, 100f) / 100f;
		bool num3 = Mathf.Abs(num - 1f) < 0.001f && Mathf.Abs(num2 - 1f) < 0.001f;
		if (localPlayer != _regenPlayer)
		{
			RestoreRegen();
			_regenPlayer = localPlayer;
		}
		if (num3)
		{
			RestoreRegen();
			return;
		}
		if (!_regenApplied)
		{
			_baseRegen = localPlayer.m_staminaRegen;
			_baseRegenDelay = localPlayer.m_staminaRegenDelay;
			_regenApplied = true;
		}
		localPlayer.m_staminaRegen = _baseRegen * num;
		localPlayer.m_staminaRegenDelay = _baseRegenDelay * num2;
	}

	private static float Pct(ConfigEntry<float> e, float min, float max)
	{
		if (e != null)
		{
			return Mathf.Clamp(e.Value, min, max) / 100f;
		}
		return 1f;
	}

	internal static void ApplyLand()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		float num = Pct(AllInOnePlugin.WalkSpeedPercent, 50f, 200f);
		float num2 = Pct(AllInOnePlugin.RunSpeedPercent, 50f, 200f);
		float num3 = Pct(AllInOnePlugin.SneakSpeedPercent, 50f, 200f);
		float num4 = Pct(AllInOnePlugin.JumpHeightPercent, 25f, 200f);
		float num5 = Pct(AllInOnePlugin.RunStaminaPercent, 0f, 200f);
		float num6 = Pct(AllInOnePlugin.SneakStaminaPercent, 0f, 200f);
		float num7 = Pct(AllInOnePlugin.JumpStaminaPercent, 0f, 200f);
		bool num8 = Near1(num) && Near1(num2) && Near1(num3) && Near1(num4) && Near1(num5) && Near1(num6) && Near1(num7);
		if (localPlayer != _landPlayer)
		{
			RestoreLand();
			_landPlayer = localPlayer;
		}
		if (num8)
		{
			RestoreLand();
			return;
		}
		if (!_landApplied)
		{
			_baseJog = localPlayer.m_speed;
			_baseWalk = localPlayer.m_walkSpeed;
			_baseRun = localPlayer.m_runSpeed;
			_baseCrouch = SneakSpeedBonus.BaseSpeed(localPlayer);
			_baseJump = localPlayer.m_jumpForce;
			_baseRunDrain = localPlayer.m_runStaminaDrain;
			_baseSneakDrain = localPlayer.m_sneakStaminaDrain;
			_baseJumpStamina = localPlayer.m_jumpStaminaUsage;
			_landApplied = true;
		}
		localPlayer.m_speed = _baseJog * num;
		localPlayer.m_walkSpeed = _baseWalk * num;
		localPlayer.m_runSpeed = _baseRun * num2;
		SneakSpeedBonus.SetBaseSpeed(localPlayer, localPlayer.IsEncumbered() ? _baseCrouch : _baseCrouch * num3);
		localPlayer.m_jumpForce = _baseJump * Mathf.Sqrt(num4);
		localPlayer.m_runStaminaDrain = _baseRunDrain * num5;
		localPlayer.m_sneakStaminaDrain = _baseSneakDrain * num6;
		localPlayer.m_jumpStaminaUsage = _baseJumpStamina * num7;
	}

	private static bool Near1(float v)
	{
		return Mathf.Abs(v - 1f) < 0.001f;
	}

	internal static void ApplySwim()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || AllInOnePlugin.SwimSpeedPercent == null || AllInOnePlugin.SwimStaminaPercent == null)
		{
			return;
		}
		float num = Mathf.Clamp(AllInOnePlugin.SwimSpeedPercent.Value, 100f, 300f) / 100f;
		float num2 = Mathf.Clamp(AllInOnePlugin.SwimStaminaPercent.Value, 0f, 100f) / 100f;
		if (localPlayer != _swimPlayer)
		{
			RestoreSwim();
			_swimPlayer = localPlayer;
			_baseSwimSpeed = localPlayer.m_swimSpeed;
			_baseSwimMin = localPlayer.m_swimStaminaDrainMinSkill;
			_baseSwimMax = localPlayer.m_swimStaminaDrainMaxSkill;
		}
		localPlayer.m_swimSpeed = _baseSwimSpeed * num;
		localPlayer.m_swimStaminaDrainMinSkill = Diving.DiveSettings._swimStaminaDrainMinSkill.Value * num2;
		localPlayer.m_swimStaminaDrainMaxSkill = Diving.DiveSettings._swimStaminaDrainMaxSkill.Value * num2;
	}

	private static void RestoreLand()
	{
		var localPlayer = _landPlayer;
		if (!_landApplied || localPlayer == null) { _landApplied = false; return; }
		localPlayer.m_speed = _baseJog;
		localPlayer.m_walkSpeed = _baseWalk;
		localPlayer.m_runSpeed = _baseRun;
		SneakSpeedBonus.SetBaseSpeed(localPlayer, _baseCrouch);
		localPlayer.m_jumpForce = _baseJump;
		localPlayer.m_runStaminaDrain = _baseRunDrain;
		localPlayer.m_sneakStaminaDrain = _baseSneakDrain;
		localPlayer.m_jumpStaminaUsage = _baseJumpStamina;
		_landApplied = false;
	}

	private static void RestoreRegen()
	{
		var localPlayer = _regenPlayer;
		if (!_regenApplied || localPlayer == null) { _regenApplied = false; return; }
		localPlayer.m_staminaRegen = _baseRegen;
		localPlayer.m_staminaRegenDelay = _baseRegenDelay;
		_regenApplied = false;
	}

	private static void RestoreSwim()
	{
		if (_swimPlayer == null) return;
		_swimPlayer.m_swimSpeed = _baseSwimSpeed;
		_swimPlayer.m_swimStaminaDrainMinSkill = _baseSwimMin;
		_swimPlayer.m_swimStaminaDrainMaxSkill = _baseSwimMax;
	}

	internal static void Reset()
	{
		SneakSpeedBonus.ResetRuntimeState();
		RestoreLand();
		RestoreRegen();
		RestoreSwim();
		_landPlayer = _regenPlayer = _swimPlayer = null;
	}
}
