using ExtraSlots;
using HarmonyLib;
using SlotSettings = ExtraSlots.ExtraSlots;

namespace AllInOne.InventoryFeatures;

[HarmonyPatch(typeof(Inventory), nameof(Inventory.UpdateTotalWeight))]
internal static class SlotWeight
{
	internal static bool InPlayerInventory { get; private set; }

	// A bag can trigger a nested inventory calculation. Restore the outer context even on exceptions.
	internal static void Prefix(Inventory __instance, out bool __state)
	{
		__state = InPlayerInventory;
		InPlayerInventory = !__instance.m_temoraryInventory && __instance == Slots.PlayerInventory;
	}

	internal static void Finalizer(bool __state) => InPlayerInventory = __state;

	internal static float Factor(Slots.Slot slot, ItemDrop.ItemData item = null)
	{
		// A null item is the empty-slot tooltip. Invalid residents awaiting
		// relocation must never inherit the discount.
		if (slot.IsCoinSlot)
			return slot.IsActive && (item == null || slot.ItemFits(item)) ? 0f : 1f;
		if (slot.IsEquipmentSlot)
		{
			return SlotSettings.itemWeightFactorEquipmentSlots.Value;
		}
		if (slot.IsQuickSlot)
		{
			return SlotSettings.itemWeightFactorQuickSlots.Value;
		}
		if (slot.IsAmmoSlot)
		{
			return SlotSettings.itemWeightFactorAmmoSlots.Value;
		}
		if (slot.IsFoodSlot)
		{
			return SlotSettings.itemWeightFactorFoodSlots.Value;
		}
		if (slot.IsMiscSlot)
		{
			return SlotSettings.itemWeightFactorMiscSlots.Value;
		}
		return 1f;
	}
}
