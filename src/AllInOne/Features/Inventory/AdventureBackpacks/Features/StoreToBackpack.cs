using System;
using System.Collections.Generic;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Patches;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Features;

public static class StoreToBackpack
{
	public static bool FeatureInitialized;

	public static ConfigEntry<bool> EnableStoreToBackpack;

	public static ConfigEntry<bool> EnableInventoryOverflowToBackpack;

	static StoreToBackpack()
	{
		ConfigRegistry.Waiter.StatusChanged += delegate
		{
			RegisterConfigurationFile();
		};
	}

	private static void RegisterConfigurationFile()
	{
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Enable Auto Store to Backpack", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 2
		}), ref EnableStoreToBackpack);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Enable Inventory Overflow To Backpack", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref EnableInventoryOverflowToBackpack);
	}

	public static bool ShouldStoreToBackpack(Player player, ItemDrop.ItemData item, out Inventory backpackInventory)
	{
		backpackInventory = null;
		if (PlayerExtensions.IsDedicatedOrHeadless() || !FeatureInitialized || EnableStoreToBackpack == null || EnableInventoryOverflowToBackpack == null)
		{
			return false;
		}
		if (player == null || item == null || item.m_shared == null)
		{
			return false;
		}
		if (item.IsBackpack() || item.TryGetBackpackItem(out var _))
		{
			return false;
		}
		if (AdventureBackpacks.QuickDropping || AdventureBackpacks.BypassMoveProtection)
		{
			return false;
		}
		if (InventoryGuiPatches.BackpackIsOpen)
		{
			return false;
		}
		if (!player.IsBackpackEquipped())
		{
			return false;
		}
		BackpackComponent equippedBackpack = player.GetEquippedBackpack();
		if (equippedBackpack == null)
		{
			return false;
		}
		backpackInventory = equippedBackpack.GetInventory();
		if (backpackInventory == null)
		{
			return false;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return false;
		}
		if (EnableStoreToBackpack.Value && backpackInventory.SafeHaveItem(item.m_shared.m_name))
		{
			if (CanInventoryAccept(backpackInventory, item, item.m_stack))
			{
				return true;
			}
			int num = backpackInventory.SafeFindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel);
			int num2 = backpackInventory.m_width * backpackInventory.m_height - (backpackInventory.m_inventory?.Count ?? 0);
			if (num > 0 || (num2 > 0 && item.m_shared.m_maxStackSize > 1))
			{
				return true;
			}
		}
		if (EnableInventoryOverflowToBackpack.Value && !CanInventoryAccept(inventory, item, item.m_stack))
		{
			if (CanInventoryAccept(backpackInventory, item, item.m_stack))
			{
				return true;
			}
			int num3 = backpackInventory.SafeFindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel);
			int num4 = backpackInventory.m_width * backpackInventory.m_height - (backpackInventory.m_inventory?.Count ?? 0);
			if (num3 > 0 || (num4 > 0 && item.m_shared.m_maxStackSize > 1))
			{
				return true;
			}
		}
		return false;
	}

	public static bool CanInventoryAccept(Inventory inventory, ItemDrop.ItemData item, int stack = -1)
	{
		if (inventory?.m_inventory == null || item?.m_shared == null)
		{
			return false;
		}
		if (inventory.HaveEmptySlot())
		{
			return true;
		}
		if (item.m_shared.m_maxStackSize <= 1)
		{
			return false;
		}
		if (stack <= 0)
		{
			stack = item.m_stack;
		}
		return inventory.SafeFindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel) >= stack;
	}

	public static bool TryStoreItem(Player player, ItemDrop.ItemData item, Inventory backpackInventory)
	{
		if (PlayerExtensions.IsDedicatedOrHeadless() || player == null || item == null || backpackInventory == null || item.m_shared == null || string.IsNullOrEmpty(item.m_shared.m_name))
		{
			return false;
		}
		try
		{
			if (item.IsBackpack() || item.TryGetBackpackItem(out var _) || !Backpacks.CheckForInception(backpackInventory, item))
			{
				return false;
			}
			if (CanInventoryAccept(backpackInventory, item, item.m_stack) && backpackInventory.AddItem(item))
			{
				return true;
			}
			if (item.m_shared.m_maxStackSize > 1 && item.m_stack > 1)
			{
				int num = backpackInventory.SafeFindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel);
				int num2 = backpackInventory.m_width * backpackInventory.m_height - (backpackInventory.m_inventory?.Count ?? 0);
				int num3 = num + num2 * item.m_shared.m_maxStackSize;
				if (num3 > 0)
				{
					int num4 = Mathf.Min(item.m_stack, num3);
					if (item.m_customData == null)
					{
						item.m_customData = new Dictionary<string, string>();
					}
					ItemDrop.ItemData itemData = item.Clone();
					itemData.m_stack = num4;
					if (backpackInventory.AddItem(itemData))
					{
						item.m_stack -= num4;
						if (item.m_stack <= 0)
						{
							return true;
						}
					}
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error in TryStoreItem for " + item.m_shared?.m_name + ": " + ex.Message);
			return false;
		}
	}
}
