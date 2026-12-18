using HarmonyLib;

namespace AllInOne.Recipes;

// Drive both quantity selectors through the game's single native batch. The multiplier
// stays set through the final-frame container handoff and all DoCrafting callbacks.
[HarmonyPatch(typeof(InventoryGui))]
internal static class NativeBatch
{
	private static InventoryGui active;
	private static int originalAmount;
	private static float originalDuration;

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(nameof(InventoryGui.OnCraftPressed))]
	private static bool AllInOne_BeginBatch(InventoryGui __instance, bool __runOriginal)
	{
		var gui = __instance;
		if (!__runOriginal || !Settings.Ready || gui != InventoryGui.instance || !gui.InCraftTab() ||
			gui.m_selectedRecipe.ItemData != null || !gui.m_selectedRecipe.Recipe || gui.m_touchMultiCrafting ||
			ZInput.GetButton("AltPlace") || ZInput.GetButton("JoyLStick")) return true;
		if (gui.m_craftTimer >= 0f) return false;
		int runs = CraftQueue.SelectedAmount;
		if (runs <= 1) return true;
		var recipe = gui.m_selectedRecipe.Recipe;
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || runs > 100) return false;
		if (recipe.m_requireOnlyOneIngredient &&
			player.GetFirstRequiredItem(player.GetInventory(), recipe, 1, out _, out _, runs) == null ||
			!player.NoCostCheat() && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost) &&
			!player.HaveRequirements(recipe, false, 1, runs))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return false;
		}
		active = gui;
		originalAmount = gui.m_multiCraftAmount;
		originalDuration = gui.m_multiCraftDuration;
		gui.m_multiCraftAmount = runs;
		gui.m_multiCraftDuration = gui.m_craftDuration;
		gui.m_touchMultiCrafting = true;
		return true;
	}

	[HarmonyFinalizer, HarmonyPatch(nameof(InventoryGui.OnCraftPressed))]
	private static void AllInOne_CheckBatchStart(InventoryGui __instance, System.Exception __exception) =>
		AllInOne_FinishBatch(__instance, __exception);

	[HarmonyFinalizer, HarmonyPatch(nameof(InventoryGui.UpdateRecipe))]
	private static void AllInOne_FinishBatch(InventoryGui __instance, System.Exception __exception)
	{
		if (__exception != null || __instance.m_craftTimer < 0f) Restore(__instance);
	}

	[HarmonyPostfix, HarmonyPatch(nameof(InventoryGui.OnCraftCancelPressed))]
	private static void AllInOne_CancelBatch(InventoryGui __instance) => Restore(__instance);

	private static void Restore(InventoryGui gui)
	{
		if (active != gui) return;
		active = null;
		gui.m_multiCraftAmount = originalAmount;
		gui.m_multiCraftDuration = originalDuration;
		gui.m_touchMultiCrafting = gui.m_multiCrafting = false;
		CraftQueue.Cancel();
	}
}
