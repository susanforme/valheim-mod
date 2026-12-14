using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;

namespace ImpactfulSkills.patches;

public static class Running
{
	[HarmonyPatch(typeof(Character))]
	public static class RunningSpeedPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("UpdateWalking")]
		[HarmonyPriority(800)]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Run skill movement increase.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), "m_runSpeed"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Character, float>>(RunSpeedBonus), new CodeInstruction(OpCodes.Add));
			}
			return codeMatcher.Instructions();
		}

		public static float RunSpeedBonus(Character __instance)
		{
			if (ValConfig.EnableRun.Value && Player.m_localPlayer != null && __instance == Player.m_localPlayer)
			{
				float bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Run, ValConfig.RunBonusesPastLevel100);
				return ValConfig.RunSpeedFactor.Value * (bonusSkillFactor * 100f);
			}
			return 0f;
		}
	}
}
