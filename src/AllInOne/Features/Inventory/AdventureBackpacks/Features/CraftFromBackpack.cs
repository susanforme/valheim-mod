using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Features;

public static class CraftFromBackpack
{
	public static bool FeatureInitialized;

	public static ConfigEntry<bool> EnableCraftFromBackpack;

	public static ConfigEntry<bool> EnableCraftOutputToBackpack;

	public static ConfigEntry<ConsumptionPriority> MaterialConsumptionPriority;

	public static ConfigEntry<bool> LeaveOneItemInBackpack;

	public static ConfigEntry<bool> DisplayTotalIngredientCount;

	public static ConfigEntry<string> IngredientCountMatchPattern;

	private static Regex _cachedIngredientRegex;

	public static Regex IngredientRegex
	{
		get
		{
			if (_cachedIngredientRegex == null && !string.IsNullOrEmpty(IngredientCountMatchPattern?.Value))
			{
				try
				{
					_cachedIngredientRegex = new Regex(IngredientCountMatchPattern.Value, RegexOptions.Compiled);
				}
				catch (ArgumentException)
				{
					_cachedIngredientRegex = null;
				}
			}
			return _cachedIngredientRegex;
		}
	}

	static CraftFromBackpack()
	{
		ConfigRegistry.Waiter.StatusChanged += delegate
		{
			RegisterConfigurationFile();
		};
	}

