using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ValheimCN;

internal static class ArmoryStorageText
{
    private const string Storage = "Storage";

    private static string GetTranslation(Container container)
    {
        if (container == null || container.m_name != Storage || container.name != "DwarvenChest")
            return null;

        string parentName = container.transform.parent?.name;
        if (parentName is not ("Armory_TW" or "Armory_TW(Clone)") || !LocEngine.ShouldTranslate() ||
            LocEngine.Get("Therzie.Armory") is not { Active: true } dictionary)
            return null;

        return dictionary.GlobalExact.TryGetValue(Storage, out string translation) ? translation : null;
    }

    [HarmonyPatch]
    private static class Hover
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(Container), nameof(Container.GetHoverText));
            yield return AccessTools.DeclaredMethod(typeof(Container), nameof(Container.GetHoverName));
        }

        private static void Postfix(Container __instance, ref string __result)
        {
            if (__result != null && __result.StartsWith(Storage, StringComparison.Ordinal) &&
                GetTranslation(__instance) is { } translation)
                __result = translation + __result.Substring(Storage.Length);
        }
    }

    [HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
    private static class InventoryTitle
    {
        private static void Postfix(InventoryGui __instance, Container ___m_currentContainer)
        {
            if (__instance.m_containerName != null && __instance.m_containerName.text == Storage &&
                GetTranslation(___m_currentContainer) is { } translation)
                __instance.m_containerName.text = translation;
        }
    }
}
