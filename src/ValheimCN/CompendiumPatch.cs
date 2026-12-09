using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class CompendiumPatch
{
    private const string ZenGuid = "ZenDragon.Zen.ModLib";
    private const string TraderGuid = "p0kahontazz.immersivetrader";
    private const string HeadingStart = "<color=orange>";
    private const string HeadingEnd = "</color>";
    private static readonly Regex ZenAnnotations = new(@"\s*(\([^)]*\)|\[[^\]]*\])");
    private static bool zenInstalled;
    private static bool traderInstalled;

    internal static void TryLateInstall()
    {
        if (!zenInstalled && Chainloader.PluginInfos.TryGetValue(ZenGuid, out var zen) && zen.Instance != null)
        {
            zenInstalled = true;
            try
            {
                var help = zen.Instance.GetType().Assembly.GetType("Zen.Lib.HelpInfo");
                var format = help?.GetMethod("Format", new[] { typeof(string), typeof(string), typeof(string), typeof(bool), typeof(bool) });
                if (format != null)
                    ValheimCNPlugin.HarmonyInstance.Patch(format, prefix: new HarmonyMethod(typeof(CompendiumPatch), nameof(TranslateZenHelp)));
            }
            catch (Exception ex)
            {
                ValheimCNPlugin.Warn("未能启用 Zen 概要汉化：" + ex.Message);
            }
        }

        if (!traderInstalled && Chainloader.PluginInfos.TryGetValue(TraderGuid, out var trader) && trader.Instance != null)
        {
            traderInstalled = true;
            try
            {
                var compendium = trader.Instance.GetType().Assembly.GetType("ImmersiveTrader.Compendium");
                var pages = compendium?.GetMethod("Pages", BindingFlags.Static | BindingFlags.NonPublic);
                if (pages?.ReturnType == typeof(List<KeyValuePair<string, string>>))
                    ValheimCNPlugin.HarmonyInstance.Patch(pages, postfix: new HarmonyMethod(typeof(CompendiumPatch), nameof(TranslateTraderPages)));
            }
            catch (Exception ex)
            {
                ValheimCNPlugin.Warn("未能启用沉浸式商人概要汉化：" + ex.Message);
            }
        }
    }

    private static void TranslateZenHelp(ref string __0, ref string __1, bool __3, bool __4)
    {
        if (!LocEngine.ShouldTranslate() || __0 == null || __1 == null)
            return;

        // Zen formats markup, settings and line breaks together. Translate its text before it does.
        string description = (__3 ? ZenAnnotations.Replace(__1, "") : __1).Trim();
        if (__4)
            description = description.Replace("\r\n", " ").Replace('\n', ' ');
        string heading = __0;
        string translated = null;
        foreach (var dictionary in LocEngine.Dictionaries)
        {
            if (!dictionary.Active || dictionary.TargetGuid?.StartsWith("ZenDragon.", StringComparison.OrdinalIgnoreCase) != true)
                continue;
            string match = Exact(dictionary, description) ?? Exact(dictionary, __1) ??
                dictionary.TranslateWholeConfigMaps(__1);
            if (match == null)
                continue;
            if (translated != null && translated != match)
                return;
            translated = match;
            heading = Exact(dictionary, __0) ?? dictionary.TranslateWholeConfigMaps(__0) ?? heading;
        }
        var zen = LocEngine.Get(ZenGuid);
        __0 = heading == __0 && zen?.Active == true ? Exact(zen, __0) ?? __0 : heading;
        __1 = translated ?? __1;
    }

    private static void TranslateTraderPages(bool __0, ref List<KeyValuePair<string, string>> __result)
    {
        if (__0 || !LocEngine.ShouldTranslate() || LocEngine.Get(TraderGuid) is not { Active: true } dictionary)
            return;

        // Keep the trader's cached source intact and translate before it inserts live settings.
        var pages = new List<KeyValuePair<string, string>>(__result.Count);
        foreach (var page in __result)
        {
            string[] lines = page.Value.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.StartsWith(HeadingStart, StringComparison.Ordinal) && line.EndsWith(HeadingEnd, StringComparison.Ordinal))
                {
                    string title = line.Substring(HeadingStart.Length, line.Length - HeadingStart.Length - HeadingEnd.Length);
                    lines[i] = HeadingStart + WikiLine(dictionary, title) + HeadingEnd;
                }
                else
                    lines[i] = WikiLine(dictionary, line);
            }
            pages.Add(new KeyValuePair<string, string>(WikiLine(dictionary, page.Key), string.Join("\n", lines)));
        }
        __result = pages;
    }

    private static string Exact(ModDictionary dictionary, string text) =>
        dictionary.GlobalExact.TryGetValue(text, out string translated) ? translated : null;

    private static string WikiLine(ModDictionary dictionary, string text) =>
        Exact(dictionary, "wiki::" + text) ?? Exact(dictionary, text) ?? text;
}
