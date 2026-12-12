using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCN;

internal static class ModDisplayText
{
	private const string MyLittleUiGuid = "shudnal.MyLittleUI";
	private const string MyDirtyHoeGuid = "MagicMike.MyDirtyHoe";
	private const string ExtraSlotsGuid = "shudnal.ExtraSlots";
	private const string RangeFormat = "Range: {0} to {1}";
	private static readonly HashSet<(string Guid, string Method)> Attempted = new();
	private static string cachedFuzzyTranslation;
	private static string[] translatedFuzzyPeriods;

	internal static void TryLateInstall()
	{
		Patch(MyLittleUiGuid, "MyLittleUI.InfoBlocks", "GetTimeString", nameof(LocalizeFuzzyPeriods));
		Patch(MyDirtyHoeGuid, "MagicMike.ModSettings.SettingsPanel", "ShowDescription", nameof(LocalizeSettingRange));
		Patch(ExtraSlotsGuid, "ExtraSlots.Compatibility.PathOfValheimanCompat+SkillsView", "UpdateLabel", nameof(LocalizeSkillLabel));
		const string taming = "meldurson.LetMeTameYou";
		const string hover = "LetMeTameYou.BetterTameHover";
		Patch(taming, hover, "GetTamingText", nameof(TamingDisplayText.LocalizeHover), typeof(TamingDisplayText));
		Patch(taming, hover, "GetPregStats", nameof(TamingDisplayText.LocalizeHover), typeof(TamingDisplayText));
		Patch(taming, hover, "GetCloseInstances", nameof(TamingDisplayText.LocalizeHover), typeof(TamingDisplayText));
		Patch(taming, "LetMeTameYou.TameManager", "SpawnMini", nameof(TamingDisplayText.LocalizeOffspringName), typeof(TamingDisplayText));
	}

	private static void Patch(string guid, string typeName, string methodName, string transpiler, Type owner = null)
	{
		if (Attempted.Contains((guid, methodName)) ||
			!Chainloader.PluginInfos.TryGetValue(guid, out var plugin) || plugin.Instance == null)
			return;

		Attempted.Add((guid, methodName));
		try
		{
			var type = plugin.Instance.GetType().Assembly.GetType(typeName);
			if (type != null && AccessTools.DeclaredMethod(type, methodName) is { } method)
				ValheimCNPlugin.HarmonyInstance.Patch(method, transpiler: new HarmonyMethod(owner ?? typeof(ModDisplayText), transpiler));
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn($"未能应用 {guid} 的界面汉化 {methodName}：{ex.Message}");
		}
	}

	private static IEnumerable<CodeInstruction> LocalizeFuzzyPeriods(
		IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
	{
		var entry = __originalMethod.DeclaringType.Assembly.GetType("MyLittleUI.MyLittleUI")?.GetField(
			"clockFuzzy", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		var readPeriod = AccessTools.DeclaredMethod(typeof(ModDisplayText), nameof(ReadFuzzyPeriod));
		foreach (var instruction in instructions)
		{
			// This method's two string-array reads are the only exits from the fuzzy clock branch.
			if (entry?.FieldType == typeof(ConfigEntry<string>) && instruction.opcode == OpCodes.Ldelem_Ref)
			{
				yield return new CodeInstruction(OpCodes.Ldsfld, entry).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
				yield return new CodeInstruction(OpCodes.Call, readPeriod);
			}
			else
				yield return instruction;
		}
	}

	private static string ReadFuzzyPeriod(string[] periods, int index, ConfigEntry<string> entry)
	{
		string original = periods[index];
		if (!LocEngine.ShouldTranslate() || entry?.DefaultValue is not string defaults ||
			entry.Value != defaults || LocEngine.Get(MyLittleUiGuid) is not { Active: true } dictionary ||
			!dictionary.GlobalExact.TryGetValue(defaults, out string translated))
			return original;

		if (cachedFuzzyTranslation != translated)
		{
			cachedFuzzyTranslation = translated;
			translatedFuzzyPeriods = translated.Split(',');
		}

		return translatedFuzzyPeriods.Length == periods.Length && !string.IsNullOrWhiteSpace(translatedFuzzyPeriods[index])
			? translatedFuzzyPeriods[index]
			: original;
	}

	private static IEnumerable<CodeInstruction> LocalizeSettingRange(IEnumerable<CodeInstruction> instructions)
	{
		var concat = AccessTools.DeclaredMethod(typeof(string), nameof(string.Concat),
			new[] { typeof(string), typeof(string), typeof(string), typeof(string) });
		var translate = AccessTools.DeclaredMethod(typeof(ModDisplayText), nameof(FormatSettingRange));
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(concat))
				instruction.operand = translate;
			yield return instruction;
		}
	}

	private static string FormatSettingRange(string label, string minimum, string separator, string maximum)
	{
		if (label == "Range: " && separator == " to " && LocEngine.ShouldTranslate() &&
			LocEngine.Get(MyDirtyHoeGuid) is { Active: true } dictionary &&
			dictionary.GlobalExact.TryGetValue(RangeFormat, out string translated))
			return translated.Replace("{0}", minimum ?? "").Replace("{1}", maximum ?? "");

		return string.Concat(label, minimum, separator, maximum);
	}

	private static IEnumerable<CodeInstruction> LocalizeSkillLabel(IEnumerable<CodeInstruction> instructions)
	{
		var translate = AccessTools.DeclaredMethod(typeof(ModDisplayText), nameof(TranslateSkillLabel));
		foreach (var instruction in instructions)
		{
			yield return instruction;
			if (instruction.opcode == OpCodes.Ldstr && Equals(instruction.operand, "Skills"))
				yield return new CodeInstruction(OpCodes.Call, translate);
		}
	}

	private static string TranslateSkillLabel(string original) => LocEngine.ShouldTranslate()
		? Localization.instance?.Localize("$inventory_skills") ?? original
		: original;
}
