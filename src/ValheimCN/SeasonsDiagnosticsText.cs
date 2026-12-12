using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class SeasonsDiagnosticsText
{
    private const string PluginGuid = "shudnal.Seasons";
    private const string SnowHeader = "\n\n<size=70%><color=#ABDCEF>Seasons diagnostics</color>\n";

    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        var assembly = plugin.Instance.GetType().Assembly;
        var transpiler = new HarmonyMethod(typeof(SeasonsDiagnosticsText), nameof(LocalizeDiagnostics));
        foreach (var target in new[]
        {
            (Type: "SeasonalSnowDiagnostics", Method: "AppendHover"),
            (Type: "SeasonalSnowController", Method: "ReadSnowDiagnostics"),
            (Type: "CharacterExtentions_FrozenOceanSliding", Method: "ReadSlidingDiagnostics")
        })
        {
            var type = assembly.GetType("Seasons." + target.Type);
            if (type == null || AccessTools.DeclaredMethod(type, target.Method) is not { } method)
                continue;

            try
            {
                ValheimCNPlugin.HarmonyInstance.Patch(method, transpiler: transpiler);
            }
            catch (Exception ex)
            {
                ValheimCNPlugin.Warn($"Seasons 诊断汉化无法应用到 {target.Type}.{target.Method}：{ex.Message}");
            }
        }
    }

    private static IEnumerable<CodeInstruction> LocalizeDiagnostics(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var translate = AccessTools.DeclaredMethod(typeof(SeasonsDiagnosticsText), nameof(TranslateLiteral));
        var translateState = AccessTools.DeclaredMethod(typeof(SeasonsDiagnosticsText), nameof(TranslateState));
        bool snowHover = __originalMethod.Name == "AppendHover";

        foreach (CodeInstruction instruction in instructions)
        {
            yield return instruction;

            // AppendHover uses the same header to find, remove and write its diagnostic block.
            if (instruction.opcode == OpCodes.Ldstr && (!snowHover || Equals(instruction.operand, SnowHeader)))
                yield return new CodeInstruction(OpCodes.Call, translate);
            else if (!snowHover && instruction.opcode == OpCodes.Box && instruction.operand is Type type &&
                (type == typeof(bool) || type.DeclaringType == __originalMethod.DeclaringType && type.Name is ("SlideMode" or "SlideReason")))
                yield return new CodeInstruction(OpCodes.Call, translateState);
        }
    }

    private static string TranslateLiteral(string text)
    {
        return LocEngine.ShouldTranslate() && LocEngine.Get(PluginGuid) is { Active: true } dictionary &&
            dictionary.GlobalExact.TryGetValue(text, out string translated) ? translated : text;
    }

    private static object TranslateState(object value)
    {
        string text = value.ToString();
        string translated = TranslateLiteral(text);
        return translated == text ? value : translated;
    }
}
