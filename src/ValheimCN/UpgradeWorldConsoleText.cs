using System;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(ZNet), "RPC_RemotePrint")]
internal static class UpgradeWorldConsoleText
{
    private const string PluginGuid = "upgrade_world";
    private const string GenerateResult = "method:UpgradeWorld.Generate.OnEnd";
    private const string LocationResult = "method:UpgradeWorld.LocationOperation.OnEnd";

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
        foreach (RegexRule rule in dictionary.LocalRegexes)
        {
            if (rule.Re == null || rule.Homes == null ||
                (Array.IndexOf(rule.Homes, GenerateResult) < 0 && Array.IndexOf(rule.Homes, LocationResult) < 0))
                continue;

            // The stock client prints these results after leaving the mod's call stack.
            var match = rule.Re.Match(text);
            if (match.Success && match.Index == 0 && match.Length == text.Length)
                return match.Result(rule.CleanReplacement());
        }

        return null;
    }
}
