using System;
using System.Collections.Generic;
using AdventureBackpacks.Components;
using AdventureBackpacks.Patches;
using Jotunn.Managers;
using UnityEngine;
using Vapok.Common.Managers;

namespace AdventureBackpacks.Extensions;

public static class PlayerExtensions
{
	internal static GameObject Proxy;
	public const string BackpackProxyName = "AB_BackpackProxy";

	public static bool IsBackpackEquipped(this Player player)
	{
		if (player == null || player.GetInventory() == null)
		{
			return false;
		}
		if (player.m_shoulderItem != null && player.m_shoulderItem.IsBackpack())
		{
			return true;
		}
		List<ItemDrop.ItemData> allItems = player.GetInventory().GetAllItems();
		if (allItems != null)
		{
			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData itemData = allItems[i];
				if (itemData != null && itemData.m_equipped && itemData.IsBackpack())
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsThisBackpackEquipped(this Player player, ItemDrop.ItemData itemData)
	{
		if (player == null || player.GetInventory() == null || itemData == null)
		{
			return false;
		}
		if (player.m_shoulderItem != null && player.m_shoulderItem.IsBackpack() && player.m_shoulderItem.Equals(itemData))
		{
			return true;
		}
		List<ItemDrop.ItemData> allItems = player.GetInventory().GetAllItems();
		if (allItems != null)
		{
			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData itemData2 = allItems[i];
				if (itemData2 != null && itemData2.m_equipped && itemData2.IsBackpack() && itemData2.Equals(itemData))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static BackpackComponent GetEquippedBackpack(this Player player)
	{
		if (player == null || player.GetInventory() == null)
		{
			return null;
		}
		if (player.m_shoulderItem != null && player.m_shoulderItem.IsBackpack())
		{
			return player.m_shoulderItem.Data().GetOrCreate<BackpackComponent>();
		}
		List<ItemDrop.ItemData> allItems = player.GetInventory().GetAllItems();
		if (allItems != null)
		{
			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData itemData = allItems[i];
				if (itemData != null && itemData.m_equipped && itemData.IsBackpack())
				{
					return itemData.Data().GetOrCreate<BackpackComponent>();
				}
			}
		}
		return null;
	}

	public static bool CanOpenBackpack(this Player player)
	{
		return AllInOne.Settings.Ready && player.GetEquippedBackpack() is { ReadFailed: false };
	}

	public static bool IsDedicatedOrHeadless()
	{
		if (GUIManager.IsHeadless())
		{
			return true;
		}
		if (ZNet.instance != null && ZNet.instance.IsDedicated())
		{
			return true;
		}
		return false;
	}

	public static Container GetBackpackContainerProxy(this Player player, bool createIfMissing = true)
	{
		try
		{
			if (player == null || player.gameObject == null || player.transform == null)
			{
				return null;
			}
			if (IsDedicatedOrHeadless() || player != Player.m_localPlayer)
			{
				return null;
			}
			Transform transform = Proxy && Proxy.transform.parent == player.transform ? Proxy.transform : player.transform.Find(BackpackProxyName);
			if (transform != null && transform.gameObject != null)
			{
				Proxy = transform.gameObject;
				Container component = transform.GetComponent<Container>();
				if (component != null)
				{
					return component;
				}
				if (!createIfMissing)
				{
					return null;
				}
				ZNetView zNetView = transform.GetComponent<ZNetView>();
				if (zNetView == null)
				{
					zNetView = transform.gameObject.AddComponent<ZNetView>();
				}
				component = transform.gameObject.AddComponent<Container>();
				component.m_name = "$vapok_mod_backpack";
				component.m_nview = zNetView;
				return component;
			}
			if (!createIfMissing)
			{
				return null;
			}
			GameObject gameObject = Proxy = new GameObject(BackpackProxyName);
			gameObject.transform.SetParent(player.transform, worldPositionStays: false);
			ZNetView nview = gameObject.AddComponent<ZNetView>();
			Container container = gameObject.AddComponent<Container>();
			container.m_name = "$vapok_mod_backpack";
			container.m_nview = nview;
			return container;
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error obtaining backpack container proxy: " + ex.Message);
			return null;
		}
	}

	public static void DestroyBackpackContainerProxy(this Player player)
	{
		try
		{
			if (player != null && player.gameObject != null && player.transform != null)
			{
				Transform transform = Proxy && Proxy.transform.parent == player.transform ? Proxy.transform : player.transform.Find(BackpackProxyName);
				if (transform != null && transform.gameObject != null)
				{
					if (Proxy == transform.gameObject) Proxy = null;
					UnityEngine.Object.Destroy(transform.gameObject);
				}
			}
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Debug("Exception during DestroyBackpackContainerProxy: " + ex.Message);
		}
	}

	public static void DestroyBackpackContainerProxy()
	{
		if (Player.m_localPlayer != null)
		{
			Player.m_localPlayer.DestroyBackpackContainerProxy();
		}
	}

	public static void OpenBackpack(this Player player, InventoryGui instance = null)
	{
		player.OpenBackpack(instance, 1);
	}

	public static void OpenBackpack(this Player player, InventoryGui instance, int activeGroup)
	{
		if (player == null || !player.IsBackpackEquipped())
		{
			return;
		}
		if (instance == null)
		{
			instance = InventoryGui.instance;
		}
		if (instance == null)
		{
			return;
		}
		BackpackComponent equippedBackpack = player.GetEquippedBackpack();
		if (!AllInOne.Settings.Ready || equippedBackpack == null) return;
		if (equippedBackpack.GetInventory() == null)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("extensions.invalidBag", equippedBackpack.Item.m_shared.m_name));
			return;
		}
		Container backpackContainer = player.GetBackpackContainerProxy();
		if (backpackContainer == null)
		{
			return;
		}
		equippedBackpack.UpdateContainerSizing(ref backpackContainer);
		InventoryGuiPatches.BackpackIsOpen = true;
		try
		{
			instance.Show(backpackContainer, activeGroup);
		}
		catch (Exception ex)
		{
			InventoryGuiPatches.BackpackIsOpen = false;
			AdventureBackpacks.Log?.Warning("Error opening backpack container in InventoryGui: " + ex.Message);
		}
	}

	public static void QuickDropBackpack(this Player player)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			BackpackComponent equippedBackpack = player.GetEquippedBackpack();
			if (equippedBackpack == null)
			{
				return;
			}
			ItemDrop.ItemData itemData = null;
			bool flag = false;
			Inventory inventory = player.GetInventory();
			if (!inventory.ContainsBackpack(equippedBackpack.Item) && !inventory.HasEmptySlot())
			{
				itemData = inventory.FindNonBackpackItem();
				if (itemData == null || !inventory.RemoveItem(itemData))
				{
					player.Message(MessageHud.MessageType.Center, "$vapok_mod_quick_drop_unavailable");
					return;
				}
				flag = true;
			}
			AdventureBackpacks.QuickDropping = true;
			AdventureBackpacks.Log.Message("Quick dropping backpack.");
			player.RemoveEquipAction(equippedBackpack.Item);
			player.UnequipItem(equippedBackpack.Item);
			if (!player.m_inventory.RemoveItem(equippedBackpack.Item))
			{
				if (flag)
				{
					inventory.AddItem(itemData);
				}
				player.Message(MessageHud.MessageType.Center, "$vapok_mod_quick_drop_unavailable");
				return;
			}
			if (equippedBackpack.Item != null)
			{
				ItemDrop.ItemData item = equippedBackpack.Item;
				if (item.m_customData == null)
				{
					item.m_customData = new Dictionary<string, string>();
				}
			}
			ItemDrop itemDrop = ItemDrop.DropItem(equippedBackpack.Item, 1, player.transform.position - player.transform.forward + player.transform.up, player.transform.rotation);
			if (itemDrop != null)
			{
				Rigidbody component = itemDrop.GetComponent<Rigidbody>();
				if (component != null)
				{
					component.linearVelocity = (Vector3.up - player.transform.forward) * 5f;
				}
			}
			player.m_dropEffects.Create(player.transform.position, Quaternion.identity);
			if (flag)
			{
				inventory.AddItem(itemData);
			}
			InventoryGuiPatches.BackpackIsOpen = false;
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error during QuickDropBackpack: " + ex.Message);
		}
		finally
		{
			AdventureBackpacks.QuickDropping = false;
		}
	}
}
