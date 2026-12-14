using HarmonyLib;
using VNEI.UI;

namespace VNEI.Patches;

[HarmonyPatch]
public class InventoryGuiPatch
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateCraftingPanel")]
	[HarmonyPostfix]
	[HarmonyAfter(new string[] { "org.bepinex.plugins.jewelcrafting" })]
	public static void UpdateCraftingPanelPatch()
	{
		if (Plugin.Active && Plugin.AttachToCrafting() && !Plugin.IsAugaLoaded())
		{
			MainVneiHandler.Instance.UpdateTabPosition();
			if (MainVneiHandler.Instance.VneiTabActive)
			{
				MainVneiHandler.Instance.SetTabActive();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnTabCraftPressed")]
	[HarmonyPatch(typeof(InventoryGui), "OnTabUpgradePressed")]
	[HarmonyPrefix]
	public static void OnTabCraftPressedPatch()
	{
		if (Plugin.Active && Plugin.AttachToCrafting() && !Plugin.IsAugaLoaded())
		{
			MainVneiHandler.Instance.SetTabInactive();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupCrafting")]
	[HarmonyPostfix]
	[HarmonyAfter(new string[] { "org.bepinex.plugins.jewelcrafting" })]
	public static void SetupCraftingPatch()
	{
		if (Plugin.Active && Plugin.AttachToCrafting() && !Plugin.IsAugaLoaded() && MainVneiHandler.Instance.VneiTabActive)
		{
			MainVneiHandler.Instance.SetTabActive();
		}
	}
}
