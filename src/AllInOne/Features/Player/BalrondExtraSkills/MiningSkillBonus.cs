using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class MiningSkillBonus
{
	[HarmonyPatch(typeof(Destructible), "RPC_Damage")]
	private static class Destructible_RPC_Damage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(HitData hit)
		{
			ApplyMiningPickaxeBonus(hit);
		}
	}

	[HarmonyPatch(typeof(MineRock), "RPC_Hit")]
	private static class MineRock_RPC_Hit_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(HitData hit)
		{
			ApplyMiningPickaxeBonus(hit);
		}
	}

	[HarmonyPatch(typeof(MineRock5), "RPC_Damage")]
	private static class MineRock5_RPC_Damage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(HitData hit)
		{
			ApplyMiningPickaxeBonus(hit);
		}
	}

	private static float GetMiningPickaxeBonusMultiplier(float skillLevel)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null && !settings.MiningBonusEnabled.Value)
		{
			return 1f;
		}
		float num = Mathf.Clamp(skillLevel, -100f, 100f);
		float b = settings?.MiningBonusMultiplier.Value ?? 1f;
		float b2 = settings?.MiningPickaxeBonusAt100.Value ?? 0.25f;
		float num2 = num / 100f * Mathf.Max(0f, b2) * Mathf.Max(0f, b);
		return Mathf.Max(0.05f, 1f + num2);
	}

	private static void ApplyMiningPickaxeBonus(HitData hit)
	{
		if (hit != null && !(hit.m_damage.m_pickaxe <= 0f))
		{
			float playerSkillLevel = SkillHitUtil.GetPlayerSkillLevel(hit, Skills.SkillType.Pickaxes);
			float miningPickaxeBonusMultiplier = GetMiningPickaxeBonusMultiplier(playerSkillLevel);
			if (!Mathf.Approximately(miningPickaxeBonusMultiplier, 1f))
			{
				hit.m_damage.m_pickaxe = Mathf.Max(0f, hit.m_damage.m_pickaxe * miningPickaxeBonusMultiplier);
			}
		}
	}
}
