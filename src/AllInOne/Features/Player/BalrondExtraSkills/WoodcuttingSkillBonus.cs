using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class WoodcuttingSkillBonus
{
	[HarmonyPatch(typeof(TreeBase), "RPC_Damage")]
	private static class TreeBase_RPC_Damage_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(HitData hit)
		{
			ApplyUnifiedWoodcuttingPipeline(hit);
		}
	}

	[HarmonyPatch(typeof(TreeLog), "RPC_Damage")]
	private static class TreeLog_RPC_Damage_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(HitData hit)
		{
			ApplyUnifiedWoodcuttingPipeline(hit);
		}
	}

	[HarmonyPatch(typeof(Destructible), "RPC_Damage")]
	private static class Destructible_RPC_Damage_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(Destructible __instance, HitData hit)
		{
			if (!(__instance == null) && __instance.m_destructibleType == DestructibleType.Tree)
			{
				ApplyUnifiedWoodcuttingPipeline(hit);
			}
		}
	}

	private static float GetDirectChopMultiplier(float skillLevel)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null && !settings.WoodcuttingBonusEnabled.Value)
		{
			return 1f;
		}
		float num = Mathf.Clamp(skillLevel / 100f, -1f, 1f);
		float b = settings?.WoodcuttingBonusMultiplier.Value ?? 1f;
		float b2 = settings?.WoodcuttingChopBonusAt100.Value ?? 0.25f;
		return Mathf.Max(0.05f, 1f + num * Mathf.Max(0f, b2) * Mathf.Max(0f, b));
	}

	private static void ApplyUnifiedWoodcuttingPipeline(HitData hit)
	{
		if (hit == null)
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		float playerSkillLevel = SkillHitUtil.GetPlayerSkillLevel(hit, Skills.SkillType.WoodCutting);
		float chop = hit.m_damage.m_chop;
		float b = settings?.WoodcuttingMinChopToConsider.Value ?? 0.001f;
		if (chop > Mathf.Max(0f, b))
		{
			float directChopMultiplier = GetDirectChopMultiplier(playerSkillLevel);
			if (!Mathf.Approximately(directChopMultiplier, 1f))
			{
				hit.m_damage.m_chop = Mathf.Max(0f, hit.m_damage.m_chop * directChopMultiplier);
			}
		}
		if (playerSkillLevel <= 0f || (settings != null && !settings.WoodcuttingVirtualChopEnabled.Value) || ((settings == null || settings.WoodcuttingVirtualChopOnlyIfNoChopDamage.Value) && chop > 0f))
		{
			return;
		}
		float b2 = settings?.WoodcuttingVirtualChopMaxConvertAt100.Value ?? 0.12f;
		float b3 = settings?.WoodcuttingVirtualChopMultiplier.Value ?? 1f;
		float num = Mathf.Clamp01(playerSkillLevel / 100f) * Mathf.Max(0f, b2) * Mathf.Max(0f, b3);
		if (!(num <= 0f))
		{
			float num2 = hit.m_damage.m_damage + hit.m_damage.m_blunt + hit.m_damage.m_slash + hit.m_damage.m_pierce;
			if (!(num2 <= 0f))
			{
				hit.m_damage.m_chop += num2 * num;
			}
		}
	}
}
