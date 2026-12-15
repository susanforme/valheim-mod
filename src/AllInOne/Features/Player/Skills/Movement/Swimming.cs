using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Swimming
{
	[HarmonyPatch(typeof(Character))]
	public static class SwimmingSpeedPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("UpdateSwimming")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Swim skill movement increase.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), "m_swimSpeed"))))
			{
				codeMatcher.RemoveInstruction().InsertAndAdvance(Transpilers.EmitDelegate<Func<Character, float>>(ModifySwimSpeedbySkill));
			}
			return codeMatcher.Instructions();
		}

		public static float ModifySwimSpeedbySkill(Character __instance)
		{
			if (!Settings.Ready || !PerkConfig.EnableSwimming.Value || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
			{
				return __instance.m_swimSpeed;
			}
			float skillFactor = __instance.GetSkillFactor(Skills.SkillType.Swim);
			// The old bonus combines a flat +1 with a level-dependent increase.
			float flat = RewardCurve.Fixed(skillFactor * 100f, PerkConfig.SwimSpeedRequiredLevel.Value, PerkConfig.LinearRewards.Value);
			if (flat <= 0f) return __instance.m_swimSpeed;
			return __instance.m_swimSpeed + flat + PerkConfig.SwimmingSpeedFactor.Value * SkillCaps.BonusFactor(skillFactor, PerkConfig.SwimmingBonusesPastLevel100);
		}
	}

	[HarmonyPatch(typeof(Player))]
	public static class SwimmingReduceStaminaCostPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("OnSwimming")]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Swim Stamina cost reduction.", new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "UseStamina"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(ModifySwimCost));
			}
			return codeMatcher.Instructions();
		}

		public static float ModifySwimCost(float swimCost)
		{
			if (!Settings.Ready || !PerkConfig.EnableSwimming.Value || !PerkConfig.EnableSwimStaminaCostReduction.Value || Player.m_localPlayer == null)
			{
				return swimCost;
			}
			float skillFactor = Player.m_localPlayer.GetSkillFactor(Skills.SkillType.Swim);
			if (!PerkConfig.LinearRewards.Value && PerkConfig.SwimStaminaReductionLevel.Value > skillFactor * 100f)
			{
				return swimCost;
			}
			return (1f - Mathf.Clamp01(PerkConfig.SwimStaminaCostReductionFactor.Value * SkillCaps.BonusFactor(skillFactor, PerkConfig.SwimmingBonusesPastLevel100))) * swimCost;
		}
	}
}
