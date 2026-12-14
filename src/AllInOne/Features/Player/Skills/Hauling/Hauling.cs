using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal class Hauling
{
	[HarmonyPatch(typeof(Player))]
	private static class PlayerCarryWeightPatch
	{
		[HarmonyPatch("GetMaxCarryWeight")]
		private static void Postfix(Player __instance, ref float __result)
		{
			if (Settings.Ready && SkillServices.Settings.Hauling.Fallback && SkillRegistry.IsSkillEnabled(HaulingSkill) && PerkConfig.EnableCarryWeightBonus.Value)
			{
				__result += __instance.GetBonusSkillFactor(HaulingSkill, PerkConfig.HaulingBonusesPastLevel100) * PerkConfig.HaulingMaxWeightBonus.Value;
			}
		}
	}

	[HarmonyPatch(typeof(Vagon))]
	private static class VagonMassPatch
	{
		[HarmonyPatch("SetMass")]
		private static void Prefix(Vagon __instance, ref float mass)
		{
			if (Settings.Ready && SkillServices.Settings.Hauling.Perks && SkillRegistry.IsSkillEnabled(HaulingSkill) &&
				PerkConfig.EnableHaulingCartMassReduction.Value && Player.m_localPlayer && __instance.IsAttached(Player.m_localPlayer))
			{
				mass *= 1f - Mathf.Clamp01(Player.m_localPlayer.GetBonusSkillFactor(HaulingSkill, PerkConfig.HaulingBonusesPastLevel100) * PerkConfig.HaulingCartMassReduction.Value);
			}
		}
	}

	public static Skills.SkillType HaulingSkill;

	public static void SetupHaulingSkill()
	{
		HaulingSkill = (Skills.SkillType)SkillPairs.Hauling;
		SkillServices.Settings.HookCustomSkillEnablement(PerkConfig.EnableHauling, SkillPairs.Hauling);
	}
}
