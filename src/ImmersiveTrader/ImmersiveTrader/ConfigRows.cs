using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ConfigRows
{
	internal const int Step = 20;

	private const int FontSize = 11;

	private static readonly Color[] HeaderColours = new Color[4]
	{
		new Color(1f, 0.62f, 0.2f),
		new Color(0.5f, 0.76f, 1f),
		new Color(0.58f, 0.9f, 0.45f),
		new Color(0.74f, 0.74f, 0.74f)
	};

	private static readonly Color AboutColour = new Color(0.72f, 0.72f, 0.72f);

	private static readonly Dictionary<ConfigEntryBase, int> Indents = new Dictionary<ConfigEntryBase, int>();

	private static readonly HashSet<ConfigEntryBase> Bare = new HashSet<ConfigEntryBase>();

	private static readonly GUIStyle?[] headers = new GUIStyle[4];

	private static GUIStyle? about;

	private static ConfigFile? file;

	private static PropertyInfo? entryOf;

	private static PropertyInfo? left;

	private static PropertyInfo? right;

	internal static void Indent(ConfigEntryBase entry, int pixels)
	{
		Indents[entry] = pixels;
	}

	internal static void NoAbout(ConfigEntryBase entry)
	{
		Bare.Add(entry);
	}

	internal static void Start(ConfigFile config, Type manager)
	{
		file = config;
		MethodInfo methodInfo = AccessTools.Method(manager, "DrawSingleSetting");
		MethodInfo methodInfo2 = AccessTools.Method(manager, "DrawSettingName");
		Type type = manager.Assembly.GetType("ConfigurationManager.ConfigSettingEntry");
		entryOf = ((type != null) ? AccessTools.Property(type, "Entry") : null);
		left = AccessTools.Property(manager, "LeftColumnWidth");
		right = AccessTools.Property(manager, "RightColumnWidth");
		if (methodInfo == null || methodInfo2 == null || entryOf == null || left == null || right == null)
		{
			Plugin.Log.LogWarning("Config: this config manager draws its rows differently; the indents and descriptions are off.");
			return;
		}
		Harmony harmony = new Harmony("p0kahontazz.immersivetrader");
		harmony.Patch(methodInfo2, new HarmonyMethod(typeof(ConfigRows), "NameBefore"), null, null, new HarmonyMethod(typeof(ConfigRows), "NameAfter"), null);
		harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(ConfigRows), "RowAfter"));
	}

	internal static GUIStyle Header(int level)
	{
		level = Mathf.Clamp(level, 0, HeaderColours.Length - 1);
		GUIStyle gUIStyle = headers[level];
		if (gUIStyle != null)
		{
			return gUIStyle;
		}
		gUIStyle = new GUIStyle(GUI.skin.button);
		Color color = HeaderColours[level];
		GUIStyleState normal = gUIStyle.normal;
		GUIStyleState hover = gUIStyle.hover;
		GUIStyleState active = gUIStyle.active;
		Color color2 = (gUIStyle.focused.textColor = color);
		Color color4 = (active.textColor = color2);
		Color textColor = (hover.textColor = color4);
		normal.textColor = textColor;
		return headers[level] = gUIStyle;
	}

	private static ConfigEntryBase? Ours(object setting)
	{
		if (entryOf == null || setting == null || !entryOf.DeclaringType.IsInstanceOfType(setting))
		{
			return null;
		}
		if (!(entryOf.GetValue(setting, null) is ConfigEntryBase configEntryBase) || configEntryBase.ConfigFile != file)
		{
			return null;
		}
		return configEntryBase;
	}

	private static void NameBefore(object __instance, object __0, out int __state)
	{
		__state = 0;
		ConfigEntryBase configEntryBase = Ours(__0);
		if (configEntryBase != null && Indents.TryGetValue(configEntryBase, out var value) && value > 0 && (configEntryBase.Description.Tags.Length == 0 || !(configEntryBase.Description.Tags[0] is ConfigurationManagerAttributes { HideSettingName: var hideSettingName }) || !(hideSettingName ?? false)))
		{
			int num = (__state = (int)left.GetValue(__instance, null));
			GUILayout.Space(value);
			left.SetValue(__instance, Mathf.Max(60, num - value), null);
		}
	}

	private static void NameAfter(object __instance, int __state)
	{
		if (__state > 0)
		{
			left.SetValue(__instance, __state, null);
		}
	}

	private static void RowAfter(object __instance, object __0)
	{
		ConfigEntryBase configEntryBase = Ours(__0);
		if (configEntryBase == null || Bare.Contains(configEntryBase))
		{
			return;
		}
		string text = configEntryBase.Description?.Description ?? string.Empty;
		if (text.Length != 0)
		{
			Indents.TryGetValue(configEntryBase, out var value);
			int num = (int)left.GetValue(__instance, null) + (int)right.GetValue(__instance, null) + 60;
			GUILayout.BeginHorizontal();
			if (value > 0)
			{
				GUILayout.Space(value);
			}
			About(text, Mathf.Max(120, num - value));
			GUILayout.EndHorizontal();
		}
	}

	internal static void About(string text, int width = 0)
	{
		text = Tr.T(text);
		if (about == null)
		{
			about = new GUIStyle(GUI.skin.label)
			{
				fontSize = 11,
				wordWrap = true
			};
			about.normal.textColor = AboutColour;
			about.margin = new RectOffset(about.margin.left, about.margin.right, 0, 4);
		}
		if (width > 0)
		{
			GUILayout.Label(text, about, GUILayout.MaxWidth(width), GUILayout.ExpandWidth(expand: true));
		}
		else
		{
			GUILayout.Label(text, about, GUILayout.ExpandWidth(expand: true));
		}
	}
}
