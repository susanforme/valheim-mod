using System.Collections.Generic;

namespace HypnoCode.ItemKit;

public sealed class SE_DataEffect : SE_Stats
{
	public readonly List<KeyValuePair<Skills.SkillType, float>> ExtraSkills = new List<KeyValuePair<Skills.SkillType, float>>();

	public override void ModifySkillLevel(Skills.SkillType skill, ref float value)
	{
		base.ModifySkillLevel(skill, ref value);
		foreach (KeyValuePair<Skills.SkillType, float> extraSkill in ExtraSkills)
		{
			if (extraSkill.Key == skill || extraSkill.Key == Skills.SkillType.All)
			{
				value += extraSkill.Value;
			}
		}
	}

	public override string GetTooltipString()
	{
		string text = base.GetTooltipString();
		foreach (KeyValuePair<Skills.SkillType, float> extraSkill in ExtraSkills)
		{
			text = text + Localization.instance.Localize("$skill_" + extraSkill.Key.ToString().ToLower()) + " <color=orange>" + extraSkill.Value.ToString("+0;-0") + "</color>\n";
		}
		return text;
	}
}
