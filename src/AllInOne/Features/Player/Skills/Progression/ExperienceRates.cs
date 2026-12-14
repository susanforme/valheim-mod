using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace AllInOne.SkillFeatures;

internal static class ExperienceRates
{
	private static readonly Dictionary<Skills.SkillType, ConfigEntry<float>> Rates = new();
	private static readonly Dictionary<string, Skills.SkillType> UsedConfigKeys = new(StringComparer.OrdinalIgnoreCase);

	internal static float Rate(Skills.SkillType type) =>
		Rates.TryGetValue(NormalizeSkillType(type), out var value) ? value.Value : 1f;

	internal static void SetupSkillRateConfigs()
	{
		Rates.Clear();
		UsedConfigKeys.Clear();
		foreach (Skills.SkillType skill in Enum.GetValues(typeof(Skills.SkillType)))
			Register(skill, skill.ToString());
	}

	// Freeze the key set at startup. Runtime discovery on just one peer would
	// make full ServerSync snapshots differ by language and skill usage.
	internal static void RegisterIntegratedSkills()
	{
		foreach (var pair in SkillRegistry.Registered)
			Register(pair.Key, pair.Value.InternalKey);
	}

	private static void Register(Skills.SkillType skill, string name)
	{
		skill = NormalizeSkillType(skill);
		if (skill == Skills.SkillType.None || skill == Skills.SkillType.All ||
			skill == Forging.ForgingSkill || Rates.ContainsKey(skill)) return;
		Rates[skill] = PerkConfig.BindServerConfig("SkillRates", UniqueConfigKey(skill, name),
			1f, string.Empty, advanced: false, 0f, 50f);
	}

	private static string UniqueConfigKey(Skills.SkillType skill, string skill_name)
	{
		string text = skill_name + "SkillGainRate";
		if (UsedConfigKeys.TryGetValue(text, out var value) && value != skill)
		{
			text = string.Format("{0}_{1}{2}", skill_name, (int)skill, "SkillGainRate");
			Logger.LogInfo($"More than one skill is named '{skill_name}', using '{text}' for the one with id {(int)skill}.");
		}
		UsedConfigKeys[text] = skill;
		return text;
	}

	internal static bool TryResolveSkill(string name, out Skills.SkillType skill)
	{
		if (SkillRegistry.TryResolveSkillIdentifier(name, out skill))
			return skill != Skills.SkillType.None && skill != Skills.SkillType.All;
		if (string.IsNullOrWhiteSpace(name)) return false;
		skill = NormalizeSkillType((Skills.SkillType)name.Trim().GetStableHashCode());
		return Rates.ContainsKey(skill);
	}

	private static Skills.SkillType NormalizeSkillType(Skills.SkillType skill)
	{
		if (skill >= Skills.SkillType.None || skill == (Skills.SkillType)(-2147483648))
		{
			return skill;
		}
		return (Skills.SkillType)Math.Abs((int)skill);
	}
}
