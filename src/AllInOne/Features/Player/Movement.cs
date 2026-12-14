// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Movement
{
	private const float GroundCheckEvery = 0.25f;

	private static readonly AccessTools.FieldRef<Character, Collider> _ground = AccessTools.FieldRefAccess<Character, Collider>("m_lastGroundCollider");

	private static float _nextGroundCheck;

	private static bool _onPath;

	private static Player _swimPlayer;

	private static float _baseSwimSpeed;

	private static float _baseDrainMin;

	private static float _baseDrainMax;

	private static bool _swimApplied;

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

	internal static float PathFactor(Player p)
	{
		if (AllInOnePlugin.PathSpeedPercent == null)
		{
			return 1f;
		}
		float num = Mathf.Clamp(AllInOnePlugin.PathSpeedPercent.Value, 100f, 200f);
		if (num <= 100.01f || p == null || p != Player.m_localPlayer)
		{
			return 1f;
		}
		if (Time.time >= _nextGroundCheck)
		{
			_nextGroundCheck = Time.time + 0.25f;
			_onPath = p.IsOnGround() && OnPath(p);
		}
		if (!_onPath)
		{
			return 1f;
		}
		return num / 100f;
	}

	private static bool OnPath(Player p)
	{
		Collider collider = _ground(p);
		if (collider != null && collider.GetComponentInParent<Piece>() != null)
		{
			return true;
		}
		Heightmap heightmap = ((collider != null) ? collider.GetComponent<Heightmap>() : null);
		if (heightmap == null)
		{
			heightmap = Heightmap.FindHeightmap(p.transform.position);
		}
		if (heightmap == null)
		{
			return false;
		}
		Color paintMask = heightmap.GetPaintMask(p.transform.position);
		bool num = paintMask.r > 0.5f && paintMask.g < 0.5f && paintMask.b < 0.5f;
		bool flag = paintMask.b > 0.5f && paintMask.r < 0.5f && paintMask.g < 0.5f;
		return num || flag;
	}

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
			_regenPlayer = localPlayer;
			_regenApplied = false;
		}
		if (num3)
		{
			if (_regenApplied)
			{
				localPlayer.m_staminaRegen = _baseRegen;
				localPlayer.m_staminaRegenDelay = _baseRegenDelay;
				_regenApplied = false;
			}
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
			_landPlayer = localPlayer;
			_landApplied = false;
		}
		if (num8)
		{
			if (_landApplied)
			{
				localPlayer.m_speed = _baseJog;
				localPlayer.m_walkSpeed = _baseWalk;
				localPlayer.m_runSpeed = _baseRun;
				localPlayer.m_crouchSpeed = _baseCrouch;
				localPlayer.m_jumpForce = _baseJump;
				localPlayer.m_runStaminaDrain = _baseRunDrain;
				localPlayer.m_sneakStaminaDrain = _baseSneakDrain;
				localPlayer.m_jumpStaminaUsage = _baseJumpStamina;
				_landApplied = false;
			}
			return;
		}
		if (!_landApplied)
		{
			_baseJog = localPlayer.m_speed;
			_baseWalk = localPlayer.m_walkSpeed;
			_baseRun = localPlayer.m_runSpeed;
			_baseCrouch = localPlayer.m_crouchSpeed;
			_baseJump = localPlayer.m_jumpForce;
			_baseRunDrain = localPlayer.m_runStaminaDrain;
			_baseSneakDrain = localPlayer.m_sneakStaminaDrain;
			_baseJumpStamina = localPlayer.m_jumpStaminaUsage;
			_landApplied = true;
		}
		localPlayer.m_speed = _baseJog * num;
		localPlayer.m_walkSpeed = _baseWalk * num;
		localPlayer.m_runSpeed = _baseRun * num2;
		localPlayer.m_crouchSpeed = (localPlayer.IsEncumbered() ? _baseCrouch : (_baseCrouch * num3));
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
		bool num3 = Mathf.Abs(num - 1f) < 0.001f && Mathf.Abs(num2 - 1f) < 0.001f;
		if (localPlayer != _swimPlayer)
		{
			_swimPlayer = localPlayer;
			_swimApplied = false;
		}
		if (num3)
		{
			if (_swimApplied)
			{
				localPlayer.m_swimSpeed = _baseSwimSpeed;
				localPlayer.m_swimStaminaDrainMinSkill = _baseDrainMin;
				localPlayer.m_swimStaminaDrainMaxSkill = _baseDrainMax;
				_swimApplied = false;
			}
			return;
		}
		if (!_swimApplied)
		{
			_baseSwimSpeed = localPlayer.m_swimSpeed;
			_baseDrainMin = localPlayer.m_swimStaminaDrainMinSkill;
			_baseDrainMax = localPlayer.m_swimStaminaDrainMaxSkill;
			_swimApplied = true;
		}
		localPlayer.m_swimSpeed = _baseSwimSpeed * num;
		localPlayer.m_swimStaminaDrainMinSkill = _baseDrainMin * num2;
		localPlayer.m_swimStaminaDrainMaxSkill = _baseDrainMax * num2;
	}
}

[HarmonyPatch(typeof(Player), "GetJogSpeedFactor")]
internal static class Patch_Player_GetJogSpeedFactor_Path
{
	private static void Postfix(Player __instance, ref float __result)
	{
		__result *= Movement.PathFactor(__instance);
	}
}

[HarmonyPatch(typeof(Player), "GetRunSpeedFactor")]
internal static class Patch_Player_GetRunSpeedFactor_Path
{
	private static void Postfix(Player __instance, ref float __result)
	{
		__result *= Movement.PathFactor(__instance);
	}
}
