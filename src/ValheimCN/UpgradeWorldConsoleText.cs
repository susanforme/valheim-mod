using System;
using System.Collections.Generic;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(ZNet), "RPC_RemotePrint")]
internal static class UpgradeWorldConsoleText
{
    private const string PluginGuid = "upgrade_world";
    private const string LoggedResult = "Output written to the log file instead of the console";
    private static readonly HashSet<string> CompletionMethods = new(StringComparer.Ordinal)
    {
        "method:UpgradeWorld.Generate.OnEnd",
        "method:UpgradeWorld.LocationOperation.OnEnd",
        "method:UpgradeWorld.AddVegetation.OnEnd",
        "method:UpgradeWorld.RemoveVegetation.OnEnd",
        "method:UpgradeWorld.ResetVegetation.OnEnd"
    };

    private static void Prefix(ZNet __instance, ZRpc rpc, string text)
    {
        if (rpc == null || rpc != __instance.GetServerRPC() || string.IsNullOrEmpty(text) || !LocEngine.ShouldTranslate() ||
            LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
            return;

        if (TranslateCompletion(dictionary, text) is string translated)
            TextApiPatches.RememberConsoleDisplay(text, translated);
    }

    private static string TranslateCompletion(ModDictionary dictionary, string text)
    {
        if (text == LoggedResult && dictionary.GlobalExact.TryGetValue(text, out string logged))
            return logged;

        foreach (RegexRule rule in dictionary.LocalRegexes)
        {
            if (rule.Re == null || rule.Homes == null || !Array.Exists(rule.Homes, CompletionMethods.Contains))
                continue;

            // The stock client prints these results after leaving the mod's call stack.
            var match = rule.Re.Match(text);
            if (match.Success && match.Index == 0 && match.Length == text.Length)
                return match.Result(rule.CleanReplacement());
        }

        return null;
    }
}
