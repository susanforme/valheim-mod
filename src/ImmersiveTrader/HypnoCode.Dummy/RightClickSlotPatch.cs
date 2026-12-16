using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
internal static class RightClickSlotPatch
{
	private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
	{
		if (!TrainingWindow.IsOpen || item == null || (object)grid != __instance.m_playerGrid)
		{
			return true;
		}
		if (!ZInput.GetKey(KeyCode.LeftControl) && !ZInput.GetKey(KeyCode.RightControl))
		{
			return true;
		}
		return !TrainingWindow.TryMoveToSlot(item);
	}
}
