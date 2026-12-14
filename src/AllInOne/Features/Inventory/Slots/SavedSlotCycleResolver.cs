using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class SavedSlotCycleResolver
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_ResolveSavedSlotCycles
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			if (!(__instance == null) && !(__instance != Player.m_localPlayer) && __instance.GetInventory() == Slots.PlayerInventory)
			{
				Resolve(__instance.GetInventory());
			}
		}
	}

	private static void Resolve(Inventory inventory)
	{
		if (inventory?.m_inventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> list = inventory.m_inventory.Where((ItemDrop.ItemData item) => item != null).ToList();
		Dictionary<ItemDrop.ItemData, Slots.Slot> dictionary = new Dictionary<ItemDrop.ItemData, Slots.Slot>();
		foreach (ItemDrop.ItemData item in list)
		{
			if (Slots.TryGetSavedPlayerSlot(item, out var slot) && slot != null && slot.IsActive && slot.ItemFits(item) && !(item.m_gridPos == slot.GridPosition))
			{
				dictionary[item] = slot;
			}
		}
		if (dictionary.Count < 2)
		{
			return;
		}
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>();
		using (PlayerInventoryOperations.Batch(inventory))
		{
			foreach (ItemDrop.ItemData item2 in dictionary.Keys.ToList())
			{
				if (hashSet.Contains(item2))
				{
					continue;
				}
				List<ItemDrop.ItemData> list2 = new List<ItemDrop.ItemData>();
				Dictionary<ItemDrop.ItemData, int> dictionary2 = new Dictionary<ItemDrop.ItemData, int>();
				ItemDrop.ItemData itemData = item2;
				Slots.Slot value;
				while (itemData != null && dictionary.TryGetValue(itemData, out value))
				{
					if (dictionary2.TryGetValue(itemData, out var value2))
					{
						List<ItemDrop.ItemData> list3 = list2.Skip(value2).ToList();
						if (list3.Count <= 1 || !IsClosedCycle(inventory, list3, dictionary))
						{
							break;
						}
						foreach (ItemDrop.ItemData item3 in list3)
						{
							PlayerInventoryOperations.MoveForTopology(item3, dictionary[item3].GridPosition);
						}
						Slots.ClearCachedItems();
						SlotSettings.LogDebug($"Resolved saved-slot provenance cycle with {list3.Count} resident(s) without scratch inventory space.");
						break;
					}
					if (hashSet.Contains(itemData))
					{
						break;
					}
					dictionary2[itemData] = list2.Count;
					list2.Add(itemData);
					Vector2i gridPosition = value.GridPosition;
					ItemDrop.ItemData itemAt = inventory.GetItemAt(gridPosition.x, gridPosition.y);
					if (itemAt == null || itemAt == itemData || !dictionary.ContainsKey(itemAt))
					{
						break;
					}
					itemData = itemAt;
				}
				foreach (ItemDrop.ItemData item4 in list2)
				{
					hashSet.Add(item4);
				}
			}
		}
	}

	private static bool IsClosedCycle(Inventory inventory, IReadOnlyCollection<ItemDrop.ItemData> cycle, IReadOnlyDictionary<ItemDrop.ItemData, Slots.Slot> assignments)
	{
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>(cycle);
		foreach (ItemDrop.ItemData item in cycle)
		{
			Vector2i gridPosition = assignments[item].GridPosition;
			ItemDrop.ItemData itemAt = inventory.GetItemAt(gridPosition.x, gridPosition.y);
			if (itemAt == null || !hashSet.Contains(itemAt))
			{
				return false;
			}
		}
		return true;
	}
}