	private static void RegisterConfigurationFile()
	{
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Enable Craft From Backpack", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 6
		}), ref EnableCraftFromBackpack);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Enable Craft Output To Backpack", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 5
		}), ref EnableCraftOutputToBackpack);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Material Consumption Priority", ConsumptionPriority.PlayerInventoryFirst, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 4
		}), ref MaterialConsumptionPriority);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Leave One Item In Backpack", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref LeaveOneItemInBackpack);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Display Total Ingredient Count", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 2
		}), ref DisplayTotalIngredientCount);
		ConfigSyncBase.UnsyncedConfig("Automation (Local Only)", "Ingredient Count Match Pattern", "\\d+[/(]\\d+", new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref IngredientCountMatchPattern);
		if (IngredientCountMatchPattern != null)
		{
			IngredientCountMatchPattern.SettingChanged += delegate
			{
				_cachedIngredientRegex = null;
			};
		}
	}

	public static bool CanCraftFromBackpack(Player player, out Inventory backpackInventory)
	{
		backpackInventory = null;
		try
		{
			if (PlayerExtensions.IsDedicatedOrHeadless())
			{
				return false;
			}
			if (!FeatureInitialized || EnableCraftFromBackpack == null || !EnableCraftFromBackpack.Value)
			{
				return false;
			}
			if (player == null || !player.IsBackpackEquipped())
			{
				return false;
			}
			BackpackComponent equippedBackpack = player.GetEquippedBackpack();
			if (equippedBackpack == null)
			{
				return false;
			}
			backpackInventory = equippedBackpack.GetInventory();
			return backpackInventory != null;
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error in CanCraftFromBackpack: " + ex.Message);
			return false;
		}
	}

	public static bool CanCraftOutputToBackpack(Player player, out Inventory backpackInventory)
	{
		backpackInventory = null;
		try
		{
			if (PlayerExtensions.IsDedicatedOrHeadless())
			{
				return false;
			}
			if (!FeatureInitialized || EnableCraftOutputToBackpack == null || !EnableCraftOutputToBackpack.Value)
			{
				return false;
			}
			if (player == null || !player.IsBackpackEquipped())
			{
				return false;
			}
			BackpackComponent equippedBackpack = player.GetEquippedBackpack();
			if (equippedBackpack == null)
			{
				return false;
			}
			backpackInventory = equippedBackpack.GetInventory();
			return backpackInventory != null;
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error in CanCraftOutputToBackpack: " + ex.Message);
			return false;
		}
	}

	public static int GetBackpackItemCount(Player player, string itemName, int quality = -1)
	{
		if (!CanCraftFromBackpack(player, out var backpackInventory))
		{
			return 0;
		}
		if (string.IsNullOrEmpty(itemName))
		{
			return 0;
		}
		int num = ((quality > 0) ? backpackInventory.CountItems(itemName, quality) : backpackInventory.CountItems(itemName));
		if (LeaveOneItemInBackpack != null && LeaveOneItemInBackpack.Value && num > 0)
		{
			num = Mathf.Max(0, num - 1);
		}
		return num;
	}

	public static int GetPlayerAvailableCount(Player player, string itemName, int itemQuality = -1)
	{
		if (player == null || string.IsNullOrEmpty(itemName))
		{
			return 0;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return 0;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		if (allItems == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && !itemData.m_equipped && itemData.m_shared != null && string.Equals(itemData.m_shared.m_name, itemName) && (itemQuality < 0 || itemData.m_quality == itemQuality))
			{
				num += itemData.m_stack;
			}
		}
		return num;
	}

	public static int GetBackpackAvailableCount(Inventory backpackInventory, string itemName, int itemQuality = -1)
	{
		if (backpackInventory == null || string.IsNullOrEmpty(itemName))
		{
			return 0;
		}
		List<ItemDrop.ItemData> allItems = backpackInventory.GetAllItems();
		if (allItems == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && itemData.m_shared != null && string.Equals(itemData.m_shared.m_name, itemName) && (itemQuality < 0 || itemData.m_quality == itemQuality))
			{
				num += itemData.m_stack;
			}
		}
		if (LeaveOneItemInBackpack != null && LeaveOneItemInBackpack.Value && num > 0)
		{
			num = Mathf.Max(0, num - 1);
		}
		return num;
	}

	public static void ProtectEquippedItems(Inventory playerInventory, string itemName)
	{
		if (playerInventory == null || playerInventory.m_inventory == null || string.IsNullOrEmpty(itemName))
		{
			return;
		}
		List<ItemDrop.ItemData> inventory = playerInventory.m_inventory;
		for (int i = 0; i < inventory.Count; i++)
		{
			ItemDrop.ItemData itemData = inventory[i];
			if (itemData == null || !itemData.m_equipped || itemData.m_shared == null || !string.Equals(itemData.m_shared.m_name, itemName))
			{
				continue;
			}
			bool flag = false;
			for (int j = i + 1; j < inventory.Count; j++)
			{
				ItemDrop.ItemData itemData2 = inventory[j];
				if (itemData2 != null && !itemData2.m_equipped && itemData2.m_shared != null && string.Equals(itemData2.m_shared.m_name, itemName))
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				inventory.RemoveAt(i);
				inventory.Add(itemData);
				i--;
			}
		}
	}

	public static int DeductBackpackCraftingItem(Player player, Inventory backpackInventory, string itemName, int amount, int itemQuality = -1)
	{
		if (amount <= 0 || player == null || backpackInventory == null || string.IsNullOrEmpty(itemName))
		{
			return amount;
		}
		ConsumptionPriority num = MaterialConsumptionPriority?.Value ?? ConsumptionPriority.PlayerInventoryFirst;
		int playerAvailableCount = GetPlayerAvailableCount(player, itemName, itemQuality);
		int backpackAvailableCount = GetBackpackAvailableCount(backpackInventory, itemName, itemQuality);
		int num2 = 0;
		num2 = ((num != ConsumptionPriority.BackpackFirst) ? Mathf.Min(Mathf.Max(0, amount - playerAvailableCount), backpackAvailableCount) : Mathf.Min(amount, backpackAvailableCount));
		if (num2 > 0)
		{
			try
			{
				backpackInventory.RemoveItem(itemName, num2, itemQuality);
			}
			catch (Exception ex)
			{
				AdventureBackpacks.Log?.Warning("Error removing " + itemName + " from backpack: " + ex.Message);
			}
		}
		return amount - num2;
	}

	private static void ConsumeFromPlayer(Player player, string itemName, ref int remaining, int itemQuality)
	{
		if (remaining <= 0 || player == null)
		{
			return;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		if (allItems == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData item in allItems.Where((ItemDrop.ItemData x) => x != null && !x.m_equipped && x.m_shared != null && string.Equals(x.m_shared.m_name, itemName) && (itemQuality < 0 || x.m_quality == itemQuality)).ToList())
		{
			if (remaining <= 0)
			{
				break;
			}
			if (item != null && item.m_stack > 0)
			{
				int num = Mathf.Min(item.m_stack, remaining);
				inventory.RemoveItem(item, num);
				remaining -= num;
			}
		}
	}

	private static void ConsumeFromBackpack(Inventory backpackInventory, string itemName, ref int remaining, int itemQuality)
	{
		if (remaining <= 0 || backpackInventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = backpackInventory.GetAllItems();
		if (allItems != null)
		{
			int num = allItems.Where((ItemDrop.ItemData x) => x != null && x.m_shared != null && string.Equals(x.m_shared.m_name, itemName) && (itemQuality < 0 || x.m_quality == itemQuality)).ToList().Sum((ItemDrop.ItemData x) => x.m_stack);
			if (LeaveOneItemInBackpack != null && LeaveOneItemInBackpack.Value && num > 0)
			{
				num = Mathf.Max(0, num - 1);
			}
			int num2 = Mathf.Min(remaining, num);
			if (num2 > 0)
			{
				backpackInventory.RemoveItem(itemName, num2, itemQuality);
				remaining -= num2;
			}
		}
	}

	public static int ConsumeCraftingItem(Player player, string itemName, int amount, int itemQuality = -1)
	{
		int remaining = amount;
		if (remaining <= 0 || player == null || string.IsNullOrEmpty(itemName) || PlayerExtensions.IsDedicatedOrHeadless())
		{
			return remaining;
		}
		try
		{
			if (CanCraftFromBackpack(player, out var backpackInventory) && backpackInventory != null)
			{
				remaining = DeductBackpackCraftingItem(player, backpackInventory, itemName, remaining, itemQuality);
			}
			if (remaining > 0)
			{
				ConsumeFromPlayer(player, itemName, ref remaining, itemQuality);
			}
		}
		catch (Exception ex)
		{
			AdventureBackpacks.Log?.Warning("Error during ConsumeCraftingItem for " + itemName + ": " + ex.Message);
		}
		return remaining;
	}
}
