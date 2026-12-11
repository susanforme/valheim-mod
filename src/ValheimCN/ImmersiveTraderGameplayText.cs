using System;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class ImmersiveTraderGameplayText
{
    private const string PluginGuid = "p0kahontazz.immersivetrader";
    private static readonly Regex HoverName = new(
        @"^[^$\r\n]+?(?= \(|\[\d+\] (?: x\d+)?\r?\n| x\d+\r?\n|\r?\n)", RegexOptions.Compiled);

    private static Func<string, string> translateRootsName;
    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        var rootsNames = plugin.Instance.GetType().Assembly.GetType("ImmersiveTrader.Roots.RootsNames");
        if (rootsNames != null && AccessTools.DeclaredMethod(rootsNames, "Translate", new[] { typeof(string) }) is { ReturnType: var returnType } translate &&
            returnType == typeof(string))
            translateRootsName = (Func<string, string>)translate.CreateDelegate(typeof(Func<string, string>));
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
