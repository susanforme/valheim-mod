using BepInEx.Configuration;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class PenaltyScaling
{
	public const float DefaultMovementPenaltyReference = 0.4f;

	public static float MovementPenaltyReference = 0.4f;

	private static bool _measuringSpeed;

	private static Player _penaltyPlayer;

	private static int _penaltyFrame = -1;

	private static float _penaltyFixedTime = float.NaN;

	private static float _penaltyValue;

	public static void RefreshGlobalConfig()
	{
		MovementPenaltyReference = Mathf.Max(0.001f, EffectConfig.Global("MovementPenaltyReference", 0.4f));
	}

	public static float WeightFactor(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		float num = Mathf.Max(1f, player.GetMaxCarryWeight());
		return Mathf.Clamp01(player.GetInventory().GetTotalWeight() / num);
	}

	public static float ReferenceSpeed(Player player)
	{
		if (!(player == null))
		{
			return player.m_speed;
		}
		return 0f;
	}

	public static float CurrentSpeed(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		float speed = player.m_speed * (1f + player.GetEquipmentMovementModifier());
		if (((Character)player).m_seman != null)
		{
			((Character)player).m_seman.ApplyStatusEffectSpeedMods(ref speed, ((Character)player).m_currentVel);
		}
		return Mathf.Max(0f, speed);
	}

	public static float MovementPenalty(Player player)
	{
		float num = ReferenceSpeed(player);
		if (num <= 0f || _measuringSpeed)
		{
			return 0f;
		}
		int frameCount = Time.frameCount;
		float fixedTime = Time.fixedTime;
		bool flag = _penaltyFrame == frameCount && _penaltyFixedTime == fixedTime && (object)_penaltyPlayer == player;
		if (flag)
		{
			ConfigEntry<bool> verifyPenaltyScalingCache = ELConfig.VerifyPenaltyScalingCache;
			if (verifyPenaltyScalingCache == null || !verifyPenaltyScalingCache.Value)
			{
				return _penaltyValue;
			}
		}
		_measuringSpeed = true;
		try
		{
			float num2 = Mathf.Clamp01(1f - CurrentSpeed(player) / num);
			if (flag)
			{
				if (!Mathf.Approximately(num2, _penaltyValue))
				{
					EpicLoot.LogWarningForce($"PenaltyScaling: cached movement penalty {_penaltyValue} != recomputed {num2} " + $"(frame {frameCount}, fixedTime {fixedTime})");
				}
				return _penaltyValue;
			}
			_penaltyPlayer = player;
			_penaltyFrame = frameCount;
			_penaltyFixedTime = fixedTime;
			_penaltyValue = num2;
			return num2;
		}
		finally
		{
			_measuringSpeed = false;
		}
	}

	public static float MovementPenaltyFactor(Player player)
	{
		return Mathf.Clamp01(MovementPenalty(player) / MovementPenaltyReference);
	}
}
