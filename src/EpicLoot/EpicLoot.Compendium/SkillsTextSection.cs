using System;
using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Shards;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class SkillsTextSection
{
	private static readonly string[] XpExtras = new string[3]
	{
		MagicEffectType.Inspiration,
		MagicEffectType.IncreaseHarvestXPGain,
		MagicEffectType.IncreaseXPGainFromMovementPenalty
	};

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || localPlayer.m_skills == null)
		{
			return;
		}
		instance.MagicPagesTextArea.Add("");
		instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_skills</size>");
		MagicTextTable magicTextTable = CompendiumFormat.AddStatTable(instance, "$mod_epicloot_skills_col_skill");
		foreach (Skills.SkillDef skill2 in localPlayer.m_skills.m_skills)
		{
			Skills.SkillType skill = skill2.m_skill;
			if (skill == Skills.SkillType.None || skill == Skills.SkillType.All)
			{
				continue;
			}
			float num = (localPlayer.m_skills.m_skillData.TryGetValue(skill, out var value) ? value.m_level : 0f);
			int num2 = AddSkillLevel_Skills_GetSkillFactor_Patch.SkillIncrease(localPlayer, skill);
			if (num <= 0f && num2 == 0)
			{
				continue;
			}
			List<string> list = new List<string>();
			foreach (string item in EffectsFor(skill))
			{
				list.AddRange(StatSourceLines.GetMagicSources(localPlayer, item));
			}
			CompendiumFormat.AddRow(magicTextTable, "$skill_" + skill.ToString().ToLower(), Whole(num), num2, Whole(num + (float)num2), list, (float x) => CompendiumFormat.Signed(x));
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.QuickLearner, 0.01f);
		List<string> list2 = new List<string>(StatSourceLines.GetMagicSources(localPlayer, MagicEffectType.QuickLearner));
		string[] xpExtras = XpExtras;
		foreach (string effectType in xpExtras)
		{
			list2.AddRange(StatSourceLines.GetMagicSources(localPlayer, effectType));
		}
		if (list2.Count > 0)
		{
			CompendiumFormat.AddRow(magicTextTable, "$mod_epicloot_skills_xpgain", CompendiumFormat.Percent(1f), totalActiveMagicEffectValue, CompendiumFormat.Percent(1f + totalActiveMagicEffectValue), list2, CompendiumFormat.SignedPercent);
		}
		magicTextTable.Finish();
	}

	private static IEnumerable<string> EffectsFor(Skills.SkillType type)
	{
		string text = null;
		switch (type)
		{
		case Skills.SkillType.Swords:
			text = MagicEffectType.AddSwordsSkill;
			break;
		case Skills.SkillType.Knives:
			text = MagicEffectType.AddKnivesSkill;
			break;
		case Skills.SkillType.Clubs:
			text = MagicEffectType.AddClubsSkill;
			break;
		case Skills.SkillType.Polearms:
			text = MagicEffectType.AddPolearmsSkill;
			break;
		case Skills.SkillType.Spears:
			text = MagicEffectType.AddSpearsSkill;
			break;
		case Skills.SkillType.Blocking:
			text = MagicEffectType.AddBlockingSkill;
			break;
		case Skills.SkillType.Axes:
		case Skills.SkillType.WoodCutting:
			text = MagicEffectType.AddAxesSkill;
			break;
		case Skills.SkillType.Bows:
			text = MagicEffectType.AddBowsSkill;
			break;
		case Skills.SkillType.Crossbows:
			text = MagicEffectType.AddCrossbowsSkill;
			break;
		case Skills.SkillType.Unarmed:
			text = MagicEffectType.AddUnarmedSkill;
			break;
		case Skills.SkillType.Pickaxes:
			text = MagicEffectType.AddPickaxesSkill;
			break;
		case Skills.SkillType.Fishing:
			text = MagicEffectType.AddFishingSkill;
			break;
		case Skills.SkillType.ElementalMagic:
			text = MagicEffectType.AddElementalMagicSkill;
			break;
		case Skills.SkillType.BloodMagic:
			text = MagicEffectType.AddBloodMagicSkill;
			break;
		case Skills.SkillType.Jump:
		case Skills.SkillType.Sneak:
		case Skills.SkillType.Run:
		case Skills.SkillType.Swim:
			text = MagicEffectType.AddMovementSkills;
			break;
		case Skills.SkillType.Cooking:
		case Skills.SkillType.Crafting:
			text = MagicEffectType.AddCrafterSkills;
			break;
		}
		if (text != null)
		{
			yield return text;
		}
		if (Array.IndexOf(IncreaseMeleeSkills.MeleeSkills, type) >= 0)
		{
			yield return MagicEffectType.IncreaseMeleeSkills;
		}
		if (Array.IndexOf(IncreaseRangedSkills.RangedSkills, type) >= 0)
		{
			yield return MagicEffectType.IncreaseRangedSkills;
		}
		if (Array.IndexOf(BlockAsDodgeAsBlock.type, type) >= 0)
		{
			yield return MagicEffectType.BlockAsDodgeAsBlock;
		}
		if (Array.IndexOf(BlockAsWoodCuttingAndPickaxes.type, type) >= 0)
		{
			yield return MagicEffectType.BlockAsWoodCuttingAndPickaxes;
		}
		yield return MagicEffectType.AddAllSkills;
		yield return MagicEffectType.Interconnected;
	}

	private static string Whole(float value)
	{
		return Mathf.FloorToInt(value).ToString();
	}
}
