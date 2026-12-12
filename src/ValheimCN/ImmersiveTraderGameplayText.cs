using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class ImmersiveTraderGameplayText
{
    private const string PluginGuid = "p0kahontazz.immersivetrader";
    private const string PanFuelCount = " (Wood ";
    private const string PanFuelPrompt = ")\n[<color=yellow><b>$KEY_Use</b></color>] $piece_smelter_add Wood";
    private static readonly Regex HoverName = new(
        @"^[^$\r\n]+?(?= \(|\[\d+\] (?: x\d+)?\r?\n| x\d+\r?\n|\r?\n)", RegexOptions.Compiled);

    private static Func<string, string> translateRootsName;
    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        var assembly = plugin.Instance.GetType().Assembly;
        var rootsNames = assembly.GetType("ImmersiveTrader.Roots.RootsNames");
        if (rootsNames != null && AccessTools.DeclaredMethod(rootsNames, "Translate", new[] { typeof(string) }) is { ReturnType: var returnType } translate &&
            returnType == typeof(string))
            translateRootsName = (Func<string, string>)translate.CreateDelegate(typeof(Func<string, string>));

        var transpiler = new HarmonyMethod(typeof(ImmersiveTraderGameplayText), nameof(TranslateDisplayLiterals));
        foreach (var (typeName, methodName) in new[]
        {
            ("ImmersiveTrader.Roots.PanFuelHoverPatch", "Prefix"),
            ("HypnoCode.Dummy.TrainingWindow", "Refresh"),
            ("ImmersiveTrader.Quests.QuestWindow", "AddDungeonRow"),
            ("HypnoCode.Sea.SeaIsland", "NameTheBiome"),
        })
        {
            if (assembly.GetType(typeName) is { } type && AccessTools.DeclaredMethod(type, methodName) is { } method)
                ValheimCNPlugin.HarmonyInstance.Patch(method, transpiler: transpiler);
        }
    }

    private static IEnumerable<CodeInstruction> TranslateDisplayLiterals(IEnumerable<CodeInstruction> instructions)
    {
        var translate = AccessTools.Method(typeof(ImmersiveTraderGameplayText), nameof(TranslateDisplayLiteral));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Ldstr && instruction.operand is
                (PanFuelCount or PanFuelPrompt or " players)" or " min" or " day" or " days" or "Corsair Cove"))
                yield return new CodeInstruction(OpCodes.Call, translate);
        }
    }

    private static string TranslateDisplayLiteral(string text)
    {
        if (!LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
            return text;

        // The pan already localizes the complete hover text, including the input and smelter tokens.
        if (text == PanFuelCount)
            return " ($item_wood ";
        if (text == PanFuelPrompt)
            return ")\n[<color=yellow><b>$KEY_Use</b></color>] $piece_smelter_add $item_wood";

        string translationKey = text switch
        {
            " players)" => "valheimcn_immersivetrader_training_players",
            " min" => "valheimcn_immersivetrader_training_minutes",
            " day" or " days" => "valheimcn_immersivetrader_cooldown_day",
            "Corsair Cove" => "valheimcn_immersivetrader_corsair_cove",
            _ => null,
        };
        return translationKey != null && dictionary.DeclaredTokens.TryGetValue(translationKey, out string translated)
            ? translated : text;
    }

    internal static string TranslateHoverName(string text)
    {
        if (translateRootsName == null || string.IsNullOrEmpty(text) || text[0] == '$' ||
            (text.IndexOf("$KEY_Use", StringComparison.Ordinal) < 0 &&
             text.IndexOf("$piece_plant_", StringComparison.Ordinal) < 0 &&
             text.IndexOf("\n$piece_noaccess", StringComparison.Ordinal) < 0) ||
            !LocEngine.ShouldTranslate())
            return text;

        // RootsNames only translates complete names. Keep the stack, growth status and input prompt for Valheim.
        var name = HoverName.Match(text);
        if (!name.Success)
            return text;

        string source = name.Value;
        string translated = translateRootsName(source);
        return translated == source ? text : translated + text.Substring(name.Length);
    }
}
