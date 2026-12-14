using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Jumping
{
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
			float skillFactor = character.GetSkillFactor(Skills.SkillType.Jump);
			float num = skillFactor * 100f;
			if (PerkConfig.JumpHeightRequiredLevel.Value > num)
			{
				return character.m_jumpForce;
			}
			float num2 = PerkConfig.JumpHeightFactor.Value / 100f;
			float num3 = 1f + (num2 - 1f) * SkillCaps.BonusFactor(skillFactor, PerkConfig.JumpBonusesPastLevel100);
			float num4 = character.m_jumpForce * num3;
			Logger.LogDebug(string.Format("Jump force modified: {0} -> {1} (skill: {2}, multiplier: {3})", new object[4] { character.m_jumpForce, num4, num, num3 }));
			return num4;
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
			float skillFactor = chara.GetSkillFactor(Skills.SkillType.Jump);
			float num = skillFactor * 100f;
			if (PerkConfig.FallDamageReductionRequiredLevel.Value > num)
			{
				return falldmg;
			}
			float num2 = 1f - Mathf.Clamp01(PerkConfig.FallDamageReductionFactor.Value * SkillCaps.BonusFactor(skillFactor, PerkConfig.JumpBonusesPastLevel100));
			float num3 = falldmg * num2;
			Logger.LogDebug($"Fall damage reduced: {falldmg} -> {num3} (reduction: {num2})");
			return num3;
		}

		private static float ModifyMinFallHeightForDamageBySkill(Character character)
		{
			if (!Settings.Ready || !PerkConfig.EnableJump.Value || !PerkConfig.EnableFallDamageHeightBonus.Value || character != Player.m_localPlayer)
			{
				return MinFallDamageHeight;
			}
			float skillFactor = character.GetSkillFactor(Skills.SkillType.Jump);
			float num = skillFactor * 100f;
			if (PerkConfig.FallDamageHeightRequiredLevel.Value > num)
			{
				return MinFallDamageHeight;
			}
			return MinFallDamageHeight + PerkConfig.FallDamageHeightBonus.Value * SkillCaps.BonusFactor(skillFactor, PerkConfig.JumpBonusesPastLevel100);
		}
	}
}
