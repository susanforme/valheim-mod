using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ValheimCN;

internal static class ContainerStorageText
{
    private const string Storage = "Storage";
    private const string Cargo = "Cargo";
    private const string ArmoryGuid = "Therzie.Armory";
    private const string ShipyardGuid = "balrond.astafaraios.BalrondShipyard";
    private const string MyLittleUiGuid = "shudnal.MyLittleUI";

    private static string GetStorageTranslation(Container container)
    {
        if (LocEngine.Get(ShipyardGuid) is { Active: true } shipyard &&
            container.GetComponentInParent<Ship>() != null &&
            shipyard.DeclaredTokens.TryGetValue("valheimcn_ship_storage", out string cargo))
            return cargo;

        if (container.name != "DwarvenChest")
            return null;

        string parentName = container.transform.parent?.name;
        if (parentName is not ("Armory_TW" or "Armory_TW(Clone)") ||
            LocEngine.Get(ArmoryGuid) is not { Active: true } dictionary)
            return null;

        return dictionary.GlobalExact.TryGetValue(Storage, out string translation) ? translation : null;
    }

    private static string TranslateLabel(string text, Container container)
    {
        if (container == null || string.IsNullOrEmpty(text) || !LocEngine.ShouldTranslate())
            return text;

        int start = 0;
        while (start < text.Length && char.IsWhiteSpace(text[start]))
            start++;

        int end;
        if (container.name is ("CargoCrate_TW" or "CargoCrate_TW(Clone)") && (end = MatchLabel(text, start, Cargo)) >= 0 &&
            LocEngine.Get(ArmoryGuid) is { Active: true } armory &&
            armory.DeclaredTokens.TryGetValue("valheimcn_armory_cargo_crate", out string crateName))
            return text.Substring(0, start) + crateName + text.Substring(end);

        string source = null;
        end = MatchLabel(text, start, "Shipyard material storage");
        if (end >= 0)
            source = "Shipyard material storage";
        else if ((end = MatchLabel(text, start, "Dock Cargo")) >= 0)
            source = "Dock Cargo";
        else if ((end = MatchLabel(text, start, Cargo)) >= 0 &&
            (container.name is "piece_chest_cargo" or "piece_chest_cargo(Clone)" or "CargoCrate_0" or "CargoCrate_0(Clone)" ||
                container.GetComponentInParent<Ship>() != null))
            source = Cargo;

        if (source != null && LocEngine.Get(ShipyardGuid) is { Active: true } shipyard &&
            shipyard.PrefabText != null && shipyard.PrefabText.TryGetValue(source, out string cargoName))
            return text.Substring(0, start) + cargoName + text.Substring(end);

        if ((end = MatchLabel(text, start, Storage)) >= 0 && GetStorageTranslation(container) is { } translation)
            return text.Substring(0, start) + translation + text.Substring(end);

        return text;
    }

    private static int MatchLabel(string text, int start, string label)
    {
        int index = start;
        foreach (char expected in label)
        {
            if (index == text.Length)
                return -1;
            if (expected == ' ')
            {
                if (!char.IsWhiteSpace(text[index]))
                    return -1;
                do
                {
                    index++;
                }
                while (index < text.Length && char.IsWhiteSpace(text[index]));
                continue;
            }
            if (char.ToUpperInvariant(text[index++]) != char.ToUpperInvariant(expected))
                return -1;
        }

        return index == text.Length || char.IsWhiteSpace(text[index]) || text[index] is '(' or '（' or '<'
            ? index
            : -1;
    }

    private static string GetHoverLabel(Container container) => TranslateLabel(container.m_name, container);

