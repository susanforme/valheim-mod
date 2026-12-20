using EpicLoot.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Skills), "RaiseSkill")]
public class QuickLearner_Skills_RaiseSkill_Patch
{
	[UsedImplicitly]
	private static void Prefix(Skills __instance, ref float factor)
	{
		if (!SkillXpGrant.InProgress)
		{
			float num = 1f + __instance.m_player.GetTotalActiveMagicEffectValue(MagicEffectType.QuickLearner, 0.01f);
			factor *= num;
		}
	}
}
