using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class CompendiumPatch
{
    private const string TraderGuid = "p0kahontazz.immersivetrader";
    private const string HeadingStart = "<color=orange>";
    private const string HeadingEnd = "</color>";
    private static bool traderInstalled;

    internal static void TryLateInstall()
    {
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
