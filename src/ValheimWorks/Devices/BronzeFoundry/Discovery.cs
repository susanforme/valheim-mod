using HarmonyLib;

namespace ValheimWorks;

[HarmonyPatch]
internal static class Discovery
{
    [HarmonyPostfix, HarmonyPatch(typeof(Player), "HaveRequirements", typeof(Piece), typeof(Player.RequirementMode))]
    private static void ValheimWorks_DiscoverDevice(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
    {
        // Leave CanBuild and CanAlmostBuild to the game's construction cost checks.
        if (mode != Player.RequirementMode.IsKnown || !piece) return;
        if (piece.m_name == "$vw_foundry")
        {
            __result = __instance.IsKnownMaterial(Assets.Copper.m_itemData.m_shared.m_name) &&
                __instance.IsKnownMaterial(Assets.Tin.m_itemData.m_shared.m_name);
            return;
        }
        if (piece.m_name == null || !piece.m_name.StartsWith("$vw_", System.StringComparison.Ordinal) ||
            !piece.TryGetComponent(out WorkshopStation station)) return;
        var recipes = Recipes.For(station.Kind);
        __result = false;
        for (int i = 0; i < recipes.Count; i++)
            if (Recipes.Known(__instance, recipes[i])) { __result = true; return; }
    }
}
