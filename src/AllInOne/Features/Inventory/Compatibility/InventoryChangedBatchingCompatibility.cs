using ExtraSlots;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class InventoryChangedBatchingCompatibility
{
	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class Inventory_Changed_ClearExtraSlotsCacheImmediately
	{
		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance)
		{
			if (__instance == Slots.PlayerInventory)
			{
				Slots.ClearCachedItems();
			}
		}
	}
}
