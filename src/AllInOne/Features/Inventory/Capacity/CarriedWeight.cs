using AllInOne.InventoryFeatures;
using ExtraSlots;
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetWeight))]
internal static class Patch_ItemWeight
{
	[HarmonyPostfix]
	private static void AllInOne_CarriedWeight(ItemDrop.ItemData __instance, int stackOverride, ref float __result)
	{
		if (!Settings.Ready) return;
		// Item overrides apply only to the bag itself. Its contents already have their own rules.
		int amount = stackOverride >= 0 ? stackOverride : __instance.m_stack;
		__result = BackpackRuntime.WithContents(__instance, __result + InventorySize.WeightAdjustment(__instance) * amount);
		if (!SlotWeight.InPlayerInventory) return;
		if (LightenedSlots.IsRowAffected(__instance.m_gridPos.y))
			__result *= LightenedSlots.WeightFactor;
		else if (Slots.GetItemSlot(__instance) is { } slot)
			__result *= SlotWeight.Factor(slot, __instance);
	}
}
