using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class HaulingSkill : BaseSkill
{
	internal static class HaulingPatches
	{
		[HarmonyPatch(typeof(Player), "GetMaxCarryWeight")]
		private static class Player_GetMaxCarryWeight_Patch
		{
			[HarmonyPostfix]
			[HarmonyPriority(0)]
			private static void Postfix(Player __instance, ref float __result)
			{
				if (!s_suppressOwnCarryBonus && !(__instance == null))
				{
					__result += GetBonusCarryWeight(__instance);
				}
			}
		}
	}

	private static HaulingSkill _instance;

	private static bool s_suppressOwnCarryBonus;

	private static Player s_trackedPlayer;

	private static bool s_haveLastPosition;

	private static Vector3 s_lastPosition;

	private static float s_qualifyingDistance;

	private static float s_pendingXp;

	private static float s_sampleDistance;

	private static float s_nextExpensiveSampleAt;

	private const float ExpensiveSampleInterval = 0.2f;

	public static HaulingSkill Instance => _instance ?? (_instance = new HaulingSkill());

	internal static void ResetRuntimeState()
	{
		HaulingXPTracker.Reset();
		s_suppressOwnCarryBonus = false;
		s_trackedPlayer = null;
		s_haveLastPosition = false;
		s_lastPosition = Vector3.zero;
		s_qualifyingDistance = 0f;
		s_pendingXp = 0f;
		s_sampleDistance = 0f;
		s_nextExpensiveSampleAt = 0f;
	}

	private HaulingSkill()
		: base(15006, "haulingskill", "hauling")
	{
	}

	internal static float GetBonusCarryWeight(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		if (!SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			return 0f;
		}
		if (!Settings.Ready || !SkillServices.Settings.Hauling.Core || player.GetSkills() == null)
		{
			return 0f;
		}
		float level = SkillRuntime.GetLevel(player, Instance.SkillType);
		float b = SkillServices.Settings?.HaulingCarryWeightBonusAt100.Value ?? 50f;
		float skillEffectMultiplier = SkillRegistry.GetSkillEffectMultiplier(Instance.SkillType);
		return level / 100f * Mathf.Max(0f, b) * skillEffectMultiplier;
	}

	private static float GetCurrentWeight(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		Inventory inventory = player.GetInventory();
		return (inventory != null) ? Mathf.Max(0f, inventory.GetTotalWeight()) : 0f;
	}

	private static float GetFallbackCarryWeight()
	{
		return Mathf.Max(1f, SkillServices.Settings?.HaulingFallbackMaxCarryWeight.Value ?? 300f);
	}

	private static float GetTrainingCarryWeight(Player player)
	{
		if (player == null)
		{
			return GetFallbackCarryWeight();
		}
		try
		{
			s_suppressOwnCarryBonus = true;
			float maxCarryWeight = player.GetMaxCarryWeight();
			if (maxCarryWeight > 0f && !float.IsNaN(maxCarryWeight) && !float.IsInfinity(maxCarryWeight))
			{
				return maxCarryWeight;
			}
		}
		catch
		{
		}
		finally
		{
			s_suppressOwnCarryBonus = false;
		}
		return GetFallbackCarryWeight();
	}

	private static void ResetTracker(Player player)
	{
		s_trackedPlayer = player;
		s_haveLastPosition = player != null;
		s_lastPosition = (s_haveLastPosition ? player.transform.position : Vector3.zero);
		s_qualifyingDistance = 0f;
		s_pendingXp = 0f;
		s_sampleDistance = 0f;
		s_nextExpensiveSampleAt = 0f;
	}

	private static bool CanTrainFromMovement(Player player)
	{
		if (player == null)
		{
			return false;
		}
		if (player != Player.m_localPlayer)
		{
			return false;
		}
		if (!SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			return false;
		}
		if (player.IsDead() || player.InCutscene() || player.InIntro())
		{
			return false;
		}
		if (!player.IsOnGround())
		{
			return false;
		}
		if (OdinHorseCompat.IsMounted(player))
		{
			return false;
		}
		if (player.GetStandingOnShip() != null)
		{
			return false;
		}
		return player.m_moveDir.sqrMagnitude > 0.0001f;
	}

	internal static void OnPlayerStatsUpdate(Player player)
	{
		if (!Settings.Ready || !SkillRuntime.IsLocal(player) || !SkillRegistry.IsSkillEnabled(Instance.SkillType)) return;
		var policy = SkillServices.Settings.Hauling;
		if (policy.Perks) HaulingXPTracker.Sample(player, policy.Fallback);
		if (policy.Core) TrackMovement(player);
	}

	private static void TrackMovement(Player player)
	{
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		if (!SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			ResetRuntimeState();
			return;
		}
		if (s_trackedPlayer != player || !s_haveLastPosition)
		{
			ResetTracker(player);
			return;
		}
		Vector3 position = player.transform.position;
		Vector3 vector = position - s_lastPosition;
		s_lastPosition = position;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (magnitude <= 0f)
		{
			return;
		}
		ExtraSkillsConfig settings = SkillServices.Settings;
		float num = Mathf.Max(0.1f, settings?.HaulingTeleportDistanceCutoff.Value ?? 5f);
		if (magnitude > num)
		{
			s_sampleDistance = 0f;
			s_nextExpensiveSampleAt = Time.unscaledTime + 0.2f;
			return;
		}
		s_sampleDistance += magnitude;
		if (Time.unscaledTime < s_nextExpensiveSampleAt)
		{
			return;
		}
		s_nextExpensiveSampleAt = Time.unscaledTime + 0.2f;
		float num2 = s_sampleDistance;
		s_sampleDistance = 0f;
		if (num2 <= 0f || !CanTrainFromMovement(player))
		{
			return;
		}
		float trainingCarryWeight = GetTrainingCarryWeight(player);
		if (trainingCarryWeight <= 0f)
		{
			return;
		}
		float num3 = GetCurrentWeight(player) / trainingCarryWeight;
		float num4 = Mathf.Max(0.01f, settings?.HaulingWeightRatioThreshold.Value ?? 0.75f);
		if (num3 < num4)
		{
			return;
		}
		float num5 = Mathf.Max(0f, settings?.HaulingXpPerMeter.Value ?? 0.04f);
		if (num5 <= 0f)
		{
			return;
		}
		float max = Mathf.Max(1f, settings?.HaulingMaxLoadXpMultiplier.Value ?? 2f);
		float num6 = Mathf.Clamp(num3 / num4, 1f, max);
		s_qualifyingDistance += num2;
		s_pendingXp += num2 * num5 * num6;
		float num7 = Mathf.Max(0.1f, settings?.HaulingAwardDistance.Value ?? 5f);
		if (!(s_qualifyingDistance < num7))
		{
			float num8 = s_pendingXp;
			s_qualifyingDistance = 0f;
			s_pendingXp = 0f;
			if (num8 > 0f)
			{
				SkillXpRouter.Raise(player, Instance.SkillType, num8, "Hauling distance");
			}
		}
	}
}
