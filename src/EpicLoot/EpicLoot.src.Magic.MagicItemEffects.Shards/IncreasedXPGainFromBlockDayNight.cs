using EpicLoot.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Shards;

public static class IncreasedXPGainFromBlockDayNight
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	public class DayNightBlockXP_Patch
	{
		[HarmonyPrefix]
		public static void GainDayNightXPOnBlock(Skills.SkillType skillType, ref float factor)
		{
			if (!SkillXpGrant.InProgress)
			{
				if (skillType == Skills.SkillType.Blocking && EnvMan.IsDay())
				{
					float num = 1f + Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DayBlocker, 0.01f);
					factor *= num;
				}
				if (skillType == Skills.SkillType.Blocking && EnvMan.IsNight())
				{
					float num2 = 1f + Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.NightBlocker, 0.01f);
					factor *= num2;
				}
			}
		}
	}
}
