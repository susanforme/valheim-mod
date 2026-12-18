using HarmonyLib;

namespace AllInOne;

// InventoryGui.Hide leaves the station attached until the next player update.
// Tab can reopen the inventory before that update, even after the station was removed.
[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
internal static class StationSession
{
    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static void AllInOne_BeginInventory(int activeGroup)
    {
        var player = Player.m_localPlayer;
        if (!player) return;
        var station = player.GetCurrentCraftingStation();
        // CraftingStation.Interact opens group 3. Tab and ordinary containers open other groups.
        if (activeGroup == 3 && station && station.isActiveAndEnabled && station.InUseDistance(player)) return;
        // SetCraftingStation compares Unity objects and skips a destroyed station that compares equal to null.
        player.m_currentStation = null;
        // Otherwise Player will close the newly opened inventory when it ends the old animation.
        if (!player.m_inCraftingStation) return;
        player.m_inCraftingStation = false;
        if (player.m_zanim) player.m_zanim.SetInt("crafting", 0);
    }
}
