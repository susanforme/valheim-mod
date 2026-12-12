using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class ShipyardGameplayText
{
    internal const string PluginGuid = "balrond.astafaraios.BalrondShipyard";
    private const string UseHint = "[<color=yellow><b>$KEY_Use</b></color>] ";

    private static readonly Dictionary<(string Type, string Method), string[]> DisplayLoads = new()
    {
        [("ShipyardStation", "RPC_ShipyardRespons")] = new[]
        {
            "Upgrade Added",
            "Wrong resource amount - failed to upgrade",
            "Cargo is empty",
            "Shipyard is in use",
            "No Ship in range",
            "There is no ship available for that upgrade",
            "Upgrade failed",
            "Upgrade was applied but resource consumption failed - check server log",
            "Something went wrong"
        },
        [("ShipyardStation", "GetLeverHoverText")] = new[] { UseHint + "Upgrade Ship" },
        [("AnchorSwitch", "GetHoverText")] = new[] { "m_name", "Drop Anchor", "Pull Anchor" },
        [("AnchorSwitch", "GetHoverName")] = new[] { "m_name" },
        [("ShipSwitch", "GetHoverText")] = new[] { "m_name", "Enable", "Disable" },
        [("ShipSwitch", "GetHoverName")] = new[] { "m_name" },
        [("ShipOwnerName", "GetHoverText")] = new[] { "(no name)", "\n" + UseHint + "Change Name" },
        [("ShipOwnerName", "GetHoverName")] = new[] { "Ship" },
        [("ShieldPainter", "GetHoverText")] = new[] { "m_name" },
        [("ShieldPainter", "GetHoverName")] = new[] { "m_name" },
        [("FishnetTrap", "OnHoverAddOre")] = new[] { "m_name", "m_addOreTooltip" }
    };

    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        var assembly = plugin.Instance.GetType().Assembly;
        var transpiler = new HarmonyMethod(typeof(ShipyardGameplayText), nameof(LocalizeDisplayLoads));
        foreach (var key in DisplayLoads.Keys)
        {
            var type = assembly.GetType("BalrondShipyard." + key.Type);
            if (type == null || AccessTools.DeclaredMethod(type, key.Method) is not { } method)
                continue;

            try
            {
                ValheimCNPlugin.HarmonyInstance.Patch(method, transpiler: transpiler);
            }
            catch (Exception ex)
            {
                ValheimCNPlugin.Warn($"造船厂界面汉化无法应用到 {key.Type}.{key.Method}：{ex.Message}");
            }
        }
    }

    private static IEnumerable<CodeInstruction> LocalizeDisplayLoads(
        IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var selected = DisplayLoads[(__originalMethod.DeclaringType.Name, __originalMethod.Name)];
        var translate = AccessTools.DeclaredMethod(typeof(ShipyardGameplayText), nameof(TranslateDisplayText));
        foreach (var instruction in instructions)
        {
            yield return instruction;

            // Translate before the label is concatenated or sent to the HUD. Leave RPC names and saved ship names alone.
            string source = instruction.opcode == OpCodes.Ldstr ? instruction.operand as string :
                instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo { FieldType: var fieldType } field &&
                fieldType == typeof(string) && field.DeclaringType == __originalMethod.DeclaringType ? field.Name : null;
            if (source != null && Array.IndexOf(selected, source) >= 0)
                yield return new CodeInstruction(OpCodes.Call, translate);
        }
    }

    private static string TranslateDisplayText(string text)
    {
        if (string.IsNullOrEmpty(text) || !LocEngine.ShouldTranslate() ||
            LocEngine.Get(PluginGuid) is not { Active: true } dictionary)
            return text;

        string source = text.Trim();
        if (!dictionary.GlobalExact.TryGetValue(source, out string translated) &&
            dictionary.PrefabText?.TryGetValue(source, out translated) != true)
            return text;
        if (string.IsNullOrWhiteSpace(translated))
            return text;

        int start = text.IndexOf(source, StringComparison.Ordinal);
        return text.Substring(0, start) + translated.Trim() + text.Substring(start + source.Length);
    }
}
