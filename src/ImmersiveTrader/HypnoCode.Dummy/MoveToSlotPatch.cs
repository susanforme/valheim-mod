using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
internal static class MoveToSlotPatch
{
	private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, InventoryGrid.Modifier mod)
	{
		if (!TrainingWindow.IsOpen || mod != InventoryGrid.Modifier.Move || item == null || (object)grid != __instance.m_playerGrid)
		{
			return true;
		}
		return !TrainingWindow.TryMoveToSlot(item);
	}
}
