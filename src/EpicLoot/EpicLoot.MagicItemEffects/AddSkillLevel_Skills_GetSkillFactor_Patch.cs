using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Shards;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Skills), "GetSkillFactor")]
public static class AddSkillLevel_Skills_GetSkillFactor_Patch
{
	private static bool _inSkillsAsSkills;

	[UsedImplicitly]
	private static void Postfix(Skills __instance, Skills.SkillType skillType, ref float __result)
	{
		__result += (float)SkillIncrease(__instance.m_player, skillType) / 100f;
	}

	public static int SkillIncrease(Player player, Skills.SkillType skillType)
	{
		int num = 0;
		string text = null;
		switch (skillType)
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
			num += (int)player.GetTotalActiveMagicEffectValue(text);
		}
		if (Contains(IncreaseMeleeSkills.MeleeSkills, skillType))
		{
			num += (int)player.GetTotalActiveMagicEffectValue(MagicEffectType.IncreaseMeleeSkills);
		}
		if (Contains(IncreaseRangedSkills.RangedSkills, skillType))
		{
			num += (int)player.GetTotalActiveMagicEffectValue(MagicEffectType.IncreaseRangedSkills);
		}
		num += SkillsAsSkills(player, skillType, MagicEffectType.BlockAsDodgeAsBlock, BlockAsDodgeAsBlock.type, BlockAsDodgeAsBlock.asType);
		num += SkillsAsSkills(player, skillType, MagicEffectType.BlockAsWoodCuttingAndPickaxes, BlockAsWoodCuttingAndPickaxes.type, BlockAsWoodCuttingAndPickaxes.asType);
		if (skillType != Skills.SkillType.None && skillType != Skills.SkillType.All)
		{
			num += (int)player.GetTotalActiveMagicEffectValue(MagicEffectType.AddAllSkills);
		}
		return num + Interconnected.GetBonusLevels(player, skillType);
	}

	private static bool Contains(Skills.SkillType[] types, Skills.SkillType skillType)
	{
		for (int i = 0; i < types.Length; i++)
		{
			if (types[i] == skillType)
			{
				return true;
			}
		}
		return false;
	}

	private static int SkillsAsSkills(Player player, Skills.SkillType skillType, string effect, Skills.SkillType[] type, Skills.SkillType[] asType)
	{
		if (_inSkillsAsSkills || !Contains(type, skillType))
		{
			return 0;
		}
		int num = 0;
		_inSkillsAsSkills = true;
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(effect);
		try
		{
			for (int i = 0; i < asType.Length; i++)
			{
				if (asType[i] != skillType)
				{
					float skillFactor = player.m_skills.GetSkillFactor(asType[i]);
					num += (int)(skillFactor * totalActiveMagicEffectValue);
				}
			}
			return num;
		}
		finally
		{
			_inSkillsAsSkills = false;
		}
	}
}
