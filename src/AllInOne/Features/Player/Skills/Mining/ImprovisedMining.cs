using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class ImprovisedMining
{
	[HarmonyPatch(typeof(MineRock), "RPC_Hit")]
	private static class MineRockPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(HitData hit)
		{
			Apply(hit);
		}
	}

	[HarmonyPatch(typeof(MineRock5), "RPC_Damage")]
	private static class MineRock5Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(HitData hit)
		{
			Apply(hit);
		}
	}

	[HarmonyPatch(typeof(Destructible), "RPC_Damage")]
	private static class DestructiblePatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(HitData hit)
		{
			Apply(hit);
		}
	}

	private static void Apply(HitData hit)
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (!Settings.Ready || settings == null || !settings.ImprovisedMiningEnabled.Value || hit == null || hit.m_damage.m_pickaxe > 0f)
		{
			return;
		}
		Character attacker = hit.GetAttacker();
		Player player = attacker as Player;
		if (player == null || hit.m_skill == Skills.SkillType.Bows || hit.m_skill == Skills.SkillType.Crossbows || hit.m_skill == Skills.SkillType.ElementalMagic || hit.m_skill == Skills.SkillType.BloodMagic)
		{
			return;
		}
		float num = hit.m_damage.m_damage + hit.m_damage.m_blunt + hit.m_damage.m_slash + hit.m_damage.m_pierce;
		if (!(num <= 0f))
		{
			float num2 = Mathf.Clamp01(SkillRuntime.GetLevel(player, Skills.SkillType.Pickaxes, signed: false) / 100f);
			float num3 = settings.ImprovisedMiningChanceAt100.Value * num2;
			if (!(num3 <= 0f) && !(Random.value > num3))
			{
				hit.m_damage.m_pickaxe += Mathf.Max(0f, settings.ImprovisedMiningPickaxeDamage.Value);
			}
		}
	}
}
