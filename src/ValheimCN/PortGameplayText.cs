using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class PortGameplayText
{
    private const string Guid = "warpalicious.More_World_Locations_AIO";
    private static bool attempted;

    internal static void TryLateInstall()
    {
        if (attempted || !Chainloader.PluginInfos.TryGetValue(Guid, out var plugin) || !plugin.Instance) return;
        attempted = true;
        var assembly = plugin.Instance.GetType().Assembly;
        var label = new HarmonyMethod(typeof(PortGameplayText), nameof(ValheimCN_PortLabel));
        var pin = new HarmonyMethod(typeof(PortGameplayText), nameof(ValheimCN_PortNameLoads));

        void Patch(string type, string method, HarmonyMethod prefix = null, HarmonyMethod postfix = null,
            HarmonyMethod transpiler = null)
        {
            try
            {
                var owner = assembly.GetType("More_World_Locations_AIO." + type, true);
                var target = AccessTools.DeclaredMethod(owner, method) ?? throw new MissingMethodException(type, method);
                ValheimCNPlugin.HarmonyInstance.Patch(target, prefix, postfix, transpiler);
            }
            catch (Exception ex)
            {
                ValheimCNPlugin.Warn($"Port localization failed for {type}.{method}: {ex.Message}");
            }
        }

        Patch("PortUI", "SetTopic", label);
        Patch("PortUI", "SetMainButtonText", label);
        Patch("PortUI+Tab", "SetLabel", label);
        Patch("PortUI+Tab", "SetTooltip", label);
        Patch("PortUI+TempListItem", "SetLabel", label);
        Patch("PortUI+RightPanel", "SetName", label);
        Patch("PortUI+RightPanel", "SetBodyText", label);
        Patch("ControllerHints", "Localize", label);
        Patch("Shipment", "FormatTime", postfix: new HarmonyMethod(typeof(PortGameplayText), nameof(ValheimCN_ShipmentTime)));
        Patch("PortUI", "OnMapButton", transpiler: pin);
        Patch("PortMap", "AddPins", transpiler: pin);
        Patch("PortMap", "RequestTeleport", transpiler: pin);
    }

    // These three UI paths bypass the label setters. Only translate the copy read for
    // the temporary pin or confirmation dialog. Never change PortID, the ZDO or the shipment.
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ValheimCN_PortNameLoads(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var translate = AccessTools.DeclaredMethod(typeof(PortGameplayText), nameof(DisplayName));
        int count = 0;
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo { Name: "Name" } field &&
                field.FieldType == typeof(string) &&
                field.DeclaringType.FullName == "More_World_Locations_AIO.ShipmentManager+PortID")
            {
                yield return new CodeInstruction(OpCodes.Call, translate);
                count++;
            }
        }
        if (count == 0)
            ValheimCNPlugin.Warn($"No port name load found in {__originalMethod.Name}.");
    }

    private static ModDictionary ActiveDictionary() =>
        LocEngine.ShouldTranslate() && LocEngine.Get(Guid) is { Active: true } dict ? dict : null;

    private static string DisplayName(string name) => ActiveDictionary()?.PortNames?.Translate(name) ?? name;

    [HarmonyPrefix]
    private static void ValheimCN_PortLabel(ref string __0)
    {
        if (!string.IsNullOrEmpty(__0) && ActiveDictionary() is { } dict)
            __0 = Translate(__0, dict);
    }

    // MWL mixes literal headings, localization tokens and generated names in one tooltip.
    private static readonly Regex Parts = new(
        @"\$(?:label_|msg_|hint_|tooltip_|MWL_PortName_)[a-zA-Z0-9_]+|(?m:^Shipments(?= \())|" +
        @"(?:\A|(?<=★ )|(?<=<color=orange>))[a-zA-Z]{6,20}(?=\z|</color>|  <color=)|(?<=\d)m(?=\)|</color>)",
        RegexOptions.CultureInvariant);

    internal static string Translate(string text, ModDictionary dict)
    {
        // The tutorial uses singular English captions even when the tab uses a plural token.
        if (text == "Introduction") return dict.DeclaredTokens["valheimcn_mwl_intro"];
        if (text == "Shipment") return dict.DeclaredTokens["label_shipment"];
        if (text == "Delivery") return dict.DeclaredTokens["label_delivery"];
        if (dict.GlobalExact.TryGetValue(text, out var exact)) return exact;
        return Parts.Replace(text, match =>
        {
            string value = match.Value;
            if (value.StartsWith("$MWL_PortName_", StringComparison.Ordinal) &&
                dict.GlobalExact.TryGetValue(value, out var legacy)) return legacy;
            if (value[0] == '$' && dict.DeclaredTokens.TryGetValue(value.Substring(1), out var token)) return token;
            if (value == "m") return dict.DeclaredTokens["valheimcn_mwl_metres"];
            if (value == "Shipments") return dict.DeclaredTokens["label_shipment"];
            return dict.PortNames?.Translate(value) ?? value;
        });
    }

    private static readonly Regex Duration = new(@"~([\d.,]+) days \((.*)\)|([0-9]+)([hms])");

    [HarmonyPostfix]
    private static void ValheimCN_ShipmentTime(ref string __result)
    {
        if (!string.IsNullOrEmpty(__result) && ActiveDictionary() is { } dict)
            __result = TranslateTime(__result, dict);
    }

    internal static string TranslateTime(string text, ModDictionary dict) => Duration.Replace(text, match =>
        match.Groups[1].Success
            ? string.Format(dict.DeclaredTokens["valheimcn_mwl_days"], match.Groups[1].Value,
                TranslateTime(match.Groups[2].Value, dict))
            : match.Groups[3].Value + dict.DeclaredTokens["valheimcn_mwl_time_" + match.Groups[4].Value]);
}

internal sealed class PortNames
{
    public Dictionary<string, string> Prefixes { get; set; }
    public Dictionary<string, string> Middles { get; set; }
    public Dictionary<string, string> Suffixes { get; set; }

    internal string Translate(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        string key = name.ToLowerInvariant();
        if (key == "elderenstand") key = "elderenstrand";
        foreach (var prefix in Prefixes)
        {
            if (!key.StartsWith(prefix.Key, StringComparison.Ordinal)) continue;
            foreach (var suffix in Suffixes)
            {
                int length = key.Length - prefix.Key.Length - suffix.Key.Length;
                if (length < 0 || !key.EndsWith(suffix.Key, StringComparison.Ordinal)) continue;
                if (length == 0) return prefix.Value + suffix.Value;
                if (Middles.TryGetValue(key.Substring(prefix.Key.Length, length), out var middle))
                    return prefix.Value + middle + suffix.Value;
            }
        }
        return name;
    }
}
