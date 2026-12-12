using System;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class PlanBuildHoverText
{
    private const string PluginGuid = "marcopogo.PlanBuild";
    private const string Prefix = "Planned ";
    private const string TitleToken = "$item_plan_piece_name";
    private const string GridHint = "Toggle grid";
    private const string BuildKey = @"(?<key>[A-Za-z_][A-Za-z0-9_]*)";
    private const string PlanSuffix = @"[ \t]*(?:（(?:规划|设计)）|\((?:Plan|规划|设计)\))";
    private static readonly Regex UnresolvedTitle = new(
        @"\A(?:\$" + BuildKey + PlanSuffix + @"|\[" + BuildKey + PlanSuffix + @"[ \t]*\]|\[" + BuildKey + @"\]" + PlanSuffix + @")[ \t]*\z",
        RegexOptions.CultureInvariant);
    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        var assembly = plugin.Instance.GetType().Assembly;
        var type = assembly.GetType("PlanBuild.Plans.PlanPiece");
        if (type != null && AccessTools.DeclaredMethod(type, "GetHoverName") is { } method)
            ValheimCNPlugin.HarmonyInstance.Patch(method, postfix: new HarmonyMethod(typeof(PlanBuildHoverText), nameof(TranslateName)));

        var odinLevel = assembly.GetType("PlanBuild.Plans.OdinLevel");
        if (odinLevel != null && AccessTools.DeclaredMethod(odinLevel, "GetHoverText") is { } hoverText)
            ValheimCNPlugin.HarmonyInstance.Patch(hoverText, postfix: new HarmonyMethod(typeof(PlanBuildHoverText), nameof(TranslateGridHint)));
    }

    private static void TranslateName(ref string __result)
    {
        if (__result == null || !__result.StartsWith(Prefix, StringComparison.Ordinal) ||
            !LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } ||
            Localization.instance is not { } localization)
            return;

        string name = localization.Localize(__result.Substring(Prefix.Length));
        __result = localization.Localize(TitleToken, name);
    }

    private static void TranslateGridHint(ref string __result)
    {
        if (__result != null && __result.EndsWith(" " + GridHint, StringComparison.Ordinal) &&
            LocEngine.ShouldTranslate() && LocEngine.Get(PluginGuid) is { Active: true } dictionary &&
            dictionary.DeclaredTokens.TryGetValue("valheimcn_planbuild_toggle_grid", out string translated))
            __result = __result.Substring(0, __result.Length - GridHint.Length) + translated;
    }

    [HarmonyPatch(typeof(Localization), "Localize", typeof(string), typeof(string[]))]
    private static class BlueprintConfirmation
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(string text, string[] words)
        {
            if (words is not { Length: 2 } ||
                text is not ("$gui_bpmarket_savebp" or "$gui_bpmarket_transferbp" or "$gui_bpmarket_deletebp") ||
                !LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
                return;

            string label = words[0] switch
            {
                "Local" => "gui_bpmarket_localblueprints",
                "Temporary" => "gui_bpmarket_clipboardblueprints",
                "Server" => "gui_bpmarket_serverblueprints",
                _ => null
            };
            if (label != null && dictionary.DeclaredTokens.TryGetValue(label, out string translated))
                words[0] = translated;
        }
    }

    internal static string TryTranslateTitle(string text)
    {
        if (!LocEngine.ShouldTranslate() || LocEngine.Get(PluginGuid) is not { Active: true } ||
            Localization.instance is not { } localization)
            return null;

        return ResolveTitle(text, localization.Localize);
    }

    internal static string ResolveTitle(string text, Func<string, string> localize)
    {
        if (string.IsNullOrEmpty(text) || text[0] is not ('$' or '['))
            return null;

        // Valheim can include the suffix in the missing key when it follows a token without an ASCII separator.
        Match match = UnresolvedTitle.Match(text);
        if (!match.Success)
            return null;

        string key = match.Groups["key"].Value;
        string token = "$" + key;
        string name = localize(token);
        if (string.IsNullOrEmpty(name) || name == token || name == "[" + key + "]")
            return null;

        return name + "（规划）";
    }
}
