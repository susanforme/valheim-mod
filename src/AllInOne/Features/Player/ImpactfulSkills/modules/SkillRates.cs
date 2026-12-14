using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using ImpactfulSkills.patches;
using Jotunn.Configs;
using Jotunn.Managers;

namespace ImpactfulSkills.modules;

internal static class SkillRates
{
	public class SkillRateConfig
	{
		public string SkillName { get; set; }

		public string DisplayName { get; set; }

		public ConfigEntry<float> ConfigEntry { get; set; }
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	public static class PatchSkillIncreaseHigherGainsForLowerSkills
	{
		[HarmonyPrefix]
		[HarmonyPriority(500)]
		private static void Prefix(Skills.SkillType skillType, ref float factor)
		{
			if (!AllInOne.Settings.Ready) return;
			Skills.SkillType skillType2 = NormalizeSkillType(skillType);
			if (!SkillRateConfigs.TryGetValue(skillType2, out var value)) return;
			factor *= value.ConfigEntry.Value;
		}
	}

	private static Dictionary<Skills.SkillType, SkillRateConfig> SkillRateConfigs = new Dictionary<Skills.SkillType, SkillRateConfig>();

	private static Dictionary<Skills.SkillType, string> DiscoveredSkillNames = new Dictionary<Skills.SkillType, string>();

	private static Dictionary<string, Skills.SkillType> UsedConfigKeys = new Dictionary<string, Skills.SkillType>(StringComparer.OrdinalIgnoreCase);

	private static HashSet<Skills.SkillType> SkipSkills = new HashSet<Skills.SkillType>();

	internal static void SetupSkillRateConfigs()
	{
		int num = 0;
		foreach (Skills.SkillType value in Enum.GetValues(typeof(Skills.SkillType)))
		{
			if (EnsureSkillRateConfig(value))
			{
				num++;
			}
		}
	}

	// Freeze the key set at startup. Runtime discovery on just one peer would
	// make full ServerSync snapshots differ by language and skill usage.
	internal static void RegisterIntegratedSkills()
	{
		foreach (var pair in BalrondExtraSkills.BalrondSkillSystem.Registered)
		{
			DiscoveredSkillNames[pair.Key] = pair.Value.InternalKey;
			EnsureSkillRateConfig(pair.Key);
		}
	}

	private static bool EnsureSkillRateConfig(Skills.SkillType skill)
	{
		skill = NormalizeSkillType(skill);
		if (SkillRateConfigs.ContainsKey(skill) || SkipSkills.Contains(skill))
		{
			return false;
		}
		if (skill == Skills.SkillType.None || skill == Skills.SkillType.All || skill == Voyaging.VoyagingSkill || skill == Hauling.HaulingSkill || skill == AnimalWhisper.AnimalHandling || skill == Forging.ForgingSkill)
		{
			SkipSkills.Add(skill);
			return false;
		}
		string text = ResolveConfigName(skill);
		string text2 = text;
		try
		{
			ConfigEntry<float> configEntry = ValConfig.BindServerConfig("SkillRates", UniqueConfigKey(skill, text), 1f, string.Empty, advanced: false, 0f, 50f);
			SkillRateConfigs[skill] = new SkillRateConfig
			{
				SkillName = text,
				DisplayName = text2,
				ConfigEntry = configEntry
			};
			return true;
		}
		catch (Exception ex)
		{
			Logger.LogWarning($"Could not create a skill gain rate setting for '{text}' ({(int)skill}): {ex.Message}");
			SkipSkills.Add(skill);
			return false;
		}
	}

	private static string ResolveConfigName(Skills.SkillType skill)
	{
		if (DiscoveredSkillNames.TryGetValue(skill, out var value))
		{
			return Sanitize(value);
		}
		if (Enum.IsDefined(typeof(Skills.SkillType), skill))
		{
			return skill.ToString();
		}
		string text = LocalizedSkillName(skill);
		if (text != null)
		{
			return Sanitize(text);
		}
		int num = (int)skill;
		return num.ToString();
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

	private static string LocalizedSkillName(Skills.SkillType skill)
	{
		if (Localization.instance == null)
		{
			return null;
		}
		string text = Localization.instance.Localize("$skill_" + skill.ToString().ToLower());
		if (string.IsNullOrEmpty(text) || text.StartsWith("["))
		{
			return null;
		}
		return text;
	}

	private static string Sanitize(string skill_name)
	{
		StringBuilder stringBuilder = new StringBuilder(skill_name.Length);
		foreach (char c in skill_name)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '-')
			{
				stringBuilder.Append(c);
			}
		}
		if (stringBuilder.Length <= 0)
		{
			return Math.Abs(skill_name.GetStableHashCode()).ToString();
		}
		return stringBuilder.ToString();
	}

	internal static Skills.SkillType NameToSkillType(string skill_name)
	{
		return NormalizeSkillType((Skills.SkillType)skill_name.GetStableHashCode());
	}

	internal static bool TryResolveSkill(string skill_name, out Skills.SkillType skill)
	{
		skill = Skills.SkillType.None;
		if (string.IsNullOrEmpty(skill_name))
		{
			return false;
		}
		skill_name = skill_name.Trim();
		foreach (Skills.SkillType value in Enum.GetValues(typeof(Skills.SkillType)))
		{
			if (value != Skills.SkillType.None && value != Skills.SkillType.All && value.ToString().Equals(skill_name, StringComparison.OrdinalIgnoreCase))
			{
				skill = value;
				return true;
			}
		}
		Skills.SkillType skillType2 = NameToSkillType(skill_name);
		if (DiscoveredSkillNames.ContainsKey(skillType2) || SkillRateConfigs.ContainsKey(skillType2))
		{
			skill = skillType2;
			return true;
		}
		foreach (KeyValuePair<Skills.SkillType, string> discoveredSkillName in DiscoveredSkillNames)
		{
			string text = LocalizedSkillName(discoveredSkillName.Key);
			if (text != null && text.Equals(skill_name, StringComparison.OrdinalIgnoreCase))
			{
				skill = discoveredSkillName.Key;
				return true;
			}
		}
		return false;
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
