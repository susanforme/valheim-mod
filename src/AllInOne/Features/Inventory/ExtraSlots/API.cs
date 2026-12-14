using System;
using System.Collections.Generic;
using System.Linq;
using ExtraSlots.Compatibility;
using ExtraSlots.HotBars;

namespace ExtraSlots;

public static class API
{
	public static bool IsReady() => ExtraSlots.instance != null && !ExtraSlots.IsDedicated && SlotSession.Ready;

	public const string DeferredInventoryCustomDataKey = AllInOne.SaveKeys.ExtraSlotsDeferredInventory;

	public const int DeferredInventoryEnvelopeVersion = 1;

	public static List<Slots.Slot> GetExtraSlots()
	{
		return Slots.slots.ToList();
	}

	public static List<Slots.Slot> GetEquipmentSlots()
	{
		return Slots.slots.Where((Slots.Slot slot) => slot.IsEquipmentSlot).ToList();
	}

	public static List<Slots.Slot> GetQuickSlots()
	{
		return Slots.slots.Where((Slots.Slot slot) => slot.IsQuickSlot).ToList();
	}

	public static List<Slots.Slot> GetFoodSlots()
	{
		return Slots.slots.Where((Slots.Slot slot) => slot.IsFoodSlot).ToList();
	}

	public static List<Slots.Slot> GetAmmoSlots()
	{
		return Slots.slots.Where((Slots.Slot slot) => slot.IsAmmoSlot).ToList();
	}

	public static List<Slots.Slot> GetMiscSlots()
	{
		return Slots.slots.Where((Slots.Slot slot) => slot.IsMiscSlot).ToList();
	}

	public static Slots.Slot FindSlot(string slotID)
	{
		return Slots.slots.FirstOrDefault((Slots.Slot slot) => slot.ID == slotID || slot.ID == Slots.CustomSlot.GetSlotID(slotID));
	}

	public static List<ItemDrop.ItemData> GetAllExtraSlotsItems()
	{
		return (from slot in Slots.slots
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static List<ItemDrop.ItemData> GetEquipmentSlotsItems()
	{
		return (from slot in GetEquipmentSlots()
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static List<ItemDrop.ItemData> GetQuickSlotsItems()
	{
		return (from slot in GetQuickSlots()
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static List<ItemDrop.ItemData> GetFoodSlotsItems()
	{
		return (from slot in GetFoodSlots()
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static List<ItemDrop.ItemData> GetAmmoSlotsItems()
	{
		return (from slot in GetAmmoSlots()
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static List<ItemDrop.ItemData> GetMiscSlotsItems()
	{
		return (from slot in GetMiscSlots()
			select slot.Item into item
			where item != null
			select item).ToList();
	}

	public static bool TryGetHotbarElement(HotkeyBar bar, ItemDrop.ItemData item, out HotkeyBar.ElementData element)
	{
		return QuickBars.TryGetElementForItem(bar, item, out element);
	}

	public static int GetExtraRows()
	{
		return Slots.ExtraRowsPlayer;
	}

	public static int GetInventoryHeightFull()
	{
		return Slots.InventoryHeightFull;
	}

	public static int GetInventoryHeightPlayer()
	{
		return Slots.InventoryHeightPlayer;
	}

	public static bool IsGridPositionASlot(Vector2i gridPos)
	{
		return Slots.IsGridPositionASlot(gridPos);
	}

	public static bool IsItemInSlot(ItemDrop.ItemData item)
	{
		return Slots.IsItemInSlot(item);
	}

	public static bool IsItemInEquipmentSlot(ItemDrop.ItemData item)
	{
		return Slots.IsItemInEquipmentSlot(item);
	}

	public static bool IsAnyGlobalKeyActive(string requiredKeys)
	{
		return SlotsProgression.IsAnyGlobalKeyActive(requiredKeys);
	}

	public static bool IsItemTypeKnown(ItemDrop.ItemData.ItemType itemType)
	{
		return SlotsProgression.IsItemTypeKnown(itemType);
	}

	public static bool IsAnyMaterialDiscovered(string itemNames)
	{
		return SlotsProgression.IsAnyMaterialDiscovered(itemNames);
	}

	public static bool AddSlot(string slotID, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive)
	{
		return Slots.CustomSlot.TryAddNewSlotWithIndex(slotID, -1, getName, itemIsValid, isActive);
	}

	public static bool AddSlotWithIndex(string slotID, int slotIndex, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive)
	{
		return Slots.CustomSlot.TryAddNewSlotWithIndex(slotID, slotIndex, getName, itemIsValid, isActive);
	}

	[Obsolete("Use AddSlotAfter instead.")]
	public static bool AddSlotBefore(string slotID, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive, params string[] slotIDs)
	{
		return AddSlotAfter(slotID, getName, itemIsValid, isActive, slotIDs);
	}

	public static bool AddSlotAfter(string slotID, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive, params string[] slotIDs)
	{
		return Slots.CustomSlot.TryAddNewSlotAfter(slotIDs, slotID, getName, itemIsValid, isActive);
	}

	public static bool RemoveSlot(string slotID)
	{
		return Slots.CustomSlot.TryRemoveSlot(slotID);
	}

	public static void UpdateSlots()
	{
		if (ExtraSlots.IsDedicated)
		{
			Slots.UpdateServerLayout();
			return;
		}
		Slots.UpdateSlotsGridPosition();
		UpdateSlotActivation();
		LightenedSlots.UpdateState();
		PreventSimilarHotkeys.FillSimilarHotkey();
	}

	internal static void UpdateSlotActivation()
	{
		DeferredInventory.InvalidateRestorationOpportunity();
		Slots.ClearCachedItems();
		EquipmentPanel.UpdatePanel();
		ItemsSlotsValidation.ValidateItems();
		ItemsSlotsValidation.ValidateSlots();
		QuickSlotsHotBar.MarkDirty();
		AmmoSlotsHotBar.MarkDirty();
		FoodSlotsHotBar.MarkDirty();
		EpicLootCompat.InvalidatePlayerEffectCache(Player.m_localPlayer);
	}
}
