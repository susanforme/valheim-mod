using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

[HarmonyPatch]
public static class ElementalMagic
{
	[HarmonyPostfix]
	[HarmonyBefore(new string[] { "blacks7ar.BowPlugin", "Searica.Valheim.ProjectileTweaks" })]
	[HarmonyPriority(700)]
	[HarmonyPatch(typeof(Attack), "Start")]
	internal static void AttackStartPostfix(Attack __instance, bool __result)
	{
		if (__result && Settings.Ready && PerkConfig.EnableElementalMagic.Value && PerkConfig.EnableElementalMagicSpreadReduction.Value &&
			IsLocalPlayerElementalAttack(__instance) && (PerkConfig.LinearRewards.Value ||
				Player.m_localPlayer.GetSkillLevel(Skills.SkillType.ElementalMagic) >= PerkConfig.ElementalMagicSpreadReductionLevel.Value))
		{
			SetSpread(__instance, ComputeSpreadMultiplier());
		}
	}

	private static bool IsLocalPlayerElementalAttack(Attack attack)
	{
		if (attack == null || !attack.m_character || attack.m_character != Player.m_localPlayer)
		{
			return false;
		}
		if (attack.m_weapon != null)
		{
			return attack.m_weapon.m_shared.m_skillType == Skills.SkillType.ElementalMagic;
		}
		return false;
	}

	private static void SetSpread(Attack attack, float multiplier)
	{
		attack.m_projectileAccuracy *= multiplier;
		attack.m_projectileAccuracyMin *= multiplier;
	}

	private static float ComputeSpreadMultiplier()
	{
		return Mathf.Clamp01(1f - PerkConfig.ElementalMagicProjectileSpreadReduction.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.ElementalMagic, PerkConfig.WeaponSkillBonusesPastLevel100));
	}
}
