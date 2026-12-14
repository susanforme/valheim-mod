using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using BalrondExtraSkills.Compatibility;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class BesSkillPersistence
{
	[HarmonyPatch(typeof(Player), "Save", new Type[] { typeof(ZPackage) })]
	private static class Player_Save_BesSkillMirror_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Player __instance)
		{
			CaptureAll(__instance);
			if (SkillRuntime.IsLocal(__instance))
			{
				LogState("SAVE", __instance);
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "LowerAllSkills", new Type[] { typeof(float) })]
	private static class Skills_LowerAllSkills_BesSkillMirror_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Skills __instance)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !(localPlayer.GetSkills() != __instance))
			{
				CaptureAll(localPlayer);
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "ResetSkill", new Type[] { typeof(Skills.SkillType) })]
	private static class Skills_ResetSkill_BesSkillMirror_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Skills __instance, Skills.SkillType skillType)
		{
			if (BalrondSkillSystem.IsCustomSkill(skillType))
			{
				Player localPlayer = Player.m_localPlayer;
				if (!(localPlayer == null) && !(localPlayer.GetSkills() != __instance))
				{
					CaptureSkill(localPlayer, skillType);
				}
			}
		}
	}

	private const string StatePrefix = AllInOne.SaveKeys.SkillState;

	private static readonly FieldInfo PlayerCustomDataField = AccessTools.Field(typeof(Player), "m_customData");

	internal static void CaptureAll(Player player)
	{
		if (player == null)
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		IDictionary customData = GetCustomData(player);
		if (customData == null)
		{
			return;
		}
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in BalrondSkillSystem.Registered)
		{
			Skills.SkillType key = item.Key;
			if (!BalrondSkillSystem.IsCollisionDisabled(key) && !SkillsReworkedCompat.OwnsProgression(key) && skills.m_skillData.TryGetValue(key, out var value) && value != null)
			{
				WriteState(customData, key, value.m_level, value.m_accumulator);
			}
		}
	}

	internal static void CaptureSkill(Player player, Skills.SkillType type)
	{
		if (player == null || !BalrondSkillSystem.IsCustomSkill(type) || BalrondSkillSystem.IsCollisionDisabled(type) || SkillsReworkedCompat.OwnsProgression(type))
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (!(skills == null) && skills.m_skillData != null && skills.m_skillData.TryGetValue(type, out var value) && value != null)
		{
			IDictionary customData = GetCustomData(player);
			if (customData != null)
			{
				WriteState(customData, type, value.m_level, value.m_accumulator);
			}
		}
	}

	internal static void RestoreAfterPlayerLoad(Player player)
	{
		if (player == null)
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		IDictionary customData = GetCustomData(player);
		if (customData == null)
		{
			return;
		}
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in BalrondSkillSystem.Registered)
		{
			Skills.SkillType key = item.Key;
			if (BalrondSkillSystem.IsCollisionDisabled(key) || SkillsReworkedCompat.OwnsProgression(key) || !TryReadState(customData, key, out var level, out var accumulator))
			{
				continue;
			}
			if (!skills.m_skillData.TryGetValue(key, out var value) || value == null)
			{
				try
				{
					value = skills.GetSkill(key);
				}
				catch
				{
					value = null;
				}
			}
			if (value == null)
			{
				continue;
			}
			bool flag = !Mathf.Approximately(value.m_level, 0f) || !Mathf.Approximately(value.m_accumulator, 0f);
			bool flag2 = !Mathf.Approximately(level, 0f) || !Mathf.Approximately(accumulator, 0f);
			if (!flag && flag2)
			{
				float min = (NegativeSkillsCompat.IsActive ? (-100f) : 0f);
				value.m_level = Mathf.Clamp(level, min, 100f);
				value.m_accumulator = Mathf.Max(0f, accumulator);
				if (BesRuntime.Log != null)
				{
					ManualLogSource log = BesRuntime.Log;
					string[] obj2 = new string[5] { "[BES persistence] Recovered skill ", null, null, null, null };
					int num = (int)key;
					obj2[1] = num.ToString();
					obj2[2] = " from player custom-data mirror at level ";
					obj2[3] = value.m_level.ToString("0.###", CultureInfo.InvariantCulture);
					obj2[4] = ".";
					log.LogWarning(string.Concat(obj2));
				}
			}
		}
	}

	internal static void LogState(string phase, Player player)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.LogCompatibility.Value || BesRuntime.Log == null || player == null)
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder(192);
		stringBuilder.Append("[BES persistence ").Append(phase).Append("] ");
		bool flag = true;
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in BalrondSkillSystem.Registered)
		{
			Skills.SkillType key = item.Key;
			if (!flag)
			{
				stringBuilder.Append(" | ");
			}
			flag = false;
			stringBuilder.Append((int)key).Append('=');
			if (skills.m_skillData.TryGetValue(key, out var value) && value != null)
			{
				stringBuilder.Append(value.m_level.ToString("0.###", CultureInfo.InvariantCulture));
				stringBuilder.Append('/');
				stringBuilder.Append(value.m_accumulator.ToString("0.###", CultureInfo.InvariantCulture));
			}
			else
			{
				stringBuilder.Append("missing");
			}
			if (SkillsReworkedCompat.OwnsProgression(key))
			{
				stringBuilder.Append("(SR)");
			}
		}
		BesRuntime.Log.LogInfo(stringBuilder.ToString());
	}

	private static IDictionary GetCustomData(Player player)
	{
		try
		{
			return (PlayerCustomDataField != null) ? (PlayerCustomDataField.GetValue(player) as IDictionary) : null;
		}
		catch
		{
			return null;
		}
	}

	private static string Key(Skills.SkillType type)
	{
		int num = (int)type;
		return AllInOne.SaveKeys.SkillState + num.ToString(CultureInfo.InvariantCulture);
	}

	private static void WriteState(IDictionary data, Skills.SkillType type, float level, float accumulator)
	{
		if (data != null && !float.IsNaN(level) && !float.IsInfinity(level))
		{
			if (float.IsNaN(accumulator) || float.IsInfinity(accumulator))
			{
				accumulator = 0f;
			}
			data[Key(type)] = level.ToString("R", CultureInfo.InvariantCulture) + "|" + accumulator.ToString("R", CultureInfo.InvariantCulture);
		}
	}

	private static bool TryReadState(IDictionary data, Skills.SkillType type, out float level, out float accumulator)
	{
		level = 0f;
		accumulator = 0f;
		if (data == null)
		{
			return false;
		}
		object obj = data[Key(type)];
		if (obj == null)
		{
			return false;
		}
		string text = obj.ToString();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		int num = text.IndexOf('|');
		if (num <= 0 || num >= text.Length - 1)
		{
			return false;
		}
		if (!float.TryParse(text.Substring(0, num), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		if (!float.TryParse(text.Substring(num + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return false;
		}
		if (float.IsNaN(result) || float.IsInfinity(result))
		{
			return false;
		}
		if (float.IsNaN(result2) || float.IsInfinity(result2))
		{
			result2 = 0f;
		}
		level = result;
		accumulator = result2;
		return true;
	}
}
