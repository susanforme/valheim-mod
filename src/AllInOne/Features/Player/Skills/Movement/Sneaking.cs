using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Sneaking
{
	public static class SneakingReducedNoisePatch
	{
		[HarmonyPatch(typeof(Character), "AddNoise")]
		public static class AddNoisePatch
		{
			public static void Prefix(Character __instance, ref float range)
			{
				if (Settings.Ready && PerkConfig.EnableStealth.Value && Player.m_localPlayer != null && __instance == Player.m_localPlayer)
				{
					float skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Sneak);
					if (!((double)skillLevel < (double)PerkConfig.SneakNoiseReductionLevel.Value))
					{
						float num = Mathf.Max(0f, (float)((100.0 - (double)(PerkConfig.SneakNoiseReductionFactor.Value * SkillCaps.BonusLevel(skillLevel, PerkConfig.SneakBonusesPastLevel100))) / 100.0)) * range;
						range = num;
					}
				}
			}
		}
	}

	public static class SneakingBackstabBonusDmg
	{
		[HarmonyPatch(typeof(Attack))]
		public static class AddMeleeBonusBackstab
		{
			[HarmonyTranspiler]
			[HarmonyPatch("DoMeleeAttack")]
			public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			{
				CodeMatcher codeMatcher = new CodeMatcher(instructions);
				if (codeMatcher.TryMatchStartForward("Unable to patch Melee Backstab.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_backstabBonus"))))
				{
					codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<float, Attack, float>>(ModifyBackstab));
				}
				return codeMatcher.Instructions();
			}
		}

		[HarmonyPatch(typeof(Attack))]
		public static class AddRangedBonusBackstab
		{
			[HarmonyTranspiler]
			[HarmonyPatch("FireProjectileBurst")]
			public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			{
				CodeMatcher codeMatcher = new CodeMatcher(instructions);
				if (codeMatcher.TryMatchStartForward("Unable to patch Ranged Backstab.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_backstabBonus"))))
				{
					codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<float, Attack, float>>(ModifyBackstab));
				}
				return codeMatcher.Instructions();
			}
		}

		public static float ModifyBackstab(float backstab_base, Attack attack_instance)
		{
			if (!Settings.Ready || !PerkConfig.EnableSneakBonusDamage.Value || !attack_instance.m_character.IsPlayer() || (double)PerkConfig.SneakBackstabBonusLevel.Value > (double)attack_instance.m_character.GetSkillLevel(Skills.SkillType.Sneak))
			{
				return backstab_base;
			}
			float bonusSkillFactor = attack_instance.m_character.GetBonusSkillFactor(Skills.SkillType.Sneak, PerkConfig.SneakBonusesPastLevel100);
			float num = backstab_base * (PerkConfig.SneakBackstabBonusFactor.Value * bonusSkillFactor);
			float num2 = backstab_base + num;
			Logger.LogDebug(string.Format($"Adding bonus backstab {num} = total ({num2})", Array.Empty<object>()));
			return num2;
		}
	}
}
