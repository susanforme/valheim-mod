using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

internal static class SkillSaveGuard
{
	private sealed class SaveState
	{
		internal readonly List<Skills.SkillType> EmptyKeys = new List<Skills.SkillType>();

		internal readonly List<TemporaryInfo> TemporaryInfos = new List<TemporaryInfo>();

		internal bool Restored;
	}

	private struct TemporaryInfo
	{
		internal Skills.Skill Skill;

		internal Skills.SkillDef Injected;

		internal Skills.SkillDef Original;
	}

	[HarmonyPatch(typeof(Skills), "Save", new Type[] { typeof(ZPackage) })]
	private static class Skills_Save_ValidateEntries_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "M2Valheim.SkillsReworked" })]
		private static void Prefix(Skills __instance, out SaveState __state)
		{
			__state = new SaveState();
			if (__instance == null || __instance.m_skillData == null)
			{
				return;
			}
			try
			{
				List<KeyValuePair<Skills.SkillType, Skills.Skill>> list = new List<KeyValuePair<Skills.SkillType, Skills.Skill>>(__instance.m_skillData);
				foreach (KeyValuePair<Skills.SkillType, Skills.Skill> item in list)
				{
					Skills.SkillType key = item.Key;
					Skills.Skill value = item.Value;
					int num;
					if (value == null)
					{
						__state.EmptyKeys.Add(key);
						num = (int)key;
						Warn("Null skill entry " + num + " excluded from this save (no level or XP to serialize).");
						continue;
					}
					Skills.SkillDef info = value.m_info;
					if (info != null)
					{
						if (info.m_skill == key)
						{
							continue;
						}
						if (!SkillRegistry.IsCustomSkill(key) || SkillRegistry.IsCollisionDisabled(key))
						{
							string[] obj = new string[5] { "Skill dictionary key ", null, null, null, null };
							num = (int)key;
							obj[1] = num.ToString();
							obj[2] = " has definition ID ";
							num = (int)info.m_skill;
							obj[3] = num.ToString();
							obj[4] = "; foreign mapping left unchanged.";
							Warn(string.Concat(obj));
							continue;
						}
					}
					Skills.SkillDef skillDef = null;
					try
					{
						skillDef = __instance.GetSkillDef(key);
					}
					catch (Exception ex)
					{
						num = (int)key;
						Warn("GetSkillDef(" + num + ") failed: " + ex.Message);
					}
					if (skillDef != null && skillDef.m_skill == key)
					{
						value.m_info = skillDef;
						num = (int)key;
						Warn("Restored missing SkillDef for skill " + num + ".");
						continue;
					}
					Skills.SkillDef skillDef2 = new Skills.SkillDef
					{
						m_skill = key,
						m_description = "",
						m_increseStep = 1f
					};
					__state.TemporaryInfos.Add(new TemporaryInfo
					{
						Skill = value,
						Original = info,
						Injected = skillDef2
					});
					value.m_info = skillDef2;
					num = (int)key;
					Warn("Skill " + num + " has no registered definition; using a temporary save-only SkillDef to preserve its XP.");
				}
				for (int i = 0; i < __state.EmptyKeys.Count; i++)
				{
					Skills.SkillType key2 = __state.EmptyKeys[i];
					if (__instance.m_skillData.TryGetValue(key2, out var value2) && value2 == null)
					{
						__instance.m_skillData.Remove(key2);
					}
				}
			}
			catch (Exception ex2)
			{
				Restore(__instance, __state);
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogError("[BES save guard] Pre-save validation failed: " + ex2);
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Skills __instance, SaveState __state)
		{
			Restore(__instance, __state);
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Skills __instance, SaveState __state, Exception __exception)
		{
			Restore(__instance, __state);
			if (__exception != null && SkillServices.Log != null)
			{
				SkillServices.Log.LogError("[BES save guard] Skills.Save still failed after entry validation. Check other Harmony prefixes/transpilers and preceding skill-ID warnings. Patch owners: " + GetSavePatchOwners() + ". " + __exception);
			}
			return __exception;
		}
	}

	private static void Restore(Skills skills, SaveState state)
	{
		if (state == null || state.Restored)
		{
			return;
		}
		state.Restored = true;
		for (int i = 0; i < state.TemporaryInfos.Count; i++)
		{
			TemporaryInfo temporaryInfo = state.TemporaryInfos[i];
			if (temporaryInfo.Skill != null && temporaryInfo.Skill.m_info == temporaryInfo.Injected)
			{
				temporaryInfo.Skill.m_info = temporaryInfo.Original;
			}
		}
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		for (int j = 0; j < state.EmptyKeys.Count; j++)
		{
			Skills.SkillType key = state.EmptyKeys[j];
			if (!skills.m_skillData.ContainsKey(key))
			{
				skills.m_skillData[key] = null;
			}
		}
	}

	private static string GetSavePatchOwners()
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(Skills), "Save", new Type[1] { typeof(ZPackage) });
			Patches patches = ((methodInfo != null) ? Harmony.GetPatchInfo(methodInfo) : null);
			return (patches != null && patches.Owners != null) ? string.Join(", ", patches.Owners) : "none";
		}
		catch
		{
			return "unavailable";
		}
	}

	private static void Warn(string message)
	{
		if (SkillServices.Log != null)
		{
			SkillServices.Log.LogWarning("[BES save guard] " + message);
		}
	}
}
