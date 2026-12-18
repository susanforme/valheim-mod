using System;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class ShrineGameplayText
{
    private const string Guid = "warpalicious.More_World_Locations_AIO";
    private static bool attempted;

    internal static void TryLateInstall()
    {
        if (attempted || !Chainloader.PluginInfos.TryGetValue(Guid, out var plugin) || !plugin.Instance) return;
        attempted = true;
        var type = plugin.Instance.GetType().Assembly.GetType("More_World_Locations_AIO.Shrines.Shrine");
        if (type == null || AccessTools.DeclaredMethod(type, "GetHoverText") is not { } method) return;
        try
        {
            ValheimCNPlugin.HarmonyInstance.Patch(method,
                postfix: new HarmonyMethod(typeof(ShrineGameplayText), nameof(ValheimCN_LocalizeShrine)));
        }
        catch (Exception ex) { ValheimCNPlugin.Warn($"Shrine hover text patch failed: {ex.Message}"); }
    }

    [HarmonyPostfix]
    private static void ValheimCN_LocalizeShrine(ref string __result)
    {
        if (string.IsNullOrEmpty(__result) || !LocEngine.ShouldTranslate() ||
            LocEngine.Get(Guid) is not { Active: true } dict) return;

        string Translate(string text) =>
            dict.GlobalExact.TryGetValue(text, out var value) || dict.LocalExact.TryGetValue(text, out value)
                ? value : text;

        // The game has already localized the binding and item. Only replace MWL's labels.
        var lines = __result.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("[", StringComparison.Ordinal))
                lines[i] = line.Replace("] Sacrifice ", Translate("] Sacrifice "));
            else if (line.StartsWith("Duration: <color=orange>", StringComparison.Ordinal))
                lines[i] = line.Replace("Duration: <color=orange>", Translate("Duration: <color=orange>"))
                    .Replace(" min</color>", Translate(" min</color>"));
            else
            {
                int split = line.IndexOf(": ", StringComparison.Ordinal);
                lines[i] = split < 0 ? Translate(line) : Translate(line.Substring(0, split)) + line.Substring(split);
            }
        }
        __result = string.Join("\n", lines);
    }
}
