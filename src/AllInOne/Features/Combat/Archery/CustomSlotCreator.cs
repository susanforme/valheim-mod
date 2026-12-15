using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Combat;

public static class CustomSlotCreator
{
	public static readonly Dictionary<Humanoid, Dictionary<string, ItemDrop.ItemData>> customSlotItemData = new Dictionary<Humanoid, Dictionary<string, ItemDrop.ItemData>>();

	public static string GetCustomSlotName(ItemDrop.ItemData item)
	{
		if (!IsCustomSlotItem(item))
		{
			return null;
		}
		return item.m_dropPrefab.GetComponent<CustomSlotItem>().m_slotName;
	}

	public static bool IsCustomSlotItem(ItemDrop.ItemData item)
	{
		return item != null && (bool)item.m_dropPrefab && (bool)item.m_dropPrefab.GetComponent<CustomSlotItem>();
	}

	private static bool TryGetSlots(Humanoid humanoid, out Dictionary<string, ItemDrop.ItemData> slots)
	{
		slots = null;
		return humanoid != null && customSlotItemData.TryGetValue(humanoid, out slots) && slots != null;
	}

	public static ItemDrop.ItemData GetPrefabItemData(Humanoid humanoid, string slotName)
	{
		if (!TryGetSlots(humanoid, out var slots) || !slots.TryGetValue(slotName, out var value) || value == null || value.m_dropPrefab == null)
		{
			return null;
		}
		return value.m_dropPrefab.GetComponent<ItemDrop>()?.m_itemData;
	}

	public static ItemDrop.ItemData GetSlotItem(Humanoid humanoid, string slotName)
	{
		Dictionary<string, ItemDrop.ItemData> slots;
		ItemDrop.ItemData value;
		return (TryGetSlots(humanoid, out slots) && slots.TryGetValue(slotName, out value)) ? value : null;
	}

	public static void SetSlotItem(Humanoid humanoid, string slotName, ItemDrop.ItemData item)
	{
		if (!(humanoid == null))
		{
			if (!TryGetSlots(humanoid, out var slots))
			{
				slots = new Dictionary<string, ItemDrop.ItemData>();
				customSlotItemData[humanoid] = slots;
			}
			slots[slotName] = item;
		}
	}

	public static bool DoesSlotExist(Humanoid humanoid, string slotName)
	{
		Dictionary<string, ItemDrop.ItemData> slots;
		return TryGetSlots(humanoid, out slots) && slots.ContainsKey(slotName);
	}

	public static bool IsSlotOccupied(Humanoid humanoid, string slotName)
	{
		Dictionary<string, ItemDrop.ItemData> slots;
		ItemDrop.ItemData value;
		return TryGetSlots(humanoid, out slots) && slots.TryGetValue(slotName, out value) && value != null;
	}

	public static void ApplyCustomSlotItem(GameObject prefab, string slotName)
	{
		if ((bool)prefab)
		{
			if (!prefab.GetComponent<CustomSlotItem>())
			{
				prefab.AddComponent<CustomSlotItem>();
			}
			prefab.GetComponent<CustomSlotItem>().m_slotName = slotName;
			prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_itemType = ItemDrop.ItemData.ItemType.None;
			AllInOnePlugin.Log.LogInfo("[CustomSlotCreator] Created " + slotName + " slot for " + prefab.name + ".");
		}
	}
}
