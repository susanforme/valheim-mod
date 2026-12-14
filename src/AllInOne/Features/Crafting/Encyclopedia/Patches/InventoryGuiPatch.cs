using HarmonyLib;
using VNEI.UI;

namespace VNEI.Patches;

[HarmonyPatch]
public class InventoryGuiPatch
{
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateCraftingPanel))]
	[HarmonyPostfix]
	[HarmonyAfter("org.bepinex.plugins.jewelcrafting")]
	public static void UpdateCraftingPanelPatch()
	{
		if (!Plugin.Active || !Plugin.AttachToCrafting() || Plugin.IsAugaLoaded()) return;
		var handler = MainVneiHandler.Instance;
		if (handler.VneiTabActive) handler.SetTabActive();
		else handler.UpdateTabPosition();
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnTabCraftPressed))]
	[HarmonyPrefix]
	public static void OnTabCraftPressedPatch()
	{
		if (Plugin.Active && Plugin.AttachToCrafting() && !Plugin.IsAugaLoaded())
			MainVneiHandler.Instance.SetTabInactive();
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnTabUpgradePressed))]
	[HarmonyPrefix]
	private static void OnTabUpgradePressedPatch() => OnTabCraftPressedPatch();

	// A pin dialog can consume Hide. IsVisible also stays true for two frames
	// after a real close, so check the animator before the next SetupCrafting.
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
	[HarmonyPostfix]
	private static void AfterHide(InventoryGui __instance, bool __runOriginal)
	{
		if (__runOriginal) ResetClosedTab(__instance);
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
	[HarmonyPrefix]
	private static void BeforeShow(InventoryGui __instance) => ResetClosedTab(__instance);

	private static void ResetClosedTab(InventoryGui gui)
	{
		if (!Plugin.Active || !Plugin.AttachToCrafting() || gui != InventoryGui.instance ||
			!gui.m_animator || gui.m_animator.GetBool("visible")) return;
		if (Plugin.IsAugaLoaded()) MainVneiHandlerAuga.Instance.ReturnToDefault();
		else MainVneiHandler.Instance.ReturnToCrafting(gui);
	}
}
