using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch]
internal static class OdinArchitectGateText
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> ValheimCN_GateHoverMethods()
    {
        yield return typeof(Door).GetMethod(nameof(Door.GetHoverName), Type.EmptyTypes);
        yield return typeof(Door).GetMethod(nameof(Door.GetHoverText), Type.EmptyTypes);
    }

    [HarmonyPostfix]
    private static void ValheimCN_LocalizeGate(Door __instance, ref string __result)
    {
        // OdinArchitect sets the Piece token but leaves the Door label as plain text.
        const string label = "Gate";
        if (string.IsNullOrEmpty(__result) ||
            (__result != label && !__result.StartsWith(label + "\n", StringComparison.Ordinal)) ||
            __instance.name is not ("wooden_gate_1" or "wooden_gate_1(Clone)") ||
            !LocEngine.ShouldTranslate() ||
            LocEngine.Get("Raelaziel.OdinArchitect") is not { Active: true } dictionary ||
            !dictionary.DeclaredTokens.TryGetValue("wooden_gate_1", out string name))
            return;

        __result = name + __result.Substring(label.Length);
    }
}
