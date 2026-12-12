using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class ConfigManagerDisplayPatch
{
	private const string PluginGuid = "_shudnal.ConfigurationManager";
	private const string ManagerTypeName = "ConfigurationManager.ConfigurationManager";
	private static readonly MethodInfo ValueGetter = typeof(ConfigEntry<string>).GetProperty(nameof(ConfigEntry<string>.Value)).GetGetMethod();
	private static readonly MethodInfo DisplayValue = AccessTools.Method(typeof(ConfigManagerDisplayPatch), nameof(ReadDisplayValue));
	private static readonly Dictionary<string, string[]> DisplayMethods = new()
	{
		[ManagerTypeName] = new[]
		{
			"OnGUI", "CalculateSettingsColumnsWidth", "DrawSplitView", "DrawListView", "DrawWindowHeader", "DrawSearchBox", "DrawSettingName"
		},
		["ConfigurationManager.ConfigFilesEditor"] = new[]
		{
			"OnGUI", "DrawFilters", "DrawSearchBox", "DrawContentButtons", "DrawFileNameField", "RenameActiveFile",
			"DrawDirectoriesMenu", "IsValidJSON", "IsValidYAML"
		},
		["ConfigurationManager.SettingEditWindow"] = new[]
		{
			"DrawWindow", "GetValueRepresentation", "DrawMenuButtons", "DrawSettingValue", "DrawRangeField", "DrawEditableList",
			"DrawBoolField", "DrawKeyCode", "DrawKeyboardShortcut", "DrawVector", "DrawHexField"
		},
		["ConfigurationManager.SettingFieldDrawer"] = new[] { "DrawBoolField", "DrawKeyCode", "DrawKeyboardShortcut" }
	};

	internal static void Install(Harmony harmony, Type managerType)
	{
		if (managerType == null)
			return;

		var transpiler = new HarmonyMethod(typeof(ConfigManagerDisplayPatch), nameof(TranslateDisplayReads));
		foreach (var displayType in DisplayMethods)
		{
			var type = managerType.Assembly.GetType(displayType.Key);
			if (type == null)
				continue;

			foreach (var method in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
			{
				if (Array.IndexOf(displayType.Value, method.Name) < 0 &&
					!method.Name.StartsWith("<DrawDefaultButton>g__DrawResetButton|", StringComparison.Ordinal))
					continue;
				try
				{
					harmony.Patch(method, transpiler: transpiler);
				}
				catch (Exception ex)
				{
					ValheimCNPlugin.Warn("配置管理器界面汉化跳过 " + method.Name + "：" + ex.Message);
				}
			}
		}

		var fieldDrawer = managerType.Assembly.GetType("ConfigurationManager.SettingFieldDrawer");
		var optionContent = fieldDrawer == null ? null : AccessTools.DeclaredMethod(fieldDrawer, "ObjectToGuiContent", new[] { typeof(object) });
		if (optionContent?.ReturnType == typeof(GUIContent))
			harmony.Patch(optionContent, postfix: new HarmonyMethod(typeof(ConfigManagerDisplayPatch), nameof(TranslateNullOption)));
	}

	private static void TranslateNullOption(object __0, GUIContent __result)
	{
		if (__0 == null && __result?.text == "NULL" && LocEngine.ConfigUiEnabled &&
			LocEngine.Get(PluginGuid) is { Active: true } dictionary && dictionary.TranslateGlobal(__result.text) is string text)
		{
			__result.text = text;
		}
	}

	private static IEnumerable<CodeInstruction> TranslateDisplayReads(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		CodeInstruction previous = null;
		foreach (var instruction in instructions)
		{
			if (instruction.opcode == OpCodes.Callvirt && Equals(instruction.operand, ValueGetter) &&
				previous?.opcode == OpCodes.Ldsfld && previous.operand is FieldInfo field &&
				field.FieldType == typeof(ConfigEntry<string>) && field.DeclaringType.FullName == ManagerTypeName &&
				field.DeclaringType.Assembly == original.DeclaringType.Assembly)
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = DisplayValue;
			}
			yield return instruction;
			previous = instruction;
		}
	}

	// Translate read results used by the UI without writing ConfigEntry.Value or changing its default.
	private static string ReadDisplayValue(ConfigEntry<string> entry)
	{
		string value = entry.Value;
		if (entry.Definition.Section.StartsWith("Text - ", StringComparison.Ordinal) &&
			string.Equals(value, entry.DefaultValue as string, StringComparison.Ordinal))
		{
			return LocEngine.ConfigValue(PluginGuid, value) ?? value;
		}
		return value;
	}
}
