using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class NativeItems
{
	[HarmonyPatch(typeof(Inventory), "FindFreeStackItem")]
	private static class PreserveStackProperties
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Inventory __instance, ref ItemDrop.ItemData __result)
		{
			if (__instance != exactInsert)
			{
				return true;
			}
			__result = null;
			return false;
		}

		[HarmonyPriority(0)]
		private static void Postfix(Inventory __instance, ref ItemDrop.ItemData __result)
		{
			if (__instance == exactInsert)
			{
				__result = null;
			}
		}
	}

	internal sealed class Placement
	{
		public ItemDrop.ItemData Existing;
		public ItemDrop.ItemData Added;
		public int Amount;
	}

	[ThreadStatic]
	private static Inventory exactInsert;
	public static bool InsertExact(Inventory inventory, ItemDrop.ItemData item, Vector2i position)
	{
		if (exactInsert != null || position.x < 0 || position.y < 0 || position.x >= inventory.GetWidth() || position.y >= inventory.GetHeight() || inventory.GetItemAt(position.x, position.y) != null)
		{
			return false;
		}
		try
		{
			exactInsert = inventory;
			return inventory.AddItem(item, position);
		}
		finally
		{
			exactInsert = null;
		}
	}

	public static ItemPayload Encode(ItemDrop.ItemData original)
	{
		if (original == null || !original.m_dropPrefab || original.m_stack <= 0)
		{
			throw new InvalidOperationException("⟦dr_error_094⟧");
		}
		ItemDrop.ItemData itemData = original.Clone();
		itemData.m_gridPos = new Vector2i(0, 0);
		itemData.m_equipped = false;
		Inventory inventory = new Inventory("DreadRifts item transfer", null, 1, 1);
		if (!inventory.AddItem(itemData))
		{
			throw new InvalidOperationException("⟦dr_error_095⟧");
		}
		ZPackage zPackage = new ZPackage();
		inventory.Save(zPackage);
		byte[] array = zPackage.GetArray();
		return new ItemPayload
		{
			Data = Convert.ToBase64String(array),
			Fingerprint = Digest(array),
			Prefab = original.m_dropPrefab.name,
			DisplayName = original.m_shared.m_name,
			Quantity = original.m_stack
		};
	}

	public static ItemDrop.ItemData Decode(ItemPayload payload)
	{
		payload.Validate();
		byte[] array = Convert.FromBase64String(payload.Data);
		if (Digest(array) != payload.Fingerprint)
		{
			throw new InvalidDataException("⟦dr_error_096⟧");
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(payload.Prefab);
		if (!itemPrefab || !itemPrefab.GetComponent<ItemDrop>())
		{
			throw new InvalidOperationException("⟦dr_error_097⟧");
		}
		Inventory inventory = new Inventory("DreadRifts item restore", null, 1, 1);
		inventory.Load(new ZPackage(array));
		if (inventory.NrOfItems() != 1)
		{
			throw new InvalidDataException("⟦dr_error_098⟧");
		}
		ItemDrop.ItemData itemData = inventory.GetAllItems()[0];
		if (!itemData.m_dropPrefab || itemData.m_dropPrefab.name != payload.Prefab || itemData.m_stack != payload.Quantity || itemData.m_stack < 1 || itemData.m_stack > itemData.m_shared.m_maxStackSize)
		{
			throw new InvalidDataException("⟦dr_error_099⟧");
		}
		return itemData;
	}

	public static ItemPayload EncodeAmount(ItemDrop.ItemData item, int amount)
	{
		if (amount < 1 || amount > item.m_stack)
		{
			throw new InvalidOperationException("⟦dr_error_100⟧");
		}
		ItemDrop.ItemData itemData = item.Clone();
		itemData.m_stack = amount;
		return Encode(itemData);
	}

	public static bool SameStack(ItemDrop.ItemData a, ItemDrop.ItemData b)
	{
		if (a != null && b != null && a.m_dropPrefab == b.m_dropPrefab && a.m_quality == b.m_quality && a.m_variant == b.m_variant)
		{
			return StackFingerprint(a) == StackFingerprint(b);
		}
		return false;
	}

	internal static string StackFingerprint(ItemDrop.ItemData item)
	{
		ItemDrop.ItemData itemData = item.Clone();
		if (!itemData.m_shared.m_useDurability)
		{
			itemData.m_durability = 0f;
		}
		return EncodeAmount(itemData, 1).Fingerprint;
	}

	internal static List<Placement> PlanInsert(Inventory inventory, ItemDrop.ItemData item, Vector2i? preferred = null)
	{
		List<Placement> list = new List<Placement>();
		int num = item.m_stack;
		if (preferred.HasValue)
		{
			Vector2i value = preferred.Value;
			if (value.x < 0 || value.y < 0 || value.x >= inventory.GetWidth() || value.y >= inventory.GetHeight())
			{
				return null;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(value.x, value.y);
			if (itemAt != null)
			{
				if (!SameStack(itemAt, item) || itemAt.m_shared.m_maxStackSize - itemAt.m_stack < num)
				{
					return null;
				}
				list.Add(new Placement
				{
					Existing = itemAt,
					Amount = num
				});
			}
			else
			{
				ItemDrop.ItemData itemData = item.Clone();
				itemData.m_gridPos = value;
				list.Add(new Placement
				{
					Added = itemData
				});
			}
			return list;
		}
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (num == 0)
			{
				break;
			}
			int num2 = allItem.m_shared.m_maxStackSize - allItem.m_stack;
			if (num2 > 0 && SameStack(allItem, item))
			{
				int num3 = Math.Min(num2, num);
				num -= num3;
				list.Add(new Placement
				{
					Existing = allItem,
					Amount = num3
				});
			}
		}
		for (int i = 0; i < inventory.GetHeight(); i++)
		{
			if (num <= 0)
			{
				break;
			}
			for (int j = 0; j < inventory.GetWidth(); j++)
			{
				if (num <= 0)
				{
					break;
				}
				if (inventory.GetItemAt(j, i) == null)
				{
					ItemDrop.ItemData itemData2 = item.Clone();
					itemData2.m_gridPos = new Vector2i(j, i);
					itemData2.m_stack = Math.Min(num, item.m_shared.m_maxStackSize);
					num -= itemData2.m_stack;
					list.Add(new Placement
					{
						Added = itemData2
					});
				}
			}
		}
		if (num != 0)
		{
			return null;
		}
		return list;
	}

	internal static int Capacity(Inventory inventory, ItemDrop.ItemData item)
	{
		int num = inventory.GetEmptySlots() * item.m_shared.m_maxStackSize;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem.m_stack < allItem.m_shared.m_maxStackSize && SameStack(allItem, item))
			{
				num += allItem.m_shared.m_maxStackSize - allItem.m_stack;
			}
		}
		return num;
	}

	internal static void ApplyInsert(Inventory inventory, List<Placement> plan)
	{
		foreach (Placement item in plan)
		{
			if (item.Existing != null)
			{
				item.Existing.m_stack += item.Amount;
			}
			else
			{
				inventory.GetAllItems().Add(item.Added);
			}
		}
		NotifyChanged(inventory);
	}

	internal static void NotifyChanged(Inventory inventory)
	{
		try
		{
			AccessTools.Method(typeof(Inventory), "Changed").Invoke(inventory, new object[2] { false, false });
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
		}
	}

	public static bool FindEmptySlot(Inventory inventory, out Vector2i position)
	{
		for (int i = 0; i < inventory.GetHeight(); i++)
		{
			for (int j = 0; j < inventory.GetWidth(); j++)
			{
				if (inventory.GetItemAt(j, i) == null)
				{
					position = new Vector2i(j, i);
					return true;
				}
			}
		}
		position = new Vector2i(-1, -1);
		return false;
	}

	public static int RepairDurability(Player player)
	{
		int num = 0;
		Inventory[] inventories = InventoryCompatibility.GetInventories(player);
		foreach (Inventory inventory in inventories)
		{
			bool flag = false;
			ItemDrop.ItemData[] array = inventory.GetAllItems().ToArray();
			foreach (ItemDrop.ItemData itemData in array)
			{
				if (itemData.m_shared.m_useDurability)
				{
					float maxDurability = itemData.GetMaxDurability();
					if (!float.IsNaN(maxDurability) && !float.IsInfinity(maxDurability) && !(maxDurability <= itemData.m_durability))
					{
						itemData.m_durability = maxDurability;
						num++;
						flag = true;
					}
				}
			}
			if (flag)
			{
				AccessTools.Method(typeof(Inventory), "Changed").Invoke(inventory, new object[2] { false, false });
			}
		}
		return num;
	}

	private static string Digest(byte[] bytes)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
	}
}
