using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class Sneaking
{
	[HarmonyPatch(typeof(Character))]
	public static class SneakSpeedPatch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("UpdateWalking")]
		[HarmonyPriority(800)]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Sneak skill movement increase.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), "m_crouchSpeed"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Character, float>>(SneakSpeedBonus), new CodeInstruction(OpCodes.Add));
				return codeMatcher.Instructions();
			}
			Logger.LogDebug("Crouch speed already patched by another mod, using compatibility anchor.");
			codeMatcher.Start();
			if (codeMatcher.TryMatchStartForward("Unable to patch Sneak skill movement increase for mod compatibility.", new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "IsEncumbered")), new CodeMatch(OpCodes.Brfalse), new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Call)))
			{
				codeMatcher.Advance(4).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Character, float>>(SneakSpeedBonus), new CodeInstruction(OpCodes.Add));
			}
			return codeMatcher.Instructions();
		}

		public static float SneakSpeedBonus(Character __instance)
		{
			if (!ValConfig.EnableStealth.Value || __instance.IsEncumbered())
			{
				return 0f;
			}
			float bonusSkillFactor = __instance.GetBonusSkillFactor(Skills.SkillType.Sneak, ValConfig.SneakBonusesPastLevel100);
			return ValConfig.SneakSpeedFactor.Value * (bonusSkillFactor * 100f);
		}
	}

	public static class SneakingReducedNoisePatch
	{
		[HarmonyPatch(typeof(Character), "AddNoise")]
		public static class AddNoisePatch
		{
			public static void Prefix(Character __instance, ref float range)
			{
				if (ValConfig.EnableStealth.Value && Player.m_localPlayer != null && __instance == Player.m_localPlayer)
				{
					float skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Sneak);
					if (!((double)skillLevel < (double)ValConfig.SneakNoiseReductionLevel.Value))
					{
						float num = Mathf.Max(0f, (float)((100.0 - (double)(ValConfig.SneakNoiseReductionFactor.Value * SkillCaps.BonusLevel(skillLevel, ValConfig.SneakBonusesPastLevel100))) / 100.0)) * range;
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
			if (!ValConfig.EnableSneakBonusDamage.Value || !attack_instance.m_character.IsPlayer() || (double)ValConfig.SneakBackstabBonusLevel.Value > (double)attack_instance.m_character.GetSkillLevel(Skills.SkillType.Sneak))
			{
				return backstab_base;
			}
			float bonusSkillFactor = attack_instance.m_character.GetBonusSkillFactor(Skills.SkillType.Sneak, ValConfig.SneakBonusesPastLevel100);
			float num = backstab_base * (ValConfig.SneakBackstabBonusFactor.Value * bonusSkillFactor);
			float num2 = backstab_base + num;
			Logger.LogDebug(string.Format($"Adding bonus backstab {num} = total ({num2})", Array.Empty<object>()));
			return num2;
		}
	}
}
