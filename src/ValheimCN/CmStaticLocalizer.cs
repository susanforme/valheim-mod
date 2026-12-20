using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class CmStaticLocalizer
{
	private sealed class ReferenceComparer : IEqualityComparer<object>
	{
		internal static readonly ReferenceComparer Instance = new ReferenceComparer();

		public new bool Equals(object x, object y)
		{
			return x == y;
		}

		public int GetHashCode(object obj)
		{
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	private static bool _applied;

	private static FieldInfo _allSettingsField;

	private static Type _entryBaseType;

	private static PropertyInfo _pluginInfoGetter;

	private static MethodInfo _getDispName;

	private static MethodInfo _setDispName;

	private static MethodInfo _getCategory;

	private static MethodInfo _setCategory;

	private static MethodInfo _getDescription;

	private static MethodInfo _setDescription;

	internal static int WrittenCount;

	private static readonly HashSet<object> Settled = new HashSet<object>(ReferenceComparer.Instance);

	private static int _settledEpoch = -1;

	private static Type _managerType;

	private static object _managerInstance;

	internal static bool Applied => _applied;

	internal static bool IsSettled(object entry)
	{
		if (entry == null)
		{
			return false;
		}
		if (_settledEpoch != LocEngine.CfgEpoch)
		{
			Settled.Clear();
			_settledEpoch = LocEngine.CfgEpoch;
		}
		return Settled.Contains(entry);
	}

	private static void MarkSettled(object entry)
	{
		if (entry != null)
		{
			if (_settledEpoch != LocEngine.CfgEpoch)
			{
				IsSettled(entry);
			}
			Settled.Add(entry);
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
			Type type = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
			_entryBaseType = AccessTools.TypeByName("ConfigurationManager.SettingEntryBase");
			if (type == null || _entryBaseType == null)
			{
				return;
			}
			_managerType = type;
			if (!Bind(_entryBaseType, BindingFlags.Instance | BindingFlags.NonPublic, BindingFlags.Instance | BindingFlags.Public))
			{
				return;
			}
			_pluginInfoGetter = _entryBaseType.GetProperty("PluginInfo", BindingFlags.Instance | BindingFlags.Public);
			_allSettingsField = AccessTools.Field(type, "_allSettings");
			MethodInfo methodInfo = AccessTools.Method(type, "RebuildFilteredSettingList");
			if (!(_allSettingsField == null) && !(methodInfo == null) && !(_pluginInfoGetter == null))
			{
				harmony.Patch(methodInfo, null, null, null, new HarmonyMethod(AccessTools.Method(typeof(CmStaticLocalizer), "RewriteFinalizer")), null);
				PropertyInfo propertyInfo = AccessTools.Property(type, "DisplayingWindow");
				if (propertyInfo != null && propertyInfo.CanWrite)
				{
					harmony.Patch(propertyInfo.GetSetMethod(nonPublic: true), new HarmonyMethod(AccessTools.Method(typeof(CmStaticLocalizer), "OnDisplayingWindowChanged")));
				}
				_applied = true;
				ValheimCNPlugin.Log("已挂载配置界面静态回写（每条设置只译一次，之后静默）。");
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("配置界面静态回写挂载失败（不影响逐帧兜底）：" + ex.Message);
		}
	}

	private static bool Bind(Type t, BindingFlags priv, BindingFlags pub)
	{
		_getDispName = t.GetMethod("get_DispName", pub);
		_setDispName = t.GetMethod("set_DispName", priv);
		_getCategory = t.GetMethod("get_Category", pub);
		_setCategory = t.GetMethod("set_Category", priv);
		_getDescription = t.GetMethod("get_Description", pub);
		_setDescription = t.GetMethod("set_Description", priv);
		if (_getDispName != null && _setDispName != null && _getCategory != null && _setCategory != null && _getDescription != null)
		{
			return _setDescription != null;
		}
		return false;
	}

	private static void OnDisplayingWindowChanged()
	{
		try
		{
			LocEngine.RefreshActiveStateNow();
		}
		catch (Exception)
		{
		}
	}

	private static void RewriteFinalizer(object __instance, Exception __exception)
	{
		if (__exception != null || __instance == null || !LocEngine.ConfigUiEnabled)
		{
			return;
		}
		try
		{
			if (!(_allSettingsField.GetValue(__instance) is IEnumerable enumerable))
			{
				return;
			}
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					try
					{
						RewriteOne(item);
					}
					catch (Exception)
					{
						Settled.Remove(item);
					}
				}
			}
		}
		catch (Exception ex2)
		{
			ValheimCNPlugin.Warn("配置界面静态回写跳过本批：" + ex2.Message);
		}
	}

	private static void RewriteOne(object entry)
	{
		if (_entryBaseType == null || !_entryBaseType.IsInstanceOfType(entry))
		{
			return;
		}
		string text = GuidOf(entry);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string section = _getCategory.Invoke(entry, null) as string;
		string text2 = _getDispName.Invoke(entry, null) as string;
		TrySwap(entry, _getCategory, _setCategory, text, LocEngine.ConfigSection);
		if (!string.IsNullOrEmpty(text2) && ContainsAsciiLetter(text2))
		{
			bool flag = text2[0] == '!';
			string text3 = (flag ? text2.Substring(1) : text2);
			if (ContainsAsciiLetter(text3))
			{
				string text4 = LocEngine.ConfigNameAtPath(text, section, text3) ?? LocEngine.ConfigName(text, text3);
				if (!string.IsNullOrEmpty(text4))
				{
					text4 = LocEngine.SanitizeOutput(text3, text4);
					if (!string.IsNullOrEmpty(text4))
					{
						_setDispName.Invoke(entry, new object[1] { flag ? ("!" + text4) : text4 });
						WrittenCount++;
					}
				}
			}
		}
		// Read the original description before the getter fallback translates it.
		MarkSettled(entry);
		string text5 = _getDescription.Invoke(entry, null) as string;
		if (!string.IsNullOrEmpty(text5))
		{
			string text6 = null;
			if (!string.IsNullOrEmpty(text2))
			{
				text6 = ((text2[0] == '!') ? text2.Substring(1) : text2);
			}
			string text7 = (string.IsNullOrEmpty(text6) ? null : LocEngine.ConfigDescriptionAtPath(text, section, text6)) ?? LocEngine.ConfigDescription(text, text5);
			if (!string.IsNullOrEmpty(text7))
			{
				text7 = LocEngine.SanitizeOutput(text5, text7);
				if (!string.IsNullOrEmpty(text7))
				{
					_setDescription.Invoke(entry, new object[1] { LocEngine.BilingualizeDescription(text, text7) });
					WrittenCount++;
				}
			}
		}
	}

	private static void TrySwap(object entry, MethodInfo getter, MethodInfo setter, string guid, Func<string, string, string> translate)
	{
		string text = getter.Invoke(entry, null) as string;
		if (string.IsNullOrEmpty(text) || !ContainsAsciiLetter(text))
		{
			return;
		}
		string text2 = translate(guid, text);
		if (!string.IsNullOrEmpty(text2))
		{
			text2 = LocEngine.SanitizeOutput(text, text2);
			if (!string.IsNullOrEmpty(text2))
			{
				setter.Invoke(entry, new object[1] { text2 });
				WrittenCount++;
			}
		}
	}

	private static string GuidOf(object entry)
	{
		try
		{
			return (!(_pluginInfoGetter.GetValue(entry, null) is BepInPlugin bepInPlugin)) ? null : bepInPlugin.GUID;
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static void ForceListRebuild()
	{
		try
		{
			Type managerType = _managerType;
			if (managerType == null)
			{
				return;
			}
			FieldInfo fieldInfo = AccessTools.Field(managerType, "searchText");
			if (fieldInfo == null)
			{
				return;
			}
			object obj = _managerInstance;
			if (obj == null)
			{
				obj = FindManagerInstance(managerType);
				if (obj == null)
				{
					return;
				}
				_managerInstance = obj;
			}
			string text = (fieldInfo.GetValue(obj) as string) ?? string.Empty;
			fieldInfo.SetValue(obj, (text.Length > 0) ? string.Empty : (text + " "));
		}
		catch (Exception)
		{
		}
	}

	private static object FindManagerInstance(Type manager)
	{
		try
		{
			UnityEngine.Object obj = UnityEngine.Object.FindFirstObjectByType(manager);
			return (obj == null) ? null : obj;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static bool ContainsAsciiLetter(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		foreach (char c in s)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				return true;
			}
		}
		return false;
	}
}
