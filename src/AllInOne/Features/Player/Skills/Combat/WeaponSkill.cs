using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal class WeaponSkill
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	public static class ItemDisplay
	{
		public static void Postfix(ItemDrop.ItemData item, ref string __result)
		{
			if (!PerkConfig.EnableWeaponSkill.Value || Player.m_localPlayer == null)
			{
				return;
			}
			List<string> list = __result.Split(new char[1] { '\n' }).ToList();
			List<string> list2 = new List<string>(list);
			for (int i = 0; i < list.Count; i++)
			{
				if (!list[i].Contains("<color=yellow>"))
				{
					if (list[i].Contains("item_staminause"))
					{
						float skillFactor = Player.m_localPlayer.GetSkillFactor(item.m_shared.m_skillType);
						list2[i] = "$item_staminause: <color=orange>" + item.m_shared.m_attack.m_attackStamina + "</color> <color=yellow>(" + Mathf.RoundToInt(ModifyWeaponStaminaCostBySkillLevelInheritFactor(item.m_shared.m_attack.m_attackStamina, 0.33f, skillFactor)) + ")</color>";
					}
					else if (list[i].Contains("item_staminahold"))
					{
						float skillFactor2 = Player.m_localPlayer.GetSkillFactor(item.m_shared.m_skillType);
						float drawStaminaDrain = item.m_shared.m_attack.m_drawStaminaDrain;
						list2[i] = "$item_staminahold: <color=orange>" + drawStaminaDrain + "</color> <color=yellow>(" + Mathf.RoundToInt(drawStaminaDrain * (1f - BowDrawStaminaReduction(0.33f, skillFactor2))) + ")</color>/s";
					}
				}
			}
			__result = string.Join("\n", list2);
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData))]
	public static class ModifyStaimaDrainBows
	{
		[HarmonyTranspiler]
		[HarmonyPatch("GetDrawStaminaDrain")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch Stamina reduction for bows compatibility.", new CodeMatch(OpCodes.Dup), new CodeMatch(OpCodes.Ldc_R4)))
			{
				codeMatcher.Advance(2).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<float, ItemDrop.ItemData, float>>(ModifyStaminaDrainCostForBow));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Humanoid))]
	public static class ParryGivesBonusXP
	{
		[HarmonyTranspiler]
		[HarmonyPatch("BlockAttack")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch extra XP for Parry block.", new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Humanoid), "m_perfectBlockEffect"))))
			{
				codeMatcher.Advance(2).InsertAndAdvance(Transpilers.EmitDelegate<Action>(ExtraXPForParryBlock));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Attack))]
	public static class ModifyStaimaDrainWeapons
	{
		[HarmonyTranspiler]
		[HarmonyPatch("GetAttackStamina")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch stamina cost reduction modification, inherit modifier compatibility.", new CodeMatch(OpCodes.Ldloc_0), new CodeMatch(OpCodes.Ldloc_0), new CodeMatch(OpCodes.Ldc_R4), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Ldloc_1), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Sub), new CodeMatch(OpCodes.Stloc_0)))
			{
				codeMatcher.RemoveInstruction().Advance(2).InsertAndAdvance(new CodeInstruction(OpCodes.Ldloc_1), Transpilers.EmitDelegate<Func<float, float, float, float>>(ModifyWeaponStaminaCostBySkillLevelInheritFactor))
					.RemoveInstructions(4);
			}
			return codeMatcher.Instructions();
		}
	}

	private static class EquipSpeedHelper
	{
		public static float Apply(float duration, ItemDrop.ItemData item)
		{
			if (!Settings.Ready || !PerkConfig.EnableWeaponSkill.Value || Player.m_localPlayer == null) return duration;
			float factor = Player.m_localPlayer.GetSkillFactor(item.m_shared.m_skillType);
			if (!PerkConfig.LinearRewards.Value && factor * 100f < PerkConfig.WeaponSkillEquipRequiredLevel.Value) return duration;
			return duration / (1f + SkillCaps.BonusFactor(factor, PerkConfig.WeaponSkillBonusesPastLevel100) * PerkConfig.WeaponSkillEquipSpeedFactor.Value);
		}
	}

	[HarmonyPatch(typeof(Player), "QueueEquipAction")]
	public static class ModifyEquipSpeed_On
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo operand = AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_equipDuration");
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch equip speed.", new CodeMatch(OpCodes.Ldfld, operand)))
			{
				codeMatcher.Advance(1);
				codeMatcher.Insert(new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EquipSpeedHelper), "Apply")));
			}
			return codeMatcher.InstructionEnumeration();
		}
	}

	[HarmonyPatch(typeof(Player), "QueueUnequipAction")]
	public static class ModifyEquipSpeed_Off
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo operand = AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_equipDuration");
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch unequip speed.", new CodeMatch(OpCodes.Ldfld, operand)))
			{
				codeMatcher.Advance(1);
				codeMatcher.Insert(new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EquipSpeedHelper), "Apply")));
			}
			return codeMatcher.InstructionEnumeration();
		}
	}

	public static class ReloadPause
	{
		[HarmonyPatch]
		public static class PauseReloadOnMovement
		{
			private static IEnumerable<MethodBase> TargetMethods()
			{
				yield return AccessTools.DeclaredMethod(typeof(Player), "CheckRun");
				yield return AccessTools.DeclaredMethod(typeof(Player), "OnJump");
				yield return AccessTools.DeclaredMethod(typeof(Player), "UpdateDodge");
			}

			private static void Prefix(Player __instance, out Player.MinorActionData __state)
			{
				__state = null;
				if (PerkConfig.EnableWeaponSkill.Value && (PerkConfig.EnableCrossbowReloadPause.Value || PerkConfig.EnableMagicReloadPause.Value) && __instance == Player.m_localPlayer)
				{
					__state = FindReload(__instance);
				}
			}

			private static void Postfix(Player __instance, Player.MinorActionData __state)
			{
				if (__state != null && !(__state.m_time <= 0f) && !__instance.m_actionQueue.Contains(__state) && CanPause(__instance, __state.m_item))
				{
					PausedReloadWeapon = __state.m_item;
					PausedReloadProgress = __state.m_time;
					PausedReloadAt = Time.time;
				}
			}
		}

		[HarmonyPatch(typeof(Player), "UpdateWeaponLoading")]
		public static class KeepPauseWhileWaiting
		{
			private static void Postfix(Player __instance, ItemDrop.ItemData weapon)
			{
				if (PausedReloadWeapon != null && weapon == PausedReloadWeapon && __instance.m_weaponLoaded != weapon && FindReload(__instance) == null)
				{
					PausedReloadAt = Time.time;
				}
			}
		}

		[HarmonyPatch(typeof(Player), "QueueReloadAction")]
		public static class ResumePausedReload
		{
			private static void Postfix(Player __instance)
			{
				if (PausedReloadWeapon == null)
				{
					return;
				}
				Player.MinorActionData minorActionData = FindReload(__instance);
				if (minorActionData != null)
				{
					if (minorActionData.m_item == PausedReloadWeapon && minorActionData.m_time == 0f && Time.time - PausedReloadAt <= 1f)
					{
						minorActionData.m_time = PausedReloadProgress;
					}
					PausedReloadWeapon = null;
				}
			}
		}

		private const float PausedReloadTimeout = 1f;

		private static ItemDrop.ItemData PausedReloadWeapon;

		private static float PausedReloadProgress;

		private static float PausedReloadAt;

		private static Player.MinorActionData FindReload(Player player)
		{
			foreach (Player.MinorActionData item in player.m_actionQueue)
			{
				if (item.m_type == Player.MinorActionData.ActionType.Reload)
				{
					return item;
				}
			}
			return null;
		}

		private static bool CanPause(Player player, ItemDrop.ItemData weapon)
		{
			Skills.SkillType skillType = weapon.m_shared.m_skillType;
			if (skillType == Skills.SkillType.ElementalMagic || skillType == Skills.SkillType.BloodMagic)
			{
				if (PerkConfig.EnableMagicReloadPause.Value)
				{
					return player.GetSkillLevel(skillType) >= (float)PerkConfig.MagicReloadPauseLevel.Value;
				}
				return false;
			}
			if (PerkConfig.EnableCrossbowReloadPause.Value)
			{
				return player.GetSkillLevel(skillType) >= (float)PerkConfig.CrossbowReloadPauseLevel.Value;
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	public static class RangedDistanceXP
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch ranged distance XP.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Projectile), "m_raiseSkillAmount")), new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "RaiseSkill"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_2), Transpilers.EmitDelegate<Func<float, Projectile, Vector3, float>>(ScaleRangedXPByDistance));
			}
			return codeMatcher.Instructions();
		}

		private static float ScaleRangedXPByDistance(float xp, Projectile projectile, Vector3 hitPoint)
		{
			if (!PerkConfig.EnableWeaponSkill.Value || !(projectile.m_owner is Player player))
			{
				return xp;
			}
			if (projectile.m_skill == Skills.SkillType.Crossbows && PerkConfig.EnableCrossbowDistanceXP.Value)
			{
				float num = Vector3.Distance(player.transform.position, hitPoint);
				float num2 = DistanceXPBonus(num, 0f, PerkConfig.CrossbowDistanceXPMaxDistance.Value, PerkConfig.CrossbowDistanceXPMaxBonus.Value, 1f);
				Logger.LogDebug(string.Format("Crossbow hit at {0:0.0}m, XP bonus {1:0.00} ({2} -> {3})", new object[4]
				{
					num,
					num2,
					xp,
					xp * (1f + num2)
				}));
				return xp * (1f + num2);
			}
			if (projectile.m_skill == Skills.SkillType.Bows && PerkConfig.EnableBowDistanceXP.Value)
			{
				float num3 = Vector3.Distance(projectile.m_startPoint, hitPoint);
				float num4 = DistanceXPBonus(num3, PerkConfig.BowDistanceXPMinDistance.Value, PerkConfig.BowDistanceXPMaxDistance.Value, PerkConfig.BowDistanceXPMaxBonus.Value, PerkConfig.BowDistanceXPCurve.Value);
				Logger.LogDebug(string.Format("Bow hit at {0:0.0}m, XP bonus {1:0.00} ({2} -> {3})", new object[4]
				{
					num3,
					num4,
					xp,
					xp * (1f + num4)
				}));
				return xp * (1f + num4);
			}
			return xp;
		}

		private static float DistanceXPBonus(float distance, float minDistance, float maxDistance, float maxBonus, float curve)
		{
			float num = maxDistance - minDistance;
			float f = ((num > 0f) ? Mathf.Clamp01((distance - minDistance) / num) : ((distance >= maxDistance) ? 1f : 0f));
			return maxBonus * Mathf.Pow(f, Mathf.Max(curve, 1f));
		}
	}

	private static float ModifyStaminaDrainCostForBow(float reduce_factor, ItemDrop.ItemData item)
	{
		if (!PerkConfig.EnableWeaponSkill.Value || Player.m_localPlayer == null)
		{
			return reduce_factor;
		}
		float skillFactor = Player.m_localPlayer.GetSkillFactor(item.m_shared.m_skillType);
		if (skillFactor <= 0f)
		{
			return reduce_factor;
		}
		return BowDrawStaminaReduction(reduce_factor, skillFactor) / skillFactor;
	}

	private static float BowDrawStaminaReduction(float reduce_factor, float skillfactor)
	{
		float a = reduce_factor * skillfactor;
		float b = PerkConfig.WeaponSkillBowDrawStaminaCostReduction.Value * SkillCaps.BonusFactor(skillfactor, PerkConfig.WeaponSkillBonusesPastLevel100);
		return Mathf.Clamp01(Mathf.Max(a, b));
	}

	private static float ModifyWeaponStaminaCostBySkillLevelInheritFactor(float stam_cost, float reduce_factor, float skillfactor)
	{
		float num = stam_cost - stam_cost * reduce_factor * skillfactor;
		if (!PerkConfig.EnableWeaponSkill.Value)
		{
			return num;
		}
		float num2 = stam_cost * PerkConfig.WeaponSkillStaminaReduction.Value * SkillCaps.BonusFactor(skillfactor, PerkConfig.WeaponSkillBonusesPastLevel100);
		num2 *= 1f + reduce_factor;
		return Mathf.Max(0f, Mathf.Min(num, stam_cost - num2));
	}

	private static void ExtraXPForParryBlock()
	{
		if (PerkConfig.EnableWeaponSkill.Value && Player.m_localPlayer != null)
		{
			Player.m_localPlayer.RaiseSkill(Skills.SkillType.Blocking, PerkConfig.WeaponSkillParryBonus.Value);
		}
	}
}
