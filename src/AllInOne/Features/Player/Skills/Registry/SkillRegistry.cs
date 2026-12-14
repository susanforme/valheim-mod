using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.SkillFeatures;

public static class SkillRegistry
{
	internal static bool IsDialogPatch(Type type) => type == typeof(SkillsDialog_Setup_CustomNames_Patch);

	[HarmonyPatch(typeof(SkillsDialog), "Setup")]
	private static class SkillsDialog_Setup_CustomNames_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SkillsDialog __instance)
		{
			try
			{
				if (__instance == null || __instance.m_elements == null)
				{
					return;
				}
				Player localPlayer = Player.m_localPlayer;
				Skills skills = ((localPlayer != null) ? localPlayer.GetSkills() : null);
				List<Skills.Skill> list = ((skills != null) ? skills.GetSkillList() : null);
				if (list == null)
				{
					return;
				}
				int num = Mathf.Min(list.Count, __instance.m_elements.Count);
				for (int i = 0; i < num; i++)
				{
					Skills.Skill skill = list[i];
					GameObject gameObject = __instance.m_elements[i];
					if (skill == null || skill.m_info == null || gameObject == null || !gameObject.activeInHierarchy)
					{
						continue;
					}
					Skills.SkillType skill2 = skill.m_info.m_skill;
					if (!Registered.TryGetValue(skill2, out var value) || value == null)
					{
						continue;
					}
					Transform transform = Utils.FindChild(gameObject.transform, "name");
					TMP_Text tMP_Text = ((transform != null) ? transform.GetComponent<TMP_Text>() : null);
					if (tMP_Text != null)
					{
						tMP_Text.text = value.LocalizedName;
					}
					Transform transform2 = Utils.FindChild(gameObject.transform, "icon");
					if (transform2 != null)
					{
						Image component = transform2.GetComponent<Image>();
						if (component != null)
						{
							component.sprite = value.Icon;
						}
					}
				}
			}
			catch (Exception ex)
			{
				if (SkillServices.Settings != null && SkillServices.Settings.LogCompatibility.Value && SkillServices.Log != null)
				{
					SkillServices.Log.LogWarning("[BES localization] Failed to refresh custom skill labels: " + ex.Message);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "IsSkillValid")]
	private static class Skills_IsSkillValid_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static bool Prefix(Skills.SkillType type, ref bool __result)
		{
			if (TryGetLegacyTarget(type, out var _))
			{
				__result = true;
				return false;
			}
			if (!IsCustomSkill(type))
			{
				return true;
			}
			if (CollisionDisabled.Contains(type))
			{
				return true;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Skills), "GetSkillDef")]
	private static class Skills_GetSkillDef_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static bool Prefix(Skills __instance, Skills.SkillType type, ref Skills.SkillDef __result)
		{
			if (TryGetLegacyTarget(type, out var currentType) && Registered.TryGetValue(currentType, out var value) && value != null)
			{
				if (__instance != null && __instance.m_skills != null)
				{
					for (int i = 0; i < __instance.m_skills.Count; i++)
					{
						Skills.SkillDef skillDef = __instance.m_skills[i];
						if (skillDef != null && skillDef.m_skill == type)
						{
							return true;
						}
					}
				}
				__result = new Skills.SkillDef
				{
					m_skill = type,
					m_icon = value.Icon,
					m_description = value.DescToken,
					m_increseStep = 1f
				};
				return false;
			}
			if (!Registered.TryGetValue(type, out var value2) || value2 == null)
			{
				return true;
			}
			if (CollisionDisabled.Contains(type))
			{
				return true;
			}
			if (!IsSkillEnabled(type))
			{
				if (__instance != null && __instance.m_skills != null)
				{
					for (int j = 0; j < __instance.m_skills.Count; j++)
					{
						Skills.SkillDef skillDef2 = __instance.m_skills[j];
						if (skillDef2 != null && skillDef2.m_skill == type && !IsOurDefinition(skillDef2, value2))
						{
							return true;
						}
					}
				}
				__result = CreateDefinition(value2);
				return false;
			}
			return true;
		}

		[HarmonyPostfix]
		private static void Postfix(Skills __instance, Skills.SkillType type, ref Skills.SkillDef __result)
		{
			if (__result == null && Registered.TryGetValue(type, out var value) && value != null && !CollisionDisabled.Contains(type))
			{
				__result = CreateDefinition(value);
				if (IsSkillEnabled(type))
				{
					EnsureDefsInSkillsList(__instance);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "GetSkillList")]
	private static class Skills_GetSkillList_FilterDisabledCustom_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(ref List<Skills.Skill> __result)
		{
			if (__result == null || __result.Count == 0)
			{
				return;
			}
			for (int num = __result.Count - 1; num >= 0; num--)
			{
				Skills.Skill skill = __result[num];
				if (skill != null && skill.m_info != null)
				{
					Skills.SkillType skill2 = skill.m_info.m_skill;
					if (Registered.TryGetValue(skill2, out var value) && value != null && IsOurDefinition(skill.m_info, value) && !IsSkillEnabled(skill2))
					{
						__result.RemoveAt(num);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "Awake")]
	private static class Skills_Awake_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "M2Valheim.SkillsReworked" })]
		private static void Prefix(Skills __instance)
		{
			try
			{
				EnsureDefsInSkillsList(__instance);
			}
			catch
			{
			}
		}

		[HarmonyPostfix]
		[HarmonyAfter(new string[] { "M2Valheim.SkillsReworked" })]
		private static void Postfix(Skills __instance)
		{
			try
			{
				EnsureDefsInSkillsList(__instance);
			}
			catch
			{
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "Save", new Type[] { typeof(ZPackage) })]
	private static class Skills_Save_CustomSkillStorage_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Skills __instance)
		{
			try
			{
				if (!(__instance == null))
				{
					EnsureDefsInSkillsList(__instance);
				}
			}
			catch (Exception ex)
			{
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogError("[BES persistence] Failed to reconcile custom skills before Skills.Save: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "Load", new Type[] { typeof(ZPackage) })]
	private static class Skills_Load_CustomSkillStorage_Patch
	{
		private static void Prefix() => loading++;
		private static void Finalizer() => loading--;

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Skills __instance)
		{
			try
			{
				if (__instance == null)
				{
					return;
				}
				EnsureDefsInSkillsList(__instance);
				MigrateLegacySkillData(__instance);
				foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in Registered)
				{
					EnsureSkillSeeded(__instance, item.Key);
				}
				InvalidateLoadedSkillCaches();
			}
			catch (Exception ex)
			{
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogError("[BES persistence] Failed to reconcile custom skills after Skills.Load: " + ex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_CustomSkillDefinitionsOnly_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			try
			{
				if (__instance != null)
				{
					EnsureDefsInSkillsList(__instance.GetSkills());
				}
			}
			catch
			{
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	[HarmonyAfter(new string[] { "M2Valheim.SkillsReworked" })]
	private static class Player_Load_SeedCustomSkills_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			EnsureAllSeeded(__instance);
			SkillPersistence.RestoreAfterPlayerLoad(__instance);
			InvalidateLoadedSkillCaches();
			if (SkillRuntime.IsLocal(__instance))
			{
				SkillPersistence.LogState("LOAD", __instance);
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "CheatRaiseSkill")]
	private static class Skills_CheatRaiseSkill_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "M2Valheim.SkillsReworked" })]
		private static bool Prefix(Skills __instance, ref string name, float value, bool showMessage)
		{
			try
			{
				if (string.IsNullOrEmpty(name))
				{
					return true;
				}
				if (!TryResolveCustomAlias(name, out var type))
				{
					return true;
				}
				if (!Registered.TryGetValue(type, out var value2) || value2 == null)
				{
					return true;
				}
				if (CollisionDisabled.Contains(type))
				{
					return true;
				}
				if (!IsSkillEnabled(type))
				{
					Console.instance?.Print(SkillLocalization.Format("$tag_bes_skill_disabled", value2.LocalizedName));
					return false;
				}
				Player player = __instance.m_player;
				EnsureDefsInSkillsList(__instance, forceRefresh: true);
				EnsureSkillSeeded(__instance, type);
				if (SkillsReworkedCompat.IsActive && IsPlainEnduranceAlias(name, type))
				{
					return true;
				}
				if (SkillsReworkedCompat.IsActive && player != null)
				{
					SkillsReworkedCompat.RefreshSkillMapping(player);
				}
				if (SkillsReworkedCompat.OwnsProgression(type))
				{
					name = NumericSkillName(type);
					return true;
				}
				if (__instance.m_skillData == null || !__instance.m_skillData.TryGetValue(type, out var value3) || value3 == null)
				{
					return false;
				}
				value3.m_level = Mathf.Clamp(value3.m_level + value, NegativeSkillsCompat.IsActive ? (-100f) : 0f, 100f);
				value3.m_accumulator = 0f;
				SkillPersistence.CaptureSkill(player, type);
				InvalidateLoadedSkillCaches();
				if (showMessage && player != null)
				{
					player.Message(MessageHud.MessageType.TopLeft, SkillLocalization.Format("$tag_bes_skill_increased", value2.LocalizedName, (int)value3.m_level), 0, value2.Icon);
				}
				Console.instance?.Print(SkillLocalization.Format("$tag_bes_skill_value", value2.LocalizedName, (int)value3.m_level));
				return false;
			}
			catch
			{
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "CheatResetSkill")]
	private static class Skills_CheatResetSkill_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "M2Valheim.SkillsReworked" })]
		private static bool Prefix(Skills __instance, ref string name)
		{
			try
			{
				if (string.IsNullOrEmpty(name))
				{
					return true;
				}
				if (!TryResolveCustomAlias(name, out var type))
				{
					return true;
				}
				if (!Registered.TryGetValue(type, out var value) || value == null)
				{
					return true;
				}
				if (CollisionDisabled.Contains(type))
				{
					return true;
				}
				if (!IsSkillEnabled(type))
				{
					Console.instance?.Print(SkillLocalization.Format("$tag_bes_skill_disabled", value.LocalizedName));
					return false;
				}
				Player player = __instance.m_player;
				EnsureDefsInSkillsList(__instance, forceRefresh: true);
				EnsureSkillSeeded(__instance, type);
				if (SkillsReworkedCompat.IsActive && IsPlainEnduranceAlias(name, type))
				{
					return true;
				}
				if (SkillsReworkedCompat.IsActive && player != null)
				{
					SkillsReworkedCompat.RefreshSkillMapping(player);
				}
				if (SkillsReworkedCompat.OwnsProgression(type))
				{
					name = NumericSkillName(type);
					return true;
				}
				__instance.ResetSkill(type);
				Console.instance?.Print(SkillLocalization.Format("$tag_bes_skill_reset", value.LocalizedName));
				return false;
			}
			catch
			{
				return true;
			}
		}
	}

	public static readonly Dictionary<Skills.SkillType, BaseSkill> Registered = new Dictionary<Skills.SkillType, BaseSkill>();

	private static readonly Dictionary<string, Skills.SkillType> ByAlias = new Dictionary<string, Skills.SkillType>();

	private static readonly HashSet<Skills.SkillType> CollisionDisabled = new HashSet<Skills.SkillType>();

	[ThreadStatic] private static int loading;

	private static readonly Dictionary<Skills.SkillType, Skills.SkillType> LegacySkillIds = new Dictionary<Skills.SkillType, Skills.SkillType>
	{
		{
			(Skills.SkillType)17876,
			(Skills.SkillType)15001
		},
		{
			(Skills.SkillType)32776,
			(Skills.SkillType)15002
		},
		{
			(Skills.SkillType)39487,
			(Skills.SkillType)15003
		},
		{
			(Skills.SkillType)39004,
			(Skills.SkillType)15005
		},
		{
			(Skills.SkillType)35846,
			(Skills.SkillType)15006
		}
	};

	internal static Skills.Skill GetSkillCompat(Skills skills, Skills.SkillType type)
	{
		return (skills == null) ? null : skills.GetSkill(type);
	}

	internal static Skills.SkillDef GetSkillDefCompat(Skills skills, Skills.SkillType type)
	{
		return (skills == null) ? null : skills.GetSkillDef(type);
	}

	public static void RegisterSkill(BaseSkill skill)
	{
		if (skill == null)
		{
			throw new ArgumentNullException("skill");
		}
		string text = SanitizeKey(skill.InternalKey);
		if (string.IsNullOrEmpty(text))
		{
			text = SanitizeKey(skill.SkillNameEnglish);
		}
		if (skill.SkillType == Skills.SkillType.None)
		{
			skill.SkillType = GetFixedSkillType(skill);
		}
		if (Registered.TryGetValue(skill.SkillType, out var value))
		{
			throw new InvalidOperationException($"[BalrondExtraSkills] Skill ID collision: {(int)skill.SkillType} is already used by '{value.InternalKey}', cannot register '{skill.InternalKey}'.");
		}
		Registered.Add(skill.SkillType, skill);
		int legacyId = SkillPairs.LegacyId(skill.FixedSkillId);
		if (legacyId != 0)
		{
			LegacySkillIds.Add((Skills.SkillType)legacyId, skill.SkillType);
			string token = SkillPairs.Token(skill.FixedSkillId);
			AddAlias(SkillPairs.LegacyName(skill.FixedSkillId), skill.SkillType);
			AddAlias(legacyId.ToString(CultureInfo.InvariantCulture), skill.SkillType);
			AddAlias("skill_" + legacyId, skill.SkillType);
			AddAlias("skill_" + token, skill.SkillType);
			AddAlias(token, skill.SkillType);
			if (skill.FixedSkillId == SkillPairs.Sailing) AddAlias("Voyaging", skill.SkillType);
			if (skill.FixedSkillId == SkillPairs.Taming) AddAlias("AnimalWhisper", skill.SkillType);
		}
		AddAlias(text, skill.SkillType);
		AddAlias(skill.SkillNameEnglish, skill.SkillType);
		AddAlias("BES" + skill.SkillNameEnglish, skill.SkillType);
		AddAlias("BES" + text, skill.SkillType);
		AddAlias(skill.NameToken, skill.SkillType);
		AddAlias("skill_" + (int)skill.SkillType, skill.SkillType);
		AddAlias(((int)skill.SkillType).ToString(), skill.SkillType);
		Debug.Log($"[BalrondExtraSkills] Registered skill: {skill.SkillNameEnglish} (internal: {text}, type {(int)skill.SkillType})");
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			EnsureDefsInSkillsList(localPlayer.GetSkills());
			EnsureSkillSeeded(localPlayer.GetSkills(), skill.SkillType);
		}
	}

	public static bool IsCustomSkill(Skills.SkillType type)
	{
		return Registered.ContainsKey(type);
	}

	private static bool TryGetLegacyTarget(Skills.SkillType legacyType, out Skills.SkillType currentType)
	{
		if (!LegacySkillIds.TryGetValue(legacyType, out currentType)) return false;
		return loading > 0 || SkillPairs.LegacyId((int)currentType) != (int)legacyType;
	}

	internal static bool IsCollisionDisabled(Skills.SkillType type)
	{
		return CollisionDisabled.Contains(type);
	}

	internal static bool TryGetCustomSkill(Skills.SkillType type, out BaseSkill skill)
	{
		return Registered.TryGetValue(type, out skill);
	}

	internal static bool IsSkillEnabled(Skills.SkillType type)
	{
		if (!Registered.TryGetValue(type, out var value) || value == null)
		{
			return true;
		}
		if (CollisionDisabled.Contains(type))
		{
			return false;
		}
		return SkillServices.Settings?.IsSkillEnabled(value.FixedSkillId) ?? true;
	}

	internal static float GetSkillGainMultiplier(Skills.SkillType type)
	{
		if (!Registered.TryGetValue(type, out var value) || value == null)
		{
			return 1f;
		}
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings == null)
		{
			return 1f;
		}
		return Mathf.Max(0f, settings.GetSkillGainMultiplier(value.FixedSkillId));
	}

	internal static float GetSkillEffectMultiplier(Skills.SkillType type)
	{
		if (!Registered.TryGetValue(type, out var value) || value == null)
		{
			return 1f;
		}
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings == null)
		{
			return 1f;
		}
		return Mathf.Max(0f, settings.GetSkillEffectMultiplier(value.FixedSkillId));
	}

	public static void RaiseSkill(Player player, Skills.SkillType type, float amount)
	{
		if (!(player == null) && !(amount <= 0f) && (!IsCustomSkill(type) || IsSkillEnabled(type)))
		{
			SkillXpRouter.Raise(player, type, amount, "BES custom skill");
		}
	}

	public static void NotifyAssetsReady()
	{
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				EnsureDefsInSkillsList(localPlayer.GetSkills(), forceRefresh: true);
				DualMasteryCompat.EnsureSkillVisible(localPlayer.GetSkills());
				SkillsReworkedCompat.RefreshSkillMapping(localPlayer);
			}
			foreach (Player allPlayer in Player.GetAllPlayers())
			{
				if (!(allPlayer == null))
				{
					EnsureDefsInSkillsList(allPlayer.GetSkills(), forceRefresh: true);
				}
			}
		}
		catch
		{
		}
	}

	internal static void NotifySkillEnablementChanged(Skills.SkillType type)
	{
		if (!Registered.ContainsKey(type))
		{
			return;
		}
		bool flag = IsSkillEnabled(type);
		ResetRuntimeState(type);
		try
		{
			List<Player> allPlayers = Player.GetAllPlayers();
			for (int i = 0; i < allPlayers.Count; i++)
			{
				Player player = allPlayers[i];
				if (!(player == null))
				{
					Skills skills = player.GetSkills();
					if (!(skills == null))
					{
						EnsureDefsInSkillsList(skills, forceRefresh: true);
						EnsureSkillSeeded(skills, type);
					}
				}
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				SkillsReworkedCompat.RefreshSkillMapping(localPlayer);
			}
			TryRefreshOpenSkillsDialogs();
		}
		catch (Exception ex)
		{
			if (SkillServices.Log != null)
			{
				ManualLogSource log = SkillServices.Log;
				int num = (int)type;
				log.LogWarning("[BES skills] Failed to reconcile Enabled state for skill " + num + ": " + ex.Message);
			}
		}
		if (SkillServices.Log != null)
		{
			ManualLogSource log2 = SkillServices.Log;
			string text;
			if (Registered[type] == null)
			{
				int num = (int)type;
				text = num.ToString();
			}
			else
			{
				text = Registered[type].SkillNameEnglish;
			}
			log2.LogInfo("[BES skills] " + text + (flag ? " enabled and exposed to the game." : " disabled and removed from game-facing skill definitions."));
		}
	}

	private static void TryRefreshOpenSkillsDialogs()
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(SkillsDialog), "Setup");
			if (methodInfo == null)
			{
				return;
			}
			ParameterInfo[] parameters = methodInfo.GetParameters();
			SkillsDialog[] array = Resources.FindObjectsOfTypeAll<SkillsDialog>();
			foreach (SkillsDialog skillsDialog in array)
			{
				if (skillsDialog == null || !skillsDialog.gameObject.activeInHierarchy)
				{
					continue;
				}
				if (parameters.Length == 0)
				{
					methodInfo.Invoke(skillsDialog, null);
				}
				else if (parameters.Length == 1 && parameters[0].ParameterType.IsAssignableFrom(typeof(Player)))
				{
					Player localPlayer = Player.m_localPlayer;
					if (localPlayer != null)
					{
						methodInfo.Invoke(skillsDialog, new object[1] { localPlayer });
					}
				}
			}
		}
		catch (Exception ex)
		{
			if (SkillServices.Settings != null && SkillServices.Settings.LogCompatibility.Value && SkillServices.Log != null)
			{
				SkillServices.Log.LogWarning("[BES skills] Could not refresh an open Skills dialog after config change: " + ex.Message);
			}
		}
	}

	private static void ResetRuntimeState(Skills.SkillType type)
	{
		switch ((int)type)
		{
		case 15001:
			VitalitySkill.ResetRuntimeState();
			break;
		case 15002:
			ArcanaSkill.ResetRuntimeState();
			break;
		case 15003:
			EnduranceSkill.ResetRuntimeState();
			break;
		case 15004:
			ExplorationSkill.ResetRuntimeState();
			break;
		case 15005:
			FortitudeSkill.ResetRuntimeState();
			break;
		case 15006:
			HaulingSkill.ResetRuntimeState();
			break;
		case 15007:
			SailingSkill.ResetRuntimeState();
			break;
		}
	}

	private static Skills.SkillType GetFixedSkillType(BaseSkill skill)
	{
		int fixedSkillId = skill.FixedSkillId;
		if (fixedSkillId < 10000 || fixedSkillId > 39999)
		{
			Debug.LogWarning($"[BalrondExtraSkills] Skill '{skill.InternalKey}' uses ID outside recommended range 10000-39999: {fixedSkillId}");
		}
		return (Skills.SkillType)fixedSkillId;
	}

	private static void AddAlias(string raw, Skills.SkillType type)
	{
		string text = SanitizeKey(raw);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		if (ByAlias.TryGetValue(text, out var value))
		{
			if (value != type)
			{
				Debug.LogWarning("[BalrondExtraSkills] Alias collision for '" + raw + "' -> '" + text + "'");
			}
		}
		else
		{
			ByAlias.Add(text, type);
		}
	}

	private static string SanitizeKey(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		s = s.Trim().ToLowerInvariant();
		s = s.Replace("$", "");
		s = s.Replace(" ", "");
		s = s.Replace("-", "");
		s = s.Replace("_", "");
		return s;
	}

	internal static bool TryResolveSkillIdentifier(string raw, out Skills.SkillType type)
	{
		type = Skills.SkillType.None;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string key = SanitizeKey(raw);
		if (ByAlias.TryGetValue(key, out var value))
		{
			type = value;
			return true;
		}
		if (int.TryParse(raw.Trim(), out var result))
		{
			type = (Skills.SkillType)result;
			return true;
		}
		try
		{
			if (Enum.TryParse<Skills.SkillType>(raw.Trim(), ignoreCase: true, out var result2))
			{
				type = result2;
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool TryResolveCustomAlias(string raw, out Skills.SkillType type)
	{
		type = Skills.SkillType.None;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string key = SanitizeKey(raw);
		if (ByAlias.TryGetValue(key, out type)) return Registered.ContainsKey(type);
		// Localized spellings are console input only. Shared configuration must
		// resolve by stable keys on every peer, irrespective of UI language.
		if (Localization.instance == null) return false;
		foreach (var entry in Registered)
		{
			string old = SkillPairs.Token(entry.Value.FixedSkillId);
			if (key != SanitizeKey(entry.Value.LocalizedName) &&
				(old == null || key != SanitizeKey(Loc.GameText("$skill_" + old)))) continue;
			type = entry.Key;
			return true;
		}
		return false;
	}

	private static bool IsPlainEnduranceAlias(string raw, Skills.SkillType type)
	{
		return type == (Skills.SkillType)15003 && SanitizeKey(raw) == SanitizeKey("Endurance");
	}

	private static string NumericSkillName(Skills.SkillType type)
	{
		int num = (int)type;
		return num.ToString(CultureInfo.InvariantCulture);
	}

	private static bool IsOurDefinition(Skills.SkillDef def, BaseSkill skill)
	{
		return def != null && skill != null && def.m_skill == skill.SkillType && string.Equals(def.m_description, skill.DescToken, StringComparison.Ordinal);
	}

	private static void EnsureDefsInSkillsList(Skills skills, bool forceRefresh = false)
	{
		if (skills == null)
		{
			return;
		}
		List<Skills.SkillDef> skills2 = skills.m_skills;
		if (skills2 == null)
		{
			return;
		}
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in Registered)
		{
			Skills.SkillType key = item.Key;
			BaseSkill value = item.Value;
			bool flag = IsSkillEnabled(key);
			Skills.SkillDef skillDef = null;
			Skills.SkillDef skillDef2 = null;
			for (int num = skills2.Count - 1; num >= 0; num--)
			{
				Skills.SkillDef skillDef3 = skills2[num];
				if (skillDef3 != null && skillDef3.m_skill == key)
				{
					if (IsOurDefinition(skillDef3, value))
					{
						if (!flag)
						{
							skills2.RemoveAt(num);
						}
						else
						{
							skillDef = skillDef3;
						}
					}
					else
					{
						skillDef2 = skillDef3;
					}
				}
			}
			if (skillDef2 != null)
			{
				if (CollisionDisabled.Add(key))
				{
					string[] obj = new string[5] { "[BalrondExtraSkills] CRITICAL skill ID collision: ", null, null, null, null };
					int num2 = (int)key;
					obj[1] = num2.ToString();
					obj[2] = " is already represented by another SkillDef. BES module '";
					obj[3] = value.InternalKey;
					obj[4] = "' is disabled; the numeric ID will not be remapped.";
					Debug.LogError(string.Concat(obj));
				}
			}
			else if (!CollisionDisabled.Contains(key) && flag)
			{
				if (skillDef == null)
				{
					skillDef = CreateDefinition(value);
					skills2.Add(skillDef);
				}
				else if (forceRefresh)
				{
					skillDef.m_icon = value.Icon;
					skillDef.m_description = value.DescToken;
				}
				if (skillDef != null && skills.m_skillData != null && skills.m_skillData.TryGetValue(key, out var value2) && value2 != null)
				{
					value2.m_info = skillDef;
				}
			}
		}
	}

	private static Skills.SkillDef CreateDefinition(BaseSkill skill)
	{
		if (skill == null)
		{
			return null;
		}
		return new Skills.SkillDef
		{
			m_skill = skill.SkillType,
			m_icon = skill.Icon,
			m_description = skill.DescToken,
			m_increseStep = 1f
		};
	}

	private static void MigrateLegacySkillData(Skills skills)
	{
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		foreach (KeyValuePair<Skills.SkillType, Skills.SkillType> legacySkillId in LegacySkillIds)
		{
			if (!skills.m_skillData.TryGetValue(legacySkillId.Key, out var value) || value == null ||
				!Registered.TryGetValue(legacySkillId.Value, out var value2) || value2 == null ||
				IsCollisionDisabled(legacySkillId.Value) || !SkillPairs.Valid(value.m_level, value.m_accumulator))
				continue;
			// Never consume a third-party definition merely because its numeric ID matches.
			bool paired = SkillPairs.LegacyId(value2.FixedSkillId) == (int)legacySkillId.Key;
			if (value.m_info != null && value.m_info.m_description != value2.DescToken &&
				(!paired || value.m_info.m_description != "$skill_" + SkillPairs.Token(value2.FixedSkillId) + "_description"))
				continue;
			Skills.Skill value3 = null;
			skills.m_skillData.TryGetValue(legacySkillId.Value, out value3);
			if (value3 == null)
			{
				try
				{
					value3 = skills.GetSkill(legacySkillId.Value);
				}
				catch
				{
					value3 = null;
				}
			}
			if (value3 != null)
			{
				bool flag = Mathf.Approximately(value3.m_level, 0f) && Mathf.Approximately(value3.m_accumulator, 0f);
				bool flag2 = !Mathf.Approximately(value.m_level, 0f) || !Mathf.Approximately(value.m_accumulator, 0f);
				if (SkillPairs.LegacyId(value2.FixedSkillId) != 0 ? SkillPairs.PreferSource(value.m_level, value.m_accumulator, value3.m_level, value3.m_accumulator)
					: flag && flag2)
				{
					value3.m_level = value.m_level;
					value3.m_accumulator = value.m_accumulator;
					if (SkillServices.Log != null)
					{
						SkillServices.Log.LogInfo("[BES persistence] Migrated legacy skill " + (int)legacySkillId.Key + " -> " + (int)legacySkillId.Value + " level=" + value.m_level.ToString(CultureInfo.InvariantCulture) + ".");
					}
				}
			}
			if (value3 != null)
			{
				skills.m_skillData.Remove(legacySkillId.Key);
			}
			else if (SkillServices.Log != null)
			{
				SkillServices.Log.LogWarning("[BES persistence] Deferred legacy skill migration " + (int)legacySkillId.Key + " -> " + (int)legacySkillId.Value + ": target skill is unavailable.");
			}
		}
	}

	private static void EnsureSkillSeeded(Skills skills, Skills.SkillType type)
	{
		if (!(skills == null) && skills.m_skillData != null && IsCustomSkill(type) && !CollisionDisabled.Contains(type) && !skills.m_skillData.ContainsKey(type))
		{
			skills.GetSkill(type);
		}
	}

	private static void EnsureAllSeeded(Player player)
	{
		if (player == null)
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (skills == null)
		{
			return;
		}
		EnsureDefsInSkillsList(skills);
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in Registered)
		{
			EnsureSkillSeeded(skills, item.Key);
		}
		if (SkillRuntime.IsLocal(player))
		{
			DualMasteryCompat.EnsureSkillVisible(skills);
			SkillsReworkedCompat.RefreshSkillMapping(player);
		}
	}

	private static void InvalidateLoadedSkillCaches()
	{
		SkillRuntime.InvalidateAllLevelCache();
		TotalLevelService.Invalidate();
		ResourceCapacityBonus.Invalidate();
	}
}
