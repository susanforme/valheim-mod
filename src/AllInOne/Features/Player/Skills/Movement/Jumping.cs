using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Jumping
{
	private static float Progress(Character character, float legacyThreshold) =>
		RewardCurve.Jump(character.GetSkillFactor(Skills.SkillType.Jump), PerkConfig.LinearRewards.Value,
			PerkConfig.JumpFullRewardLevel.Value, legacyThreshold, PerkConfig.JumpBonusesPastLevel100.Value);

	[HarmonyPatch(typeof(Character))]
	public static class JumpForcePatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("Jump")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch jump force modification.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), "m_jumpForce"))))
			{
				codeMatcher.RemoveInstruction().InsertAndAdvance(Transpilers.EmitDelegate<Func<Character, float>>(ModifyJumpForceBySkill));
			}
			return codeMatcher.Instructions();
		}

		private static float ModifyJumpForceBySkill(Character character)
		{
			if (!Settings.Ready || !PerkConfig.EnableJump.Value || Player.m_localPlayer == null || character != Player.m_localPlayer)
			{
				return character.m_jumpForce;
			}
			float progress = Progress(character, PerkConfig.JumpHeightRequiredLevel.Value);
			float multiplier = RewardCurve.JumpSpeedMultiplier(progress, PerkConfig.JumpHeightFactor.Value, PerkConfig.LinearRewards.Value);
			return character.m_jumpForce * multiplier;
		}
	}

	[HarmonyPatch(typeof(Character))]
	public static class FallDamagePatch
	{
		internal static float MinFallDamageHeight = 4f;

		[HarmonyTranspiler]
		[HarmonyPatch("UpdateGroundContact")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch min damage height increase.", new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "IsPlayer"))) && codeMatcher.Advance(2).TryMatchStartForward("Unable to patch min damage height increase.", new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "IsPlayer"))) && codeMatcher.TryMatchEndForward("Unable to patch min damage height increase.", new CodeMatch(OpCodes.Ldc_R4)))
			{
				codeMatcher.RemoveInstruction().InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Character, float>>(ModifyMinFallHeightForDamageBySkill));
			}
			codeMatcher.Start();
			if (codeMatcher.TryMatchStartForward("Unable to patch Fall damage reduction.", new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(SEMan), "ModifyFallDamage"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldloc_2), new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<float, Character, float>>(ModifyFallDamageBySkill), new CodeInstruction(OpCodes.Stloc_2));
			}
			return codeMatcher.Instructions();
		}

		private static float ModifyFallDamageBySkill(float falldmg, Character chara)
		{
			if (!Settings.Ready || !PerkConfig.EnableJump.Value || !PerkConfig.EnableFallDamageReduction.Value || chara != Player.m_localPlayer)
			{
				return falldmg;
			}
			float progress = Progress(chara, PerkConfig.FallDamageReductionRequiredLevel.Value);
			return falldmg * (1f - Mathf.Clamp01(PerkConfig.FallDamageReductionFactor.Value * progress));
		}

		private static float ModifyMinFallHeightForDamageBySkill(Character character)
		{
			if (!Settings.Ready || !PerkConfig.EnableJump.Value || !PerkConfig.EnableFallDamageHeightBonus.Value || character != Player.m_localPlayer)
			{
				return MinFallDamageHeight;
			}
			float progress = Progress(character, PerkConfig.FallDamageHeightRequiredLevel.Value);
			return MinFallDamageHeight + PerkConfig.FallDamageHeightBonus.Value * progress;
		}
	}
}
