using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills.patches;

internal class Hauling
{
	[HarmonyPatch(typeof(Player))]
	private static class PlayerCarryWeightPatch
	{
		[HarmonyPatch("GetMaxCarryWeight")]
		private static void Postfix(Player __instance, ref float __result)
		{
			if (ValConfig.EnableHauling.Value && ValConfig.EnableCarryWeightBonus.Value)
			{
				__result += __instance.GetBonusSkillFactor(HaulingSkill, ValConfig.HaulingBonusesPastLevel100) * ValConfig.HaulingMaxWeightBonus.Value;
			}
		}
	}

	[HarmonyPatch(typeof(Vagon))]
	private static class VagonMassPatch
	{
		[HarmonyPatch("SetMass")]
		private static void Prefix(ref float mass)
		{
			if (ValConfig.EnableHauling.Value && ValConfig.EnableHaulingCartMassReduction.Value && !(Player.m_localPlayer == null))
			{
				mass *= 1f - Mathf.Clamp01(Player.m_localPlayer.GetBonusSkillFactor(HaulingSkill, ValConfig.HaulingBonusesPastLevel100) * ValConfig.HaulingCartMassReduction.Value);
			}
		}
	}

	public static Skills.SkillType HaulingSkill;

	public static void SetupHaulingSkill()
	{
		SkillConfig skillConfig = new SkillConfig();
		skillConfig.Name = "$skill_Hauling";
		skillConfig.Description = "$skill_Hauling_description";
		skillConfig.Icon = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/hauling.png");
		skillConfig.Identifier = "midnightsfx.hauling";
		skillConfig.IncreaseStep = 0.1f;
		HaulingSkill = SkillManager.Instance.AddSkill(skillConfig);
		ConsoleSkillNames.Register(skillConfig);
	}
}
