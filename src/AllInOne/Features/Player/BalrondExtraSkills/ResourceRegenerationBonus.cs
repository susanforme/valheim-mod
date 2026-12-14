using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class ResourceRegenerationBonus
{
	[HarmonyPatch(typeof(SEMan), "ModifyHealthRegen")]
	private static class SEMan_ModifyHealthRegen_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SEMan __instance, ref float __0)
		{
			Player localOwner = GetLocalOwner(__instance);
			if (!(localOwner == null))
			{
				RefreshMultipliers(localOwner);
				__0 *= s_healthMultiplier;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyStaminaRegen")]
	private static class SEMan_ModifyStaminaRegen_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SEMan __instance, ref float __0)
		{
			Player localOwner = GetLocalOwner(__instance);
			if (!(localOwner == null))
			{
				RefreshMultipliers(localOwner);
				__0 *= s_staminaMultiplier;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyEitrRegen")]
	private static class SEMan_ModifyEitrRegen_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SEMan __instance, ref float __0)
		{
			Player localOwner = GetLocalOwner(__instance);
			if (!(localOwner == null))
			{
				RefreshMultipliers(localOwner);
				__0 *= s_eitrMultiplier;
			}
		}
	}

	private static readonly Skills.SkillType VitalityType = (Skills.SkillType)15001;

	private static readonly Skills.SkillType ArcanaType = (Skills.SkillType)15002;

	private static readonly Skills.SkillType EnduranceType = (Skills.SkillType)15003;

	private const float CacheSeconds = 0.15f;

	private static Player s_cachedPlayer;

	private static SEMan s_cachedSeMan;

	private static float s_nextRefreshAt;

	private static float s_healthMultiplier = 1f;

	private static float s_staminaMultiplier = 1f;

	private static float s_eitrMultiplier = 1f;

	internal static void ResetRuntimeState()
	{
		s_cachedPlayer = null;
		s_cachedSeMan = null;
		s_nextRefreshAt = 0f;
		s_healthMultiplier = 1f;
		s_staminaMultiplier = 1f;
		s_eitrMultiplier = 1f;
	}

	private static Player GetLocalOwner(SEMan seman)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || seman == null)
		{
			return null;
		}
		if ((object)s_cachedPlayer != localPlayer)
		{
			s_cachedPlayer = localPlayer;
			try
			{
				s_cachedSeMan = localPlayer.GetSEMan();
			}
			catch
			{
				s_cachedSeMan = null;
			}
			s_nextRefreshAt = 0f;
		}
		return (s_cachedSeMan == seman) ? localPlayer : null;
	}

	private static float GetMultiplier(Player player, Skills.SkillType type, float percentAt100)
	{
		if (player == null || !BalrondSkillSystem.IsSkillEnabled(type))
		{
			return 1f;
		}
		float num = SkillRuntime.SignedFactor(player, type);
		float skillEffectMultiplier = BalrondSkillSystem.GetSkillEffectMultiplier(type);
		float num2 = Mathf.Max(0f, percentAt100);
		float num3 = 1f + num * skillEffectMultiplier * (num2 / 100f);
		if (float.IsNaN(num3) || float.IsInfinity(num3))
		{
			return 1f;
		}
		return Mathf.Max(0f, num3);
	}

	private static void RefreshMultipliers(Player player)
	{
		float unscaledTime = Time.unscaledTime;
		if (!(unscaledTime < s_nextRefreshAt))
		{
			s_nextRefreshAt = unscaledTime + 0.15f;
			ExtraSkillsConfig settings = BesRuntime.Settings;
			float percentAt = settings?.VitalityHealthRegenBonusPercentAt100.Value ?? 10f;
			float percentAt2 = settings?.EnduranceStaminaRegenBonusPercentAt100.Value ?? 10f;
			float percentAt3 = settings?.ArcanaEitrRegenBonusPercentAt100.Value ?? 10f;
			s_healthMultiplier = GetMultiplier(player, VitalityType, percentAt);
			s_staminaMultiplier = GetMultiplier(player, EnduranceType, percentAt2);
			s_eitrMultiplier = GetMultiplier(player, ArcanaType, percentAt3);
		}
	}
}
