using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class CllcLocalization
{
    private const string PluginGuid = "org.bepinex.plugins.creaturelevelcontrol";
    private const string NativeKeyPrefix = "cllc_native_";
    private static readonly HashSet<string> EditorHeadings = new(StringComparer.Ordinal)
    {
        "There are errors in your ",
        " config:\n",
        "Found some warnings while parsing your ",
        " config. These are not critical, but results may be unexpected.\n",
        "The syntax of your ",
        " config is invalid, parsing failed:\n"
    };
    private static FieldInfo instanceField;
    private static FieldInfo translationsField;
    private static FieldInfo languageField;
    private static Localization englishAliasTable;
    private static bool installed;
    private static bool warned;

    internal static bool IsEnglishAliasTable(Localization locale, Localization gameLocale)
    {
        // CLLC builds its YAML aliases from both the display locale and a separate English table.
        // Checking the backing singleton avoids starting the game's language loader from this hook.
        if (ReferenceEquals(locale, gameLocale))
            return false;
        if (englishAliasTable == null && Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) &&
            plugin.Instance != null)
            englishAliasTable = AccessTools.DeclaredField(plugin.Instance.GetType(), "englishLocalization")
                ?.GetValue(null) as Localization;
        return englishAliasTable != null && ReferenceEquals(locale, englishAliasTable);
    }

    internal static void TryLateInstall()
    {
        if (installed || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) ||
            plugin.Instance == null || LocEngine.Get(PluginGuid) is not { Active: true })
            return;

        installed = true;
        try
        {
            var wrapper = plugin.Instance.GetType().Assembly.GetType("CreatureLevelControl.LocalizationWrapper", true);
            instanceField = AccessTools.DeclaredField(wrapper, "instance");
            translationsField = AccessTools.DeclaredField(wrapper, "translations");
            languageField = AccessTools.DeclaredField(wrapper, "language");
            var loadLanguage = AccessTools.DeclaredMethod(wrapper, "LoadLanguage", new[] { typeof(string) });
            if (instanceField == null || translationsField == null || languageField == null || loadLanguage == null)
                throw new MissingMemberException(wrapper.FullName, "LoadLanguage / translations");

            ValheimCNPlugin.HarmonyInstance.Patch(loadLanguage, postfix:
                new HarmonyMethod(typeof(CllcLocalization), nameof(FillMissingTranslations)));
            FillMissingTranslations();
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }

        try
        {
            var editor = AccessTools.DeclaredMethod(plugin.Instance.GetType(), "yamlWindowDrawer", new[] { typeof(int) });
            if (editor != null)
                ValheimCNPlugin.HarmonyInstance.Patch(editor, transpiler:
                    new HarmonyMethod(typeof(CllcLocalization), nameof(TranslateEditorHeadings)));
        }
        catch (Exception ex)
        {
            ValheimCNPlugin.Warn("未能翻译生物等级与战利品控制的配置编辑器提示：" + ex.Message);
        }
    }

    private static IEnumerable<CodeInstruction> TranslateEditorHeadings(IEnumerable<CodeInstruction> instructions)
    {
        var translate = AccessTools.DeclaredMethod(typeof(CllcLocalization), nameof(TranslateEditorHeading));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string text && EditorHeadings.Contains(text))
                yield return new CodeInstruction(OpCodes.Call, translate);
        }
    }

    private static string TranslateEditorHeading(string text)
    {
        // The editor assembles these headings around literal file names and parser output.
        if (LocEngine.ShouldTranslate() && LocEngine.Get(PluginGuid) is { Active: true } dictionary &&
            (dictionary.LocalExact.TryGetValue(text, out string translated) || dictionary.GlobalExact.TryGetValue(text, out translated)))
            return translated;
        return text;
    }

    private static void FillMissingTranslations()
    {
        try
        {
            var instance = instanceField.GetValue(null);
            if (instance == null || !string.Equals(languageField.GetValue(instance) as string, "Chinese", StringComparison.Ordinal) ||
                !LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } dictionary ||
                translationsField.GetValue(instance) is not Dictionary<string, string> translations)
                return;

            AddNativeEntries(translations, dictionary.DeclaredTokens);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void AddNativeEntries(Dictionary<string, string> translations, Dictionary<string, string> entries)
    {
        // CLLC uses this same locale to render and parse creature and boss names.
        foreach (var entry in entries)
        {
            if (!entry.Key.StartsWith(NativeKeyPrefix, StringComparison.Ordinal))
                continue;

            string key = entry.Key.Substring(NativeKeyPrefix.Length);
            if (!translations.ContainsKey(key))
                translations.Add(key, entry.Value);
        }
    }

    private static void WarnOnce(Exception exception)
    {
        if (warned)
            return;

        warned = true;
        ValheimCNPlugin.Warn("未能补齐生物等级与战利品控制的中文语言表：" + exception.Message);
    }
}
