using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class CompendiumSkillPerks
{
	[HarmonyPatch(typeof(TextsDialog), "UpdateTextsList")]
	private static class AddSkillPerksPage
	{
		private const int PageIndex = 2;

		private static void Postfix(TextsDialog __instance)
		{
			if (!Settings.Ready || Player.m_localPlayer == null)
			{
				return;
			}
			try
			{
				TextsDialog.TextInfo item = new TextsDialog.TextInfo(Loc.GameText("$compendium_skill_perks"), BuildPage(Player.m_localPlayer));
				__instance.m_texts.Insert(Mathf.Min(2, __instance.m_texts.Count), item);
			}
			catch (Exception ex)
			{
				Logger.LogWarning("Unable to add the skill perks page to the compendium: " + ex.Message);
			}
		}
	}

	private const string LockedColor = "#8C8C8C";

	private static string BuildPage(Player player)
	{
		List<(string, Skills.SkillType, List<SkillPerks.Perk>)> list = new List<(string, Skills.SkillType, List<SkillPerks.Perk>)>();
		foreach (KeyValuePair<Skills.SkillType, List<SkillPerks.Perk>> item4 in SkillPerks.BySkill)
		{
			if (!DisabledSkills.IsHidden(item4.Key))
			{
				List<SkillPerks.Perk> list2 = item4.Value.Where((SkillPerks.Perk perk) => perk.Enabled()).ToList();
				if (list2.Count != 0)
				{
					list.Add((Loc.GameText(ConsoleSkillNames.NameToken(item4.Key)), item4.Key, list2));
				}
			}
		}
		list.Sort(((string name, Skills.SkillType skill, List<SkillPerks.Perk> perks) a, (string name, Skills.SkillType skill, List<SkillPerks.Perk> perks) b) => string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase));
		StringBuilder stringBuilder = new StringBuilder();
		foreach (var item5 in list)
		{
			string item = item5.Item1;
			Skills.SkillType item2 = item5.Item2;
			List<SkillPerks.Perk> item3 = item5.Item3;
			float skillLevel = player.GetSkillLevel(item2);
			float skillFactor = player.GetSkillFactor(item2);
			string value = Loc.GameText("$compendium_skill_level").Replace("{0}", Mathf.FloorToInt(skillLevel).ToString());
			stringBuilder.Append("<color=orange>").Append(item).Append("</color>  ")
				.Append(value)
				.Append('\n');
			foreach (SkillPerks.Perk item6 in item3.OrderBy((SkillPerks.Perk perk) => perk.Linear ? 0f : perk.Level?.Invoke() ?? 0f))
			{
				string value2 = Loc.GameText(item6.Name);
				string value3 = Loc.GameText(item6.Description);
				if (item6.Linear)
				{
					float? fullLevel = item6.FullLevel?.Invoke();
					value2 = fullLevel.HasValue
						? Loc.T("skills.perk.fullAt", value2, Mathf.CeilToInt(fullLevel.Value))
						: Loc.T("skills.perk.linear", value2);
				}
				if (item6.Linear || item6.Reached(skillLevel, skillFactor))
				{
					stringBuilder.Append("<color=yellow>").Append(value2).Append("</color>: ")
						.Append(value3)
						.Append('\n');
					continue;
				}
				string value4 = Loc.GameText("$compendium_perk_unlocks_at").Replace("{0}", Mathf.CeilToInt(item6.Level()).ToString());
				stringBuilder.Append("<color=").Append("#8C8C8C").Append('>')
					.Append(value2)
					.Append(" (")
					.Append(value4)
					.Append("): ")
					.Append(value3)
					.Append("</color>\n");
			}
			stringBuilder.Append('\n');
		}
		return stringBuilder.ToString();
	}
}