    private static string TranslateHoverText(string text, Container container, ZNetView view)
    {
        if (container != null && !string.IsNullOrEmpty(text) && LocEngine.ShouldTranslate() &&
            LocEngine.IsPluginLoaded(MyLittleUiGuid) && view != null && view.IsValid())
        {
            string customName = view.GetZDO()?.GetString(ZDOVars.s_text, "");
            if (!string.IsNullOrEmpty(customName) && text.StartsWith(customName, StringComparison.Ordinal))
            {
                string source = container.m_name?.Trim();
                string translated = TranslateLabel(source, container);
                if (translated != source && TranslateParenthesizedLabel(text, customName, source, translated) is { } combined)
                    return combined;

                // MyLittleUI can show only the player name, followed by a slot count or an empty marker.
                if (IsCustomNameOnly(text, customName.Length))
                    return text;
            }
        }

        return TranslateLabel(text, container);
    }

    private static string TranslateParenthesizedLabel(string text, string customName, string source, string translated)
    {
        int start = customName.Length;
        if (start + 2 >= text.Length || text[start] != ' ' || text[start + 1] != '(')
            return null;

        start += 2;
        int close = text.IndexOf(')', start);
        if (close < 0)
            return null;

        string inside = text.Substring(start, close - start);
        if (inside.IndexOf('\n') >= 0 || inside.IndexOf('\r') >= 0)
            return null;

        string displayed = inside.Trim();
        string label = string.Join(" ", source.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        if (displayed.Length == 0 || MatchLabel(displayed, 0, label) != displayed.Length)
            return null;

        int labelStart = start + inside.IndexOf(displayed, StringComparison.Ordinal);
        return text.Substring(0, labelStart) + translated + text.Substring(labelStart + displayed.Length);
    }

    private static bool IsCustomNameOnly(string text, int end)
    {
        int lineEnd = end;
        while (lineEnd < text.Length && text[lineEnd] != '\r' && text[lineEnd] != '\n')
            lineEnd++;

        while (end < lineEnd && char.IsWhiteSpace(text[end]))
            end++;
        if (end == lineEnd)
            return true;

        // Empty markers are emitted in parentheses, while occupancy displays begin with a number.
        return text[end] == '(' && text[lineEnd - 1] == ')' || char.IsDigit(text[end]);
    }

    [HarmonyPatch]
    private static class Hover
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(Container), nameof(Container.GetHoverText));
            yield return AccessTools.DeclaredMethod(typeof(Container), nameof(Container.GetHoverName));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var name = AccessTools.DeclaredField(typeof(Container), nameof(Container.m_name));
            var getHoverLabel = AccessTools.DeclaredMethod(typeof(ContainerStorageText), nameof(GetHoverLabel));
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.LoadsField(name))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = getHoverLabel;
                }
                yield return instruction;
            }
        }

        [HarmonyAfter(MyLittleUiGuid)]
        private static void Postfix(Container __instance, MethodBase __originalMethod, ZNetView ___m_nview, ref string __result) =>
            __result = __originalMethod.Name == nameof(Container.GetHoverText)
                ? TranslateHoverText(__result, __instance, ___m_nview)
                : TranslateLabel(__result, __instance);
    }

    [HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
    private static class InventoryTitle
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // The inventory retains its constructor name, independently of Container.m_name.
            var getName = AccessTools.DeclaredMethod(typeof(Inventory), nameof(Inventory.GetName));
            var currentContainer = AccessTools.DeclaredField(typeof(InventoryGui), "m_currentContainer");
            var translate = AccessTools.DeclaredMethod(typeof(ContainerStorageText), nameof(TranslateLabel));
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (instruction.Calls(getName))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, currentContainer);
                    yield return new CodeInstruction(OpCodes.Call, translate);
                }
            }
        }

        [HarmonyAfter(MyLittleUiGuid)]
        private static void Postfix(InventoryGui __instance, Container ___m_currentContainer)
        {
            if (__instance.m_containerName == null)
                return;

            string text = __instance.m_containerName.text;
            string translated = TranslateLabel(text, ___m_currentContainer);
            if (translated != text)
                __instance.m_containerName.text = translated;
        }
    }
}
