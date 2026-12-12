using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class ConfigManagerPatches
{
	private sealed class ProbeCacheEntry
	{
		public int Epoch = -1;

		public string Body;

		public string Cn;
	}

	private static bool _applied;

	private static PropertyInfo _pluginInfoGetter;

	private static PropertyInfo _categoryGetter;

	private static PropertyInfo _getDispNameGetter;

	private static PropertyInfo _configEntryGetter;

	private static FieldInfo _pluginHeaderInfo;

	private static float _nextInstallTry;

	private static int _installTries;

	internal static bool SuppressImgui;

	private static string _currentGuid;

	private static ConfigDefinition _currentDefinition;

	private static readonly ConditionalWeakTable<object, ProbeCacheEntry> ProbeCache = new ConditionalWeakTable<object, ProbeCacheEntry>();

	internal static string CurrentGuid => _currentGuid;

	internal static bool Applied => _applied;

	internal static void TryLateInstall()
	{
		if (!_applied && _installTries < 30)
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!(realtimeSinceStartup < _nextInstallTry))
			{
				_nextInstallTry = realtimeSinceStartup + 2f;
				_installTries++;
				Install(ValheimCNPlugin.HarmonyInstance);
			}
		}
	}

	internal static void Install(Harmony harmony)
	{
		if (_applied || harmony == null)
		{
			return;
		}
		try
		{
			Type type = AccessTools.TypeByName("ConfigurationManager.SettingEntryBase");
			if (type == null)
			{
				return;
			}
			Type type2 = AccessTools.TypeByName("ConfigurationManager.SettingFieldDrawer");
			Type type3 = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
			_pluginInfoGetter = type.GetProperty("PluginInfo", BindingFlags.Instance | BindingFlags.Public);
			_categoryGetter = type.GetProperty("Category", BindingFlags.Instance | BindingFlags.Public);
			_getDispNameGetter = type.GetProperty("DispName", BindingFlags.Instance | BindingFlags.Public);
			_configEntryGetter = type.Assembly.GetType("ConfigurationManager.ConfigSettingEntry")?.GetProperty("Entry");
			bool flag = Patch(harmony, AccessTools.Method(type, "get_DispName"), null, "DispNamePostfix");
			Patch(harmony, AccessTools.Method(type, "get_Category"), null, "CategoryPostfix");
			Patch(harmony, AccessTools.Method(type, "get_Description"), null, "DescriptionPostfix");
			MethodInfo header = type3?.GetMethod("GetPluginHeaderName", BindingFlags.Instance | BindingFlags.NonPublic);
			if (header != null && header.ReturnType == typeof(GUIContent) && header.GetParameters().Length > 0)
			{
				_pluginHeaderInfo = header.GetParameters()[0].ParameterType.GetField("Info", BindingFlags.Instance | BindingFlags.Public);
				if (_pluginHeaderInfo?.FieldType == typeof(BepInPlugin))
				{
					Patch(harmony, header, null, nameof(PluginHeaderPostfix));
				}
			}
			if (type2 != null)
			{
				bool flag2 = Patch(harmony, AccessTools.Method(type2, "DrawSettingValue"), "ContextPrefix", null, "ValueScopeFinalizer");
				Patch(harmony, AccessTools.Method(type2, "DrawComboboxField"), "ComboboxContextPrefix", null, "ValueScopeFinalizer");
				Patch(harmony, AccessTools.Method(type2, "ObjectToGuiContent"), null, "ValuePostfix");
				if (!flag2 && type3 != null)
				{
					Patch(harmony, AccessTools.Method(type3, "DrawSingleSetting"), "ContextPrefix", null, "ValueScopeFinalizer");
				}
			}
			if (flag)
			{
				_applied = true;
				CmStaticLocalizer.Install(harmony);
				ConfigManagerDisplayPatch.Install(harmony, type3);
				SpawnThatConfigDisplay.Install(harmony, type.Assembly);
				ValheimCNPlugin.Log("已挂载配置界面汉化补丁（条目名 / 分组标题 / 悬停提示；下拉框值不翻）。");
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("配置界面补丁挂载失败：" + ex.Message);
		}
	}

	private static bool Patch(Harmony harmony, MethodBase target, string prefix, string postfix, string finalizer = null)
	{
		if (target == null)
		{
			return false;
		}
		try
		{
			MethodInfo methodInfo = ((prefix == null) ? null : AccessTools.Method(typeof(ConfigManagerPatches), prefix));
			MethodInfo methodInfo2 = ((postfix == null) ? null : AccessTools.Method(typeof(ConfigManagerPatches), postfix));
			MethodInfo methodInfo3 = ((finalizer == null) ? null : AccessTools.Method(typeof(ConfigManagerPatches), finalizer));
			if (methodInfo == null && methodInfo2 == null && methodInfo3 == null)
			{
				return false;
			}
			harmony.Patch(target, (methodInfo == null) ? null : new HarmonyMethod(methodInfo), (methodInfo2 == null) ? null : new HarmonyMethod(methodInfo2), null, (methodInfo3 == null) ? null : new HarmonyMethod(methodInfo3), null);
			return true;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("配置界面补丁跳过 " + target.Name + "：" + ex.Message);
			return false;
		}
	}

	private static void PluginHeaderPostfix(object __0, ref GUIContent __result)
	{
		if (__0 == null || string.IsNullOrEmpty(__result?.text) || !LocEngine.ConfigUiEnabled ||
			_pluginHeaderInfo?.GetValue(__0) is not BepInPlugin info ||
			!LocEngine.PluginNameOverrides.TryGetValue(info.GUID, out string name))
		{
			return;
		}

		string original = info.Name.TrimStart('!');
		if (original.Length != 0 && __result.text.StartsWith(original + " ", StringComparison.Ordinal))
		{
			__result = new GUIContent(__result) { text = name + __result.text.Substring(original.Length) };
		}
	}

	private static void DispNamePostfix(object __instance, ref string __result)
	{
		bool flag = CmStaticLocalizer.IsSettled(__instance);
		if ((!flag || !HasCjk(__result)) && !string.IsNullOrEmpty(__result))
		{
			bool flag2 = __result[0] == '!';
			string text = (flag2 ? __result.Substring(1) : __result);
			string guid = GuidOf(__instance);
			string section = ((_categoryGetter != null) ? (_categoryGetter.GetValue(__instance, null) as string) : null);
			string text2 = LocEngine.ConfigNameAtPath(guid, section, text) ?? LocEngine.ConfigName(guid, text);
			if (text2 == null && guid == SnapPointConfigText.PluginGuid &&
				_configEntryGetter?.DeclaringType.IsInstanceOfType(__instance) == true &&
				_configEntryGetter.GetValue(__instance) is ConfigEntryBase entry)
				text2 = SnapPointConfigText.TryTranslate(entry.Definition);
			if (string.IsNullOrEmpty(text2) & flag)
			{
				text2 = ProbeCached(__instance, text);
			}
			if (!string.IsNullOrEmpty(text2))
			{
				__result = (flag2 ? ("!" + text2) : text2);
			}
		}
	}

	private static bool HasCjk(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		foreach (char c in s)
		{
			if (c >= '⺀' && c <= '鿿')
			{
				return true;
			}
			if (c >= '豈' && c <= '\ufaff')
			{
				return true;
			}
			if (c >= '！' && c <= '｠')
			{
				return true;
			}
		}
		return false;
	}

	private static string ProbeCached(object entry, string body)
	{
		ProbeCacheEntry orCreateValue = ProbeCache.GetOrCreateValue(entry);
		if (orCreateValue.Epoch != LocEngine.CfgEpoch || !string.Equals(orCreateValue.Body, body, StringComparison.Ordinal))
		{
			orCreateValue.Epoch = LocEngine.CfgEpoch;
			orCreateValue.Body = body;
			orCreateValue.Cn = LocEngine.ProbeUnattributedForCm(body);
		}
		return orCreateValue.Cn;
	}

	private static void CategoryPostfix(object __instance, ref string __result)
	{
		if (!CmStaticLocalizer.IsSettled(__instance) && !string.IsNullOrEmpty(__result))
		{
			string text = LocEngine.ConfigSection(GuidOf(__instance), __result);
			if (!string.IsNullOrEmpty(text))
			{
				__result = text;
			}
		}
	}

	private static void DescriptionPostfix(object __instance, ref string __result)
	{
		if (!CmStaticLocalizer.IsSettled(__instance) && !string.IsNullOrEmpty(__result))
		{
			string guid = GuidOf(__instance);
			string section = ((_categoryGetter != null) ? (_categoryGetter.GetValue(__instance, null) as string) : null);
			string key = ((_getDispNameGetter != null) ? (_getDispNameGetter.GetValue(__instance, null) as string) : null);
			string text = LocEngine.ConfigDescriptionAtPath(guid, section, key) ?? LocEngine.ConfigDescription(guid, __result);
			if (!string.IsNullOrEmpty(text))
			{
				__result = text;
			}
			__result = LocEngine.BilingualizeDescription(guid, __result);
		}
	}

	private static void ContextPrefix(object __0, out (string Guid, ConfigDefinition Definition, bool SuppressImgui) __state)
	{
		__state = (_currentGuid, _currentDefinition, SuppressImgui);
		_currentGuid = GuidOf(__0);
		_currentDefinition = null;
		if (__0 != null && _configEntryGetter?.DeclaringType.IsInstanceOfType(__0) == true &&
			_configEntryGetter.GetValue(__0) is ConfigEntryBase entry)
		{
			_currentDefinition = entry.Definition;
		}
	}

	private static void ComboboxContextPrefix(object __0, out (string Guid, ConfigDefinition Definition, bool SuppressImgui) __state)
	{
		ContextPrefix(__0, out __state);
		SuppressImgui = true;
	}

	private static void ValueScopeFinalizer((string Guid, ConfigDefinition Definition, bool SuppressImgui) __state)
	{
		(_currentGuid, _currentDefinition, SuppressImgui) = __state;
	}

	private static string TranslateOption(string value)
	{
		if (_currentDefinition != null)
		{
			string scoped = LocEngine.ConfigValueAtPath(_currentGuid, _currentDefinition.Section, _currentDefinition.Key, value);
			if (!string.IsNullOrEmpty(scoped))
			{
				return scoped;
			}
		}
		return LocEngine.ConfigValue(_currentGuid, value);
	}

	private static void ValuePostfix(object __0, ref GUIContent __result)
	{
		if (__result == null || string.IsNullOrEmpty(_currentGuid))
		{
			return;
		}
		string text = __result.text;
		if (!string.IsNullOrEmpty(text))
		{
			string text2 = TranslateOption(text);
			if (text2 == null && __0 is Enum)
			{
				text2 = TranslateOption(__0.ToString());
			}
			if (!string.IsNullOrEmpty(text2))
			{
				__result.text = text2;
			}
		}
	}

	private static string GuidOf(object entry)
	{
		if (entry == null || _pluginInfoGetter == null)
		{
			return null;
		}
		try
		{
			return (!(_pluginInfoGetter.GetValue(entry, null) is BepInPlugin bepInPlugin)) ? null : bepInPlugin.GUID;
		}
		catch (Exception)
		{
			return null;
		}
	}
}
