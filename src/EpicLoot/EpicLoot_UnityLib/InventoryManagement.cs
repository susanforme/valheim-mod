using System;
using System.Collections.Generic;
using EpicLoot;
using EpicLoot.Compatibility;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class InventoryManagement
{
	public sealed class Payment
	{
		internal sealed class Line
		{
			public string Name;

			public ItemDrop.ItemData Exact;

			public int Amount;
		}

		internal readonly List<Line> Lines = new List<Line>();

		public Payment Cost(IEnumerable<InventoryItemListElement> cost)
		{
			if (cost == null || (Player.m_localPlayer != null && Player.m_localPlayer.NoCostCheat()))
			{
				return this;
			}
			foreach (InventoryItemListElement item2 in cost)
			{
				ItemDrop.ItemData item = item2.GetItem();
				if (item != null)
				{
					ByName(item.m_shared.m_name, item.m_stack);
				}
			}
			return this;
		}

		public Payment ByName(string sharedName, int amount)
		{
			if (!string.IsNullOrEmpty(sharedName) && amount > 0)
			{
				Lines.Add(new Line
				{
					Name = sharedName,
					Amount = amount
				});
			}
			return this;
		}

		public Payment Exact(ItemDrop.ItemData item, int amount)
		{
			if (item != null && amount > 0)
			{
				Lines.Add(new Line
				{
					Name = item.m_shared.m_name,
					Exact = item,
					Amount = amount
				});
			}
			return this;
		}
	}

	public sealed class Receipt
	{
		internal EnchantingTableStash Stash;

		internal readonly Dictionary<string, int> FromStash = new Dictionary<string, int>();

		internal readonly List<ItemDrop.ItemData> FromOutside = new List<ItemDrop.ItemData>();

		public void Refund()
		{
			if (FromStash.Count > 0)
			{
				if (Stash != null)
				{
					Stash.Return(FromStash);
				}
				else
				{
					foreach (KeyValuePair<string, int> item in FromStash)
					{
						if (StashCatalog.TryGetByPrefab(item.Key, out var kind))
						{
							Instance.GiveItem(kind.CreateItem(item.Value));
						}
					}
				}
			}
			foreach (ItemDrop.ItemData item2 in FromOutside)
			{
				Instance.GiveItem(item2);
			}
			FromStash.Clear();
			FromOutside.Clear();
		}
	}

	private sealed class Planned
	{
		public Payment.Line Line;

		public string StashPrefab;

		public int FromStash;

		public int Got;

		public int OutsideNeed => Line.Amount - Got;
	}

	private static readonly InventoryManagement _instance;

	internal static EnchantingTableStash ActiveStash;

	public static InventoryManagement Instance => _instance;

	static InventoryManagement()
	{
		_instance = new InventoryManagement();
	}

	private InventoryManagement()
	{
	}

	private void SendMessage(string message, int amount, Sprite icon)
	{
		Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message, amount, icon);
	}

	private Inventory GetInventory()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			return localPlayer.GetInventory();
		}
		return null;
	}

	public List<ItemDrop.ItemData> GetAllItems()
	{
		Inventory inventory = GetInventory();
		if (inventory == null)
		{
			return null;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		if (!API.AnyInventoryProviders && ActiveStash == null)
		{
			return allItems;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(allItems);
		if (ActiveStash != null)
		{
			list.AddRange(ActiveStash.GetSnapshotItems());
		}
		API.AppendProviderItems(list);
		return list;
	}

	public List<ItemDrop.ItemData> GetEditableItems()
	{
		Inventory inventory = GetInventory();
		if (inventory == null)
		{
			return null;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		if (!API.AnyInventoryProviders)
		{
			return allItems;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(allItems);
		API.AppendProviderItems(list, forEditing: true);
		return list;
	}

	public bool IsEditable(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return false;
		}
		Inventory inventory = GetInventory();
		if (inventory != null && inventory.ContainsItem(item))
		{
			return true;
		}
		return GetEditableItems()?.Contains(item) ?? false;
	}

	public void CommitItemEdit(ItemDrop.ItemData item)
	{
		if (item != null && API.AnyInventoryProviders)
		{
			Inventory inventory = GetInventory();
			if (inventory == null || !inventory.ContainsItem(item))
			{
				API.SaveProviderItem(item);
			}
		}
	}

	public bool HasItem(ItemDrop.ItemData item)
	{
		return CountItem(item.m_shared.m_name) >= item.m_stack;
	}

	public int CountItem(ItemDrop.ItemData item)
	{
		return CountItem(item.m_shared.m_name);
	}

	public int CountItem(string item)
	{
		return (GetInventory()?.CountItems(item) ?? 0) + CountStashItems(item) + API.CountProviderItems(item);
	}

	public int CountProviderItem(ItemDrop.ItemData item)
	{
		return CountStashItems(item.m_shared.m_name) + API.CountProviderItems(item.m_shared.m_name);
	}

	private static int CountStashItems(string item)
	{
		if (ActiveStash == null)
		{
			return 0;
		}
		return ActiveStash.GetCountBySharedName(item);
	}

	public void GiveItem(string item, int amount)
	{
		global::EpicLoot.EpicLoot.Log($"Attempting to give item {item} with amount {amount}");
		if (amount > 0)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item);
			ItemDrop.ItemData itemData = ((itemPrefab != null) ? LootRoller.CreateLootItemData(itemPrefab) : null);
			if (itemData == null)
			{
				Debug.LogWarning("Could not give item " + item + ": no such item prefab");
				return;
			}
			itemData.m_stack = amount;
			GiveItem(itemData);
		}
	}

	public bool GiveItem(ItemDrop.ItemData item)
	{
		return GiveItem(item, announce: true);
	}

	public bool GiveItem(ItemDrop.ItemData item, bool announce)
	{
		global::EpicLoot.EpicLoot.Log($"Attempting to give itemdata {item.m_shared.m_name} with amount {item.m_stack}");
		Inventory inventory = GetInventory();
		do
		{
			ItemDrop.ItemData itemData = item.Clone();
			itemData.m_stack = Mathf.Min(item.m_stack, item.m_shared.m_maxStackSize);
			item.m_stack -= itemData.m_stack;
			if (inventory != null)
			{
				AddItem(ref inventory, itemData, announce);
			}
			else
			{
				DropItem(itemData);
			}
		}
		while (item.m_stack > 0);
		return true;
	}

	private void AddItem(ref Inventory inventory, ItemDrop.ItemData item, bool announce)
	{
		if (inventory.AddItem(item))
		{
			if (announce)
			{
				SendMessage("$msg_added " + item.m_shared.m_name, item.m_stack, item.GetIcon());
			}
		}
		else
		{
			DropItem(item);
		}
	}

	private void DropItem(ItemDrop.ItemData item)
	{
		global::EpicLoot.EpicLoot.Log($"Attempting to drop itemdata {item.m_shared.m_name} with amount {item.m_stack}");
		Player localPlayer = Player.m_localPlayer;
		ItemDrop itemDrop = ItemDrop.DropItem(item, item.m_stack, localPlayer.transform.position + localPlayer.transform.forward + localPlayer.transform.up, localPlayer.transform.rotation);
		itemDrop.GetComponent<Rigidbody>().linearVelocity = Vector3.up * 5f;
		SendMessage("$msg_dropped " + itemDrop.m_itemData.m_shared.m_name, itemDrop.m_itemData.m_stack, itemDrop.m_itemData.GetIcon());
	}

	public void Pay(Payment payment, Action<Receipt> onDone)
	{
		EnchantingTableStash stash = ActiveStash;
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		List<Planned> plan = new List<Planned>();
		foreach (Payment.Line line in payment.Lines)
		{
			Planned planned = new Planned
			{
				Line = line
			};
			if (stash != null)
			{
				StashItemKind kind;
				if (line.Exact != null)
				{
					if (stash.TryGetSnapshotPrefab(line.Exact, out var prefabName))
					{
						planned.StashPrefab = prefabName;
						planned.FromStash = line.Amount;
					}
				}
				else if (StashCatalog.TryGetBySharedName(line.Name, out kind))
				{
					dictionary.TryGetValue(kind.PrefabName, out var value);
					planned.StashPrefab = kind.PrefabName;
					planned.FromStash = Mathf.Clamp(stash.GetCount(kind.PrefabName) - value, 0, line.Amount);
				}
				if (planned.FromStash > 0)
				{
					dictionary.TryGetValue(planned.StashPrefab, out var value2);
					dictionary[planned.StashPrefab] = value2 + planned.FromStash;
				}
			}
			plan.Add(planned);
		}
		if (dictionary.Count == 0)
		{
			Settle(plan, stash, new Dictionary<string, int>(), onDone);
			return;
		}
		stash.Spend(dictionary, (Dictionary<string, int> taken) =>
		{
			Settle(plan, stash, taken, onDone);
		}, () =>
		{
			Debug.LogWarning("[EpicLoot] The enchanting table's storage never confirmed a payment; the action was not carried out.");
			onDone(null);
		});
	}

	private void Settle(List<Planned> plan, EnchantingTableStash stash, Dictionary<string, int> taken, Action<Receipt> onDone)
	{
		Receipt receipt = new Receipt
		{
			Stash = stash
		};
		foreach (KeyValuePair<string, int> item in taken)
		{
			receipt.FromStash[item.Key] = item.Value;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(taken);
		foreach (Planned item2 in plan)
		{
			if (item2.FromStash > 0)
			{
				dictionary.TryGetValue(item2.StashPrefab, out var value);
				item2.Got = Mathf.Min(item2.FromStash, value);
				dictionary[item2.StashPrefab] = value - item2.Got;
			}
		}
		if (!CanCoverOutside(plan))
		{
			receipt.Refund();
			onDone(null);
			return;
		}
		foreach (Planned item3 in plan)
		{
			int outsideNeed = item3.OutsideNeed;
			if (outsideNeed > 0)
			{
				int num = TakeOutside(item3, outsideNeed, receipt);
				if (num < outsideNeed)
				{
					Debug.LogWarning($"[EpicLoot] Only {num} of {outsideNeed} {item3.Line.Name} could be taken; the action was not carried out.");
					receipt.Refund();
					onDone(null);
					return;
				}
			}
		}
		onDone(receipt);
	}

	private bool CanCoverOutside(List<Planned> plan)
	{
		Inventory inventory = GetInventory();
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		foreach (Planned item in plan)
		{
			int outsideNeed = item.OutsideNeed;
			if (outsideNeed > 0)
			{
				if (item.Line.Exact == null)
				{
					dictionary.TryGetValue(item.Line.Name, out var value);
					dictionary[item.Line.Name] = value + outsideNeed;
				}
				else if (item.StashPrefab != null)
				{
					dictionary2.TryGetValue(item.StashPrefab, out var value2);
					dictionary2[item.StashPrefab] = value2 + outsideNeed;
				}
				else if (item.Line.Exact.m_stack < outsideNeed || !IsHeld(item.Line.Exact, inventory))
				{
					return false;
				}
			}
		}
		foreach (KeyValuePair<string, int> item2 in dictionary)
		{
			if ((inventory?.CountItems(item2.Key) ?? 0) + API.CountProviderItems(item2.Key) < item2.Value)
			{
				return false;
			}
		}
		foreach (KeyValuePair<string, int> item3 in dictionary2)
		{
			if (CountStashKindInInventory(item3.Key) < item3.Value)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsHeld(ItemDrop.ItemData item, Inventory inventory)
	{
		if (inventory != null && inventory.ContainsItem(item))
		{
			return true;
		}
		if (!API.AnyInventoryProviders)
		{
			return false;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		API.AppendProviderItems(list);
		return list.Contains(item);
	}

	private int TakeOutside(Planned planned, int need, Receipt receipt)
	{
		Payment.Line line = planned.Line;
		if (line.Exact != null && planned.StashPrefab != null)
		{
			int num = RemoveStashKindFromInventory(planned.StashPrefab, need);
			if (num > 0 && StashCatalog.TryGetByPrefab(planned.StashPrefab, out var kind))
			{
				receipt.FromOutside.Add(kind.CreateItem(num));
			}
			return num;
		}
		ItemDrop.ItemData itemData = (line.Exact ?? FindByName(line.Name))?.Clone();
		int num2 = ((line.Exact != null) ? RemoveExactOutside(line.Exact, need) : RemoveOutsideStash(line.Name, need));
		if (num2 > 0 && itemData != null)
		{
			itemData.m_stack = num2;
			receipt.FromOutside.Add(itemData);
		}
		return num2;
	}

	private ItemDrop.ItemData FindByName(string sharedName)
	{
		return GetAllItems()?.Find((ItemDrop.ItemData x) => x?.m_shared != null && x.m_shared.m_name == sharedName);
	}

	private int RemoveExactOutside(ItemDrop.ItemData item, int amount)
	{
		Inventory inventory = GetInventory();
		int num = 0;
		if (inventory != null && inventory.ContainsItem(item))
		{
			int stack = item.m_stack;
			inventory.RemoveItem(item, amount);
			num = stack - (inventory.ContainsItem(item) ? item.m_stack : 0);
		}
		if (amount - num > 0)
		{
			num += API.RemoveExactProviderItem(item, amount - num);
		}
		return num;
	}

	public int RemoveItem(string item, int amount)
	{
		if (amount <= 0)
		{
			return 0;
		}
		return RemoveOutsideStash(item, amount);
	}

	private int RemoveOutsideStash(string item, int amount)
	{
		int num = 0;
		Inventory inventory = GetInventory();
		if (inventory != null)
		{
			int num2 = inventory.CountItems(item);
			inventory.RemoveItem(item, amount);
			num = num2 - inventory.CountItems(item);
		}
		if (amount - num > 0)
		{
			num += API.RemoveProviderItems(item, amount - num);
		}
		return num;
	}

	private int CountStashKindInInventory(string prefabName)
	{
		Inventory inventory = GetInventory();
		int num = 0;
		if (inventory == null)
		{
			return 0;
		}
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (StashCatalog.IsStashable(allItem) && StashCatalog.GetPrefabName(allItem) == prefabName)
			{
				num += allItem.m_stack;
			}
		}
		return num;
	}

	private int RemoveStashKindFromInventory(string prefabName, int amount)
	{
		Inventory inventory = GetInventory();
		if (inventory == null || amount <= 0)
		{
			return 0;
		}
		int num = 0;
		foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
		{
			if (num >= amount)
			{
				break;
			}
			if (StashCatalog.IsStashable(item) && !(StashCatalog.GetPrefabName(item) != prefabName))
			{
				int num2 = Mathf.Min(item.m_stack, amount - num);
				inventory.RemoveItem(item, num2);
				num += num2;
			}
		}
		return num;
	}

	public List<ItemDrop.ItemData> GetBoundItems()
	{
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.GetInventory().GetBoundItems(list);
			EaqsQuickSlots.AppendItems(list);
		}
		return list;
	}
}
