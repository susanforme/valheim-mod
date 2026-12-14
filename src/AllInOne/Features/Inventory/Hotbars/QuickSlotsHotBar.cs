using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class QuickSlotsHotBar
{
	public const string barName = "ExtraSlotsQuickSlotsHotBar";

	public const int barSlotIndex = 0;

	public static bool isDirty = true;

	private static HotkeyBar hotBar = null;

	private static RectTransform hotBarRect = null;

	private static Slots.Slot[] hotBarSlots = Array.Empty<Slots.Slot>();

	internal static Slots.Slot[] RegisteredSlots => hotBarSlots;

	internal static void UpdateSlots()
	{
		hotBarSlots = Slots.GetQuickSlots();
	}

	public static void GetItems(List<ItemDrop.ItemData> bound)
	{
		if (Slots.PlayerInventory == null)
		{
			return;
		}
		for (int i = 0; i < hotBarSlots.Length; i++)
		{
			Slots.Slot slot = hotBarSlots[i];
			if (slot != null && slot.IsActive)
			{
				ItemDrop.ItemData item = slot.Item;
				if (item != null)
				{
					bound.Add(item);
				}
			}
		}
	}

	public static List<ItemDrop.ItemData> GetItems()
	{
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		GetItems(list);
		return list;
	}

	public static ItemDrop.ItemData GetItemInSlot(int slotIndex)
	{
		return Slots.slots[slotIndex].Item;
	}

	internal static void MarkDirty()
	{
		isDirty = true;
	}

	internal static void CreateBar()
	{
		hotBarRect = QuickBars.InstantiateHotKeyBar("ExtraSlotsQuickSlotsHotBar");
		if (!(hotBar = hotBarRect.GetComponent<HotkeyBar>()))
		{
			return;
		}
		hotBar.m_selected = -1;
		foreach (HotkeyBar.ElementData element in hotBar.m_elements)
		{
			UnityEngine.Object.Destroy(element.m_go);
		}
		for (int num = hotBarRect.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(hotBarRect.GetChild(num).gameObject);
		}
		hotBar.m_elements.Clear();
		hotBar.m_items.Clear();
	}

	internal static bool Refresh()
	{
		if (!isDirty)
		{
			return false;
		}
		bool flag = IsEnabled() && !SlotSettings.quickSlotsHotBarHidden.Value;
		if (flag && hotBarRect == null)
		{
			CreateBar();
		}
		else if (!flag && hotBarRect != null)
		{
			hotBarRect.gameObject.SetActive(value: false);
			ClearBar();
		}
		if (hotBarRect != null)
		{
			hotBarRect.localScale = Vector3.one * SlotSettings.quickSlotsHotBarScale.Value;
			hotBarRect.SetAnchor(SlotSettings.quickSlotsHotBarAnchor.Value);
			hotBarRect.anchoredPosition = SlotSettings.quickSlotsHotBarOffset.Value;
		}
		isDirty = false;
		return true;
	}

	internal static void ClearBar()
	{
		if (hotBar != null)
		{
			UnityEngine.Object.Destroy(hotBar.gameObject);
		}
		if (hotBarRect != null)
		{
			UnityEngine.Object.Destroy(hotBarRect.gameObject);
		}
		hotBar = null;
		hotBarRect = null;
	}

	internal static bool IsEnabled()
	{
		return SlotSettings.quickSlotsHotBarEnabled.Value;
	}

	internal static Slots.Slot GetSlotWithShortcutDown()
	{
		return IsEnabled() ? hotBarSlots.FirstOrDefault((Slots.Slot slot) => slot.IsShortcutDownWithItem()) : null;
	}

	internal static IEnumerable<Slots.Slot> GetSlotsWithShortcutDown()
	{
		return IsEnabled() ? hotBarSlots.Where((Slots.Slot slot) => slot.IsShortcutDownWithItem()) : null;
	}
}
