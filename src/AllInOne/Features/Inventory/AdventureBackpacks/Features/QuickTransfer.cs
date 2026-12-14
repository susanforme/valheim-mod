using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Features;

public static class QuickTransfer
{
	[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	[HarmonyPriority(800)]
	private static class OnRightClickItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
		{
			if (!FeatureInitialized || Player.m_localPlayer == null || __instance == null || item == null || __instance.m_currentContainer == null || !__instance.IsContainerOpen() || !EnableQuickTransfer.Value)
			{
				return;
			}
			if (Chainloader.PluginInfos.ContainsKey("blumaye.quicktransfer"))
			{
				AdventureBackpacks.Log.Warning("blumaye.quicktransfer mod is enabled. Adventure Backpack's Quick Transfer disabled.");
			}
			else
			{
				if (item.m_equipped)
				{
					return;
				}
				if (item.IsEquipable() && grid.m_inventory == Player.m_localPlayer.GetInventory())
				{
					switch (item.m_shared.m_itemType)
					{
					case ItemDrop.ItemData.ItemType.Helmet:
						if (Player.m_localPlayer.m_helmetItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.Chest:
						if (Player.m_localPlayer.m_chestItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.Legs:
						if (Player.m_localPlayer.m_legItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.OneHandedWeapon:
					case ItemDrop.ItemData.ItemType.Bow:
					case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
						if (Player.m_localPlayer.m_rightItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.Shoulder:
						if (Player.m_localPlayer.m_shoulderItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.Utility:
						if (Player.m_localPlayer.m_utilityItem == null)
						{
							return;
						}
						break;
					case ItemDrop.ItemData.ItemType.Shield:
						if (Player.m_localPlayer.m_leftItem == null)
						{
							return;
						}
						break;
					}
				}
				Inventory inventory = __instance.m_currentContainer.GetInventory();
				if (item.IsBackpack() && inventory.IsBackPackInventory())
				{
					return;
				}
				Inventory inventory2 = Player.m_localPlayer.GetInventory();
				if (inventory2 != null && inventory != null && !(grid == null))
				{
					_inventoryGuiInstance = __instance;
					if (grid.m_inventory == inventory)
					{
						_fromInventory = inventory;
						_toInventory = inventory2;
					}
					else
					{
						_fromInventory = inventory2;
						_toInventory = inventory;
					}
					_processingRightClick = true;
				}
			}
		}

		private static void Postfix()
		{
			_processingRightClick = false;
			_toInventory = null;
			_fromInventory = null;
			_inventoryGuiInstance = null;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UseItem")]
	[HarmonyPriority(800)]
	private static class UseItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(ItemDrop.ItemData item)
		{
			if (PlayerExtensions.IsDedicatedOrHeadless() || !_processingRightClick)
			{
				return true;
			}
			if (_toInventory == null || _toInventory.m_inventory == null || _fromInventory == null || _fromInventory.m_inventory == null || _inventoryGuiInstance == null || item == null || item.m_shared == null)
			{
				return true;
			}
			_toInventory.MoveItemToThis(_fromInventory, item);
			if (_inventoryGuiInstance != null && _inventoryGuiInstance.m_moveItemEffects != null && _inventoryGuiInstance.m_moveItemEffects.m_effectPrefabs != null && _inventoryGuiInstance.transform != null)
			{
				_inventoryGuiInstance.m_moveItemEffects.Create(_inventoryGuiInstance.transform.position, Quaternion.identity);
			}
			return false;
		}
	}

	public static bool FeatureInitialized;

	public static ConfigEntry<bool> EnableQuickTransfer;

	private static InventoryGui _inventoryGuiInstance;

	private static Inventory _fromInventory;

	private static Inventory _toInventory;

	private static bool _processingRightClick;

	static QuickTransfer()
	{
		ConfigRegistry.Waiter.StatusChanged += delegate
		{
			RegisterConfiguraitonFile();
		};
	}

	private static void RegisterConfiguraitonFile()
	{
		ConfigSyncBase.UnsyncedConfig("Local Config", "Enable Quick Right Click Item Transfer", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 5
		}), ref EnableQuickTransfer);
	}
}
