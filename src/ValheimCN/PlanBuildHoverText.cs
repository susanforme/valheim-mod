using System;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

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
    private static Dropdown terrainShape;
    private static Dropdown terrainPaint;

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

        var terrainDialog = assembly.GetType("PlanBuild.Blueprints.TerrainModGUI");
        if (terrainDialog != null && AccessTools.DeclaredMethod(terrainDialog, "Show") is { } show &&
            AccessTools.DeclaredField(terrainDialog, "Shape")?.FieldType == typeof(Dropdown) &&
            AccessTools.DeclaredField(terrainDialog, "Paint")?.FieldType == typeof(Dropdown))
            ValheimCNPlugin.HarmonyInstance.Patch(show, postfix: new HarmonyMethod(typeof(PlanBuildHoverText), nameof(TranslateTerrainCaptions)));
    }

    private static void TranslateTerrainCaptions(Dropdown ___Shape, Dropdown ___Paint)
    {
        terrainShape = ___Shape;
        terrainPaint = ___Paint;
        TranslateTerrainCaption(___Shape);
        TranslateTerrainCaption(___Paint);
    }

    private static ModDictionary GetTerrainDictionary(Dropdown dropdown) =>
        IsTerrainDropdown(dropdown) && LocEngine.ShouldTranslate() &&
        LocEngine.Get(PluginGuid) is { Active: true } dictionary ? dictionary : null;

    private static bool IsTerrainDropdown(Dropdown dropdown) =>
        dropdown != null && (dropdown == terrainShape || dropdown == terrainPaint);

    private static void TranslateTerrainCaption(Dropdown dropdown)
    {
        // The selected option can still show the serialized prefab caption. Keep option text for blueprint I/O.
        if (IsTerrainDropdown(dropdown) && dropdown.captionText != null &&
            dropdown.value >= 0 && dropdown.value < dropdown.options.Count &&
            dropdown.options[dropdown.value]?.text is { Length: > 0 } source)
            dropdown.captionText.text = GetTerrainDictionary(dropdown) is { } dictionary &&
                dictionary.GlobalExact.TryGetValue(source, out string translated) ? translated : source;
    }

    [HarmonyPatch(typeof(Dropdown), nameof(Dropdown.RefreshShownValue))]
    private static class TerrainCaption
    {
        private static void Postfix(Dropdown __instance) => TranslateTerrainCaption(__instance);
    }

    [HarmonyPatch(typeof(Dropdown), nameof(Dropdown.Show))]
    private static class TerrainOptions
    {
        private static void Postfix(Dropdown __instance, GameObject ___m_Dropdown)
        {
            if (___m_Dropdown == null || GetTerrainDictionary(__instance) is not { } dictionary)
                return;

            foreach (Text label in ___m_Dropdown.GetComponentsInChildren<Text>())
                if (!string.IsNullOrEmpty(label.text) && dictionary.GlobalExact.TryGetValue(label.text, out string translated))
                    label.text = translated;
        }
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
            // PlanBuild caches both labels while constructing the planned prefab.
            if (words is { Length: 1 } && text is ("$item_plan_piece_name" or "$item_plan_piece_description") &&
                !string.IsNullOrEmpty(words[0]) && LocEngine.ShouldTranslate() &&
                LocEngine.Get(PluginGuid) is { Active: true } &&
                LocEngine.Get("p0kahontazz.immersivetrader") is { Active: true, PrefabText: { } pieces } &&
                pieces.TryGetValue(words[0], out string name))
            {
                words[0] = name;
                return;
            }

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
