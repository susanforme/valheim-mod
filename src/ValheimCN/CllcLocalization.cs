using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class CllcLocalization
{
    private const string PluginGuid = "org.bepinex.plugins.creaturelevelcontrol";
    private const string NativeKeyPrefix = "cllc_native_";
    private static FieldInfo instanceField;
    private static FieldInfo translationsField;
    private static FieldInfo languageField;
    private static bool installed;
    private static bool warned;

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
