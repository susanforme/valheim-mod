using EpicLoot.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class IncreaseHarvestXPGain
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class RaiseSkill_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Skills __instance, Skills.SkillType skillType, ref float factor)
		{
			if (!SkillXpGrant.InProgress && (skillType == Skills.SkillType.WoodCutting || skillType == Skills.SkillType.Pickaxes))
			{
				float totalActiveMagicEffectValue = __instance.m_player.GetTotalActiveMagicEffectValue(MagicEffectType.IncreaseHarvestXPGain, 0.01f);
				factor *= 1f + totalActiveMagicEffectValue;
			}
		}
	}
}
