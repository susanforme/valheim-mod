using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;

namespace ImpactfulSkills.patches;

public static class BloodMagic
{
	[HarmonyPatch(typeof(SE_Shield), "OnDamaged")]
	public static class BloodMagicShieldXPPatch
	{
		private static void Prefix(HitData hit, Character attacker, SE_Shield __instance)
		{
			if (ValConfig.EnableBloodMagic.Value && !(Player.m_localPlayer == null) && (friendly_factions.Contains(__instance.m_character.m_faction) || __instance.m_character.m_tamed))
			{
				shield_damage += hit.GetTotalDamage();
				if (shield_damage > ValConfig.BloodMagicXPForShieldDamageRatio.Value)
				{
					float value = shield_damage / ValConfig.BloodMagicXPForShieldDamageRatio.Value;
					shield_damage = 0f;
					Logger.LogDebug("BloodMagic adding XP from shield damage: " + value);
					Player.m_localPlayer.RaiseSkill(Skills.SkillType.BloodMagic, value);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character))]
	public static class ShieldOfProtectionResetDamageOnRefresh
	{
		private static readonly MethodInfo StatusEffectResetTimeInfo = AccessTools.Method(typeof(StatusEffect), "ResetTime");

		[HarmonyTranspiler]
		[HarmonyPatch("RPC_Damage")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			CodeMatch[] matches = new CodeMatch[1]
			{
				new CodeMatch(OpCodes.Callvirt, StatusEffectResetTimeInfo)
			};
			if (codeMatcher.TryMatchStartForward("Unable to patch blood magic shield reset in RPC_Damage.", matches))
			{
				codeMatcher.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_2), Transpilers.EmitDelegate<Func<StatusEffect, HitData, StatusEffect>>(ResetShieldHealth));
			}
			return codeMatcher.Instructions();
		}

		private static StatusEffect ResetShieldHealth(StatusEffect statusEffect, HitData hit)
		{
			if (!ValConfig.EnableBloodMagic.Value || !ValConfig.EnableBloodMagicShieldReset.Value || statusEffect.m_name != "$se_shield")
			{
				return statusEffect;
			}
			if (hit.m_skillLevel < (float)ValConfig.BloodMagicShieldResetLevel.Value)
			{
				return statusEffect;
			}
			if (statusEffect is SE_Shield sE_Shield)
			{
				sE_Shield.m_damage = 0f;
			}
			return statusEffect;
		}
	}

	private static float shield_damage = 0f;

	private static List<Character.Faction> friendly_factions = new List<Character.Faction>
	{
		Character.Faction.Players,
		Character.Faction.PlayerSpawned
	};
}
