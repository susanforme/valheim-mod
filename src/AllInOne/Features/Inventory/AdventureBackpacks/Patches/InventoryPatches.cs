using System;
using System.Collections.Generic;
using System.Linq;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Managers;

namespace AdventureBackpacks.Patches;

public static class InventoryPatches
{
	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class InventoryChangedCallbackGuardPatch
	{
		private static bool _hasLoggedOnChangedError;

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, out Action __state)
		{
			__state = null;
			if (__instance != null && !__instance.m_temoraryInventory && __instance.m_onChanged != null && __instance.IsBackPackInventory())
			{
				__state = __instance.m_onChanged;
				__instance.m_onChanged = null;
			}
		}

		[HarmonyPriority(0)]
		private static Exception Finalizer(Inventory __instance, Action __state, Exception __exception)
		{
			if (__state == null || __instance == null)
			{
				return __exception;
			}
			Action onChanged = __instance.m_onChanged;
			__instance.m_onChanged = (Action)Delegate.Combine(__state, onChanged);
			if (__exception != null)
			{
				return __exception;
			}
			Delegate[] invocationList = __state.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				if (!(invocationList[i] is Action action))
				{
					continue;
				}
				UnityEngine.Object obj = action.Target as UnityEngine.Object;
				if (action.Target is UnityEngine.Object && obj == null)
				{
					__instance.m_onChanged = (Action)Delegate.Remove(__instance.m_onChanged, action);
					LogPrunedSubscriber(action, null);
					continue;
				}
				try
				{
					action();
				}
				catch (Exception ex)
				{
					__instance.m_onChanged = (Action)Delegate.Remove(__instance.m_onChanged, action);
					LogPrunedSubscriber(action, ex);
				}
			}
			return null;
		}

		private static void LogPrunedSubscriber(Action callback, Exception ex)
		{
			if (!_hasLoggedOnChangedError && AdventureBackpacks.Log != null)
			{
				_hasLoggedOnChangedError = true;
				string text = ((callback.Method != null && callback.Method.DeclaringType != null) ? callback.Method.DeclaringType.FullName : "UnknownType");
				string text2 = ((callback.Method != null) ? callback.Method.Name : "UnknownMethod");
				if (ex != null)
				{
					AdventureBackpacks.Log.Warning("Removed faulty external Inventory.m_onChanged subscriber (" + text + "." + text2 + ") from backpack inventory after exception: " + ex.Message);
				}
				else
				{
					AdventureBackpacks.Log.Warning("Removed destroyed Unity Inventory.m_onChanged subscriber (" + text + "." + text2 + ") from backpack inventory.");
				}
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class InventoryChangedPatch
	{
		private static bool _propagatingInventoryChanged;

		private static bool _hasLoggedPropagateError;

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		internal static void RegisterBackpackItems(Player player, Inventory backpackInventory)
		{
			if (player == null || player.m_isLoading || backpackInventory == null)
			{
				return;
			}
			List<ItemDrop.ItemData> allItems = backpackInventory.GetAllItems();
			if (allItems == null)
			{
				return;
			}
			PlayerProfile playerProfile = ((Game.instance != null) ? Game.instance.GetPlayerProfile() : null);
			bool flag = Tutorial.instance != null;
			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData itemData = allItems[i];
				if (itemData == null || itemData.m_shared == null)
				{
					continue;
				}
				player.AddKnownItem(itemData);
				if (playerProfile != null)
				{
					bool flag2 = itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy && itemData.m_pickedUp;
					if (!itemData.m_pickedUp)
					{
						itemData.m_pickedUp = true;
						playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
						playerProfile.IncrementStatItemPickup(itemData.m_shared.m_name, itemData.m_stack, itemData.m_cheated);
					}
					else if (flag2 && playerProfile.m_playerStats != null)
					{
						int currentAchievementDifficultyIndex = Achievements.GetCurrentAchievementDifficultyIndex();
						bool num = playerProfile.m_playerStats.Length > 1 && playerProfile.m_playerStats[1]?.m_itemPickupStats != null && !playerProfile.m_playerStats[1].m_itemPickupStats.ContainsKey(itemData.m_shared.m_name);
						bool flag3 = currentAchievementDifficultyIndex >= 0 && currentAchievementDifficultyIndex < playerProfile.m_playerStats.Length && playerProfile.m_playerStats[currentAchievementDifficultyIndex]?.m_itemPickupStats != null && !playerProfile.m_playerStats[currentAchievementDifficultyIndex].m_itemPickupStats.ContainsKey(itemData.m_shared.m_name);
						if (num || flag3)
						{
							playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
							playerProfile.IncrementStatItemPickup(itemData.m_shared.m_name, itemData.m_stack, itemData.m_cheated);
						}
					}
				}
				if (!flag)
				{
					continue;
				}
				string name = itemData.m_shared.m_name;
				switch (name)
				{
				case "$item_hammer":
					player.ShowTutorial("hammer");
					break;
				case "$item_hoe":
					player.ShowTutorial("hoe");
					break;
				case "$item_bellfragment":
					player.ShowTutorial("bellfragment");
					break;
				case "$item_pickaxe_antler":
					player.ShowTutorial("pickaxe");
					break;
				default:
					if (name.CustomStartsWith("$item_shield"))
					{
						player.ShowTutorial("shield");
						break;
					}
					goto case null;
				case null:
					if (name != null && name.CustomStartsWith("$item_mold"))
					{
						player.ShowTutorial("mold");
					}
					else if (name == "$item_frozenking_drop")
					{
						player.ShowTutorial("sacrificialblood");
					}
					break;
				}
				if (name == "$item_trophy_eikthyr")
				{
					player.ShowTutorial("boss_trophy");
				}
				switch (name)
				{
				case "$item_wishbone":
					player.ShowTutorial("wishbone");
					continue;
				case "$item_copperore":
				case "$item_tinore":
					player.ShowTutorial("ore");
					continue;
				}
				if (itemData.m_shared.m_food > 0f || itemData.m_shared.m_foodStamina > 0f)
				{
					player.ShowTutorial("food");
				}
				else if (itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket)
				{
					player.ShowTutorial("trinket");
				}
			}
		}

		private static void PropagateOnInventoryChanged(Player player, Inventory backpackInventory)
		{
			if (player == null || player.m_isLoading || backpackInventory == null || _propagatingInventoryChanged || player.m_inventory == null || player.m_nview == null || !player.m_nview.IsValid() || ObjectDB.instance == null || Game.instance == null || Game.instance.GetPlayerProfile() == null || ZoneSystem.instance == null || Tutorial.instance == null)
			{
				return;
			}
			_propagatingInventoryChanged = true;
			try
			{
				RegisterBackpackItems(player, backpackInventory);
				player.OnInventoryChanged();
			}
			catch (Exception arg)
			{
				if (!_hasLoggedPropagateError && AdventureBackpacks.Log != null)
				{
					_hasLoggedPropagateError = true;
					AdventureBackpacks.Log.Error($"Exception in PropagateOnInventoryChanged: {arg}");
				}
			}
			finally
			{
				_propagatingInventoryChanged = false;
			}
		}

		private static void Postfix(Inventory __instance)
		{
			if (__instance == null || Player.m_localPlayer == null)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (!__instance.IsBackPackInventory())
			{
				return;
			}
			AdventureBackpacks.Log.Debug($"#### Patch Inventory Changed: {__instance.m_name} (HashCode: {__instance.GetHashCode()}, Slots: {__instance.m_inventory.Count})");
			if (!localPlayer.IsBackpackEquipped())
			{
				return;
			}
			BackpackComponent equippedBackpack = localPlayer.GetEquippedBackpack();
			if (equippedBackpack != null)
			{
				Inventory inventory = equippedBackpack.GetInventory();
				AdventureBackpacks.Log.Debug("########################################");
				AdventureBackpacks.Log.Debug("####       Inventory.Changed       #####");
				AdventureBackpacks.Log.Debug($"Changed Inventory: {__instance.m_name} (HashCode: {__instance.GetHashCode()})");
				AdventureBackpacks.Log.Debug("Backpack Item: " + equippedBackpack.Item?.m_shared?.m_name);
				AdventureBackpacks.Log.Debug($"Backpack Inventory: {inventory?.m_name} (HashCode: {inventory?.GetHashCode()})");
				AdventureBackpacks.Log.Debug("########################################");
				if (inventory == __instance)
				{
					AdventureBackpacks.Log.Debug($"#### Before Save BackpackComponent Inventory Count: {inventory.m_inventory.Count}");
					if (equippedBackpack.IsLoadingInventory)
					{
						AdventureBackpacks.Log.Debug("Bypassing Save - Inventory Is Loading ----->");
					}
					else
					{
						equippedBackpack.Save(__instance);
						PropagateOnInventoryChanged(localPlayer, __instance);
					}
					AdventureBackpacks.Log.Debug($"#### After Save BackpackComponent Inventory Count: {inventory.m_inventory.Count}");
					return;
				}
				Container backpackContainerProxy = localPlayer.GetBackpackContainerProxy(createIfMissing: false);
				if (backpackContainerProxy != null && backpackContainerProxy.m_inventory == __instance)
				{
					equippedBackpack.SetInventory(__instance);
					if (!equippedBackpack.IsLoadingInventory)
					{
						PropagateOnInventoryChanged(localPlayer, __instance);
					}
					return;
				}
				ItemDrop.ItemData itemData = (localPlayer.GetInventory()?.GetAllItems())?.FirstOrDefault((ItemDrop.ItemData i) => i.IsBackpack() && i.Data().Get<BackpackComponent>()?.GetInventory() == __instance);
				if (itemData != null)
				{
					BackpackComponent backpackComponent = itemData.Data().Get<BackpackComponent>();
					if (backpackComponent != null && !backpackComponent.IsLoadingInventory)
					{
						backpackComponent.Save(__instance);
					}
				}
			}
			else
			{
				AdventureBackpacks.Log.Warning("#### Player.IsBackpackEquipped() was true, but GetEquippedBackpack() returned null!");
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "GetAllPieceTables")]
	private static class GetAllPieceTablesPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Inventory __instance, List<PieceTable> tables)
		{
			if (__instance == null || tables == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory() || !Player.m_localPlayer.IsBackpackEquipped())
			{
				return;
			}
			Inventory inventory = Player.m_localPlayer.GetEquippedBackpack()?.GetInventory();
			if (inventory == null || inventory == __instance || inventory.m_inventory == null)
			{
				return;
			}
			for (int i = 0; i < inventory.m_inventory.Count; i++)
			{
				ItemDrop.ItemData itemData = inventory.m_inventory[i];
				if (itemData != null && itemData.m_shared != null && itemData.m_shared.m_buildPieces != null && !tables.Contains(itemData.m_shared.m_buildPieces))
				{
					tables.Add(itemData.m_shared.m_buildPieces);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDropOutside")]
	[HarmonyPriority(800)]
	private static class OnDropOutsideItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Prefix(InventoryGui __instance)
		{
			if (!(__instance == null) && __instance.m_dragItem != null)
			{
				if (__instance.m_dragItem.IsBackpack() && __instance.m_dragItem.m_stack == 0)
				{
					__instance.m_dragItem.m_stack = 1;
				}
				_droppingOutside = true;
			}
		}

		private static void Postfix()
		{
			_droppingOutside = false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropItem", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	[HarmonyPriority(800)]
	private static class HumanoidDropItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Prefix(ItemDrop.ItemData item)
		{
			_droppingOutside = true;
		}

		private static void Postfix()
		{
			_droppingOutside = false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "RemoveItem", new Type[] { typeof(ItemDrop.ItemData) })]
	[HarmonyPriority(800)]
	private static class RemoveItem1Patch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null || __instance == null)
			{
				return true;
			}
			if (!RemoveItemPrefix(__instance, item))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "RemoveItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	[HarmonyPriority(800)]
	private static class RemoveItem2Patch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null || __instance == null)
			{
				return true;
			}
			if (!RemoveItemPrefix(__instance, item))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "RemoveOneItem", new Type[] { typeof(ItemDrop.ItemData) })]
	[HarmonyPriority(800)]
	private static class RemoveItem3Patch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null || __instance == null)
			{
				return true;
			}
			if (!RemoveItemPrefix(__instance, item))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "CanAddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	[HarmonyPriority(800)]
	private static class CanAddItemPatch
	{
		private static bool _evaluatingCanAddItem;

		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, int stack, ref bool __result)
		{
			if (_evaluatingCanAddItem)
			{
				return true;
			}
			if (item == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
			{
				return true;
			}
			if (_movingItemBetweenContainers)
			{
				return true;
			}
			_evaluatingCanAddItem = true;
			try
			{
				if (StoreToBackpack.CanInventoryAccept(__instance, item, stack))
				{
					return true;
				}
				if (CraftingContext.IsActive && !item.IsBackpack() && !item.TryGetBackpackItem(out var _) && CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out var backpackInventory) && StoreToBackpack.CanInventoryAccept(backpackInventory, item, stack))
				{
					__result = true;
					return false;
				}
				if (StoreToBackpack.ShouldStoreToBackpack(Player.m_localPlayer, item, out var _))
				{
					__result = true;
					return false;
				}
				return true;
			}
			finally
			{
				_evaluatingCanAddItem = false;
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	[HarmonyPriority(800)]
	private static class AddItemPatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (item == null)
			{
				return false;
			}
			if (item.IsBackpack() && __instance.HaveEmptySlot())
			{
				bool flag = Backpacks.CheckForInception(__instance, item);
				if (flag && !_movingItemBetweenContainers)
				{
					ItemsAddedQueue.Enqueue(new KeyValuePair<ItemDrop.ItemData, DateTime>(item, DateTime.Now));
				}
				__result = flag;
				return flag;
			}
			if (Player.m_localPlayer != null && __instance == Player.m_localPlayer.GetInventory() && !_movingItemBetweenContainers)
			{
				if (CraftingContext.IsActive && !item.IsBackpack() && !item.TryGetBackpackItem(out var _) && CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out var backpackInventory) && !StoreToBackpack.CanInventoryAccept(__instance, item, item.m_stack) && StoreToBackpack.TryStoreItem(Player.m_localPlayer, item, backpackInventory))
				{
					__result = true;
					return false;
				}
				if (StoreToBackpack.ShouldStoreToBackpack(Player.m_localPlayer, item, out var backpackInventory2) && StoreToBackpack.TryStoreItem(Player.m_localPlayer, item, backpackInventory2))
				{
					__result = true;
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(Vector2i),
		typeof(bool),
		typeof(bool),
		typeof(bool)
	})]
	[HarmonyPriority(800)]
	private static class AddItemCraftPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(Inventory __instance, string name, int stack, int quality, int variant, long crafterID, string crafterName, Vector2i position, bool cheated, bool pickedUp, bool dropIfFullInv, ref ItemDrop.ItemData __result)
		{
			if (!CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance == null || __instance != Player.m_localPlayer.GetInventory())
			{
				return true;
			}
			if (_movingItemBetweenContainers || ObjectDB.instance == null)
			{
				return true;
			}
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(name);
			if (itemPrefab == null)
			{
				return true;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null || component.m_itemData == null)
			{
				return true;
			}
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData.IsBackpack() || itemData.TryGetBackpackItem(out var _))
			{
				return true;
			}
			if (StoreToBackpack.CanInventoryAccept(__instance, itemData, stack))
			{
				return true;
			}
			if (CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out var backpackInventory) && StoreToBackpack.CanInventoryAccept(backpackInventory, itemData, stack))
			{
				ItemDrop.ItemData itemData2 = backpackInventory.AddItem(name, stack, quality, variant, crafterID, crafterName, new Vector2i(-1, -1), cheated, pickedUp, dropIfFullInv);
				if (itemData2 != null)
				{
					__result = itemData2;
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "RemoveItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	[HarmonyPriority(600)]
	private static class RemoveItemByNamePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(Inventory __instance, string name, ref int amount, int itemQuality)
		{
			if (!CraftingContext.IsActive || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
			{
				return true;
			}
			if (amount <= 0 || string.IsNullOrEmpty(name))
			{
				return true;
			}
			if (CraftFromBackpack.CanCraftFromBackpack(Player.m_localPlayer, out var backpackInventory))
			{
				CraftFromBackpack.ProtectEquippedItems(__instance, name);
				int num = CraftFromBackpack.DeductBackpackCraftingItem(Player.m_localPlayer, backpackInventory, name, amount, itemQuality);
				if (num <= 0)
				{
					return false;
				}
				amount = num;
				return true;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "CountItems", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(bool)
	})]
	[HarmonyPriority(600)]
	private static class CountItemsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Inventory __instance, string name, int quality, ref int __result)
		{
			if (__instance == null || !CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance != Player.m_localPlayer.GetInventory())
			{
				return;
			}
			List<ItemDrop.ItemData> allItems = __instance.GetAllItems();
			if (allItems != null)
			{
				int num = 0;
				for (int i = 0; i < allItems.Count; i++)
				{
					ItemDrop.ItemData itemData = allItems[i];
					if (itemData != null && itemData.m_equipped && itemData.m_shared != null && string.Equals(itemData.m_shared.m_name, name) && (quality <= 0 || itemData.m_quality == quality))
					{
						num += itemData.m_stack;
					}
				}
				if (num > 0)
				{
					__result = Mathf.Max(0, __result - num);
				}
			}
			if (CraftingContext.CanCraftFromBackpack && CraftingContext.ActiveBackpackInventory != null)
			{
				int num2 = ((quality > 0) ? CraftingContext.ActiveBackpackInventory.CountItems(name, quality) : CraftingContext.ActiveBackpackInventory.CountItems(name));
				if (CraftFromBackpack.LeaveOneItemInBackpack != null && CraftFromBackpack.LeaveOneItemInBackpack.Value && num2 > 0)
				{
					num2 = Mathf.Max(0, num2 - 1);
				}
				__result += num2;
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "HaveItem", new Type[]
	{
		typeof(string),
		typeof(bool)
	})]
	[HarmonyPriority(600)]
	private static class HaveItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Inventory __instance, string name, ref bool __result)
		{
			if (__result || !CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance != Player.m_localPlayer.GetInventory() || !CraftingContext.CanCraftFromBackpack || CraftingContext.ActiveBackpackInventory == null)
			{
				return;
			}
			int num = CraftingContext.ActiveBackpackInventory.CountItems(name);
			if (CraftFromBackpack.LeaveOneItemInBackpack != null && CraftFromBackpack.LeaveOneItemInBackpack.Value)
			{
				if (num > 1)
				{
					__result = true;
				}
			}
			else if (num > 0)
			{
				__result = true;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(Vector2i)
	})]
	[HarmonyPriority(800)]
	private static class InventoryGridDropItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, int amount, Vector2i pos)
		{
			ItemDrop.ItemData itemAt = __instance.m_inventory.GetItemAt(pos.x, pos.y);
			if (itemAt == item)
			{
				return true;
			}
			if (itemAt == null || (!(itemAt.m_shared.m_name != item.m_shared.m_name) && (item.m_shared.m_maxQuality <= 1 || itemAt.m_quality == item.m_quality) && itemAt.m_shared.m_maxStackSize != 1) || item.m_stack != amount)
			{
				return true;
			}
			if (itemAt.IsBackpack() && fromInventory.IsBackPackInventory())
			{
				return Backpacks.CheckForInception(fromInventory, itemAt);
			}
			if (item.IsBackpack() && __instance.m_inventory.IsBackPackInventory())
			{
				return Backpacks.CheckForInception(__instance.m_inventory, item);
			}
			_movingItemBetweenContainers = true;
			return true;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveAll", new Type[] { typeof(Inventory) })]
	[HarmonyPriority(800)]
	private static class MoveAllPatch
	{
		private static void Prefix(Inventory fromInventory, Inventory __instance)
		{
			AdventureBackpacks.PushBypassMoveProtection();
			if (fromInventory != null && !__instance.IsBackPackInventory())
			{
				_movingItemBetweenContainers = true;
			}
		}

		private static void Finalizer()
		{
			_movingItemBetweenContainers = false;
			AdventureBackpacks.PopBypassMoveProtection();
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int)
	})]
	[HarmonyPriority(800)]
	private static class MoveItemToThisPatch
	{
		private static bool Prefix(Inventory __0, ItemDrop.ItemData __1, int __2, int __3, int __4, Inventory __instance)
		{
			if (__0 == null || __1 == null)
			{
				return false;
			}
			if (!__instance.IsBackPackInventory())
			{
				_movingItemBetweenContainers = true;
				return true;
			}
			return Backpacks.CheckForInception(__instance, __1);
		}

		private static void Postfix()
		{
			_movingItemBetweenContainers = false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData)
	})]
	[HarmonyPriority(800)]
	private static class MoveItemToThisOtherPatch
	{
		private static bool Prefix(Inventory __0, ItemDrop.ItemData __1, Inventory __instance)
		{
			if (__0 == null || __1 == null)
			{
				return false;
			}
			if (!__instance.IsBackPackInventory())
			{
				_movingItemBetweenContainers = true;
				return true;
			}
			return Backpacks.CheckForInception(__instance, __1);
		}

		private static void Postfix()
		{
			_movingItemBetweenContainers = false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "UpdateTotalWeight")]
	private static class UpdateTotalWeightPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Inventory __instance)
		{
			if (__instance == null || Player.m_localPlayer == null)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (__instance.IsBackPackInventory() && localPlayer.IsBackpackEquipped())
			{
				BackpackComponent equippedBackpack = localPlayer.GetEquippedBackpack();
				if (equippedBackpack != null && equippedBackpack.GetInventory() == __instance)
				{
					localPlayer.GetInventory()?.UpdateTotalWeight();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "IsTeleportable")]
	internal static class IsTeleportablePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		internal static bool IsBackpackTeleportable(BackpackComponent backpack, bool allowAllItems)
		{
			if (backpack == null)
			{
				return true;
			}
			backpack.UpdateTeleportableStatus();
			return backpack.GetInventory()?.IsTeleportable(allowAllItems) ?? true;
		}

		private static void Postfix(Inventory __instance, bool allowAllItems, ref bool __result)
		{
			if (!__result || __instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
			{
				return;
			}
			if (Player.m_localPlayer.IsBackpackEquipped())
			{
				BackpackComponent equippedBackpack = Player.m_localPlayer.GetEquippedBackpack();
				if (equippedBackpack != null && !IsBackpackTeleportable(equippedBackpack, allowAllItems))
				{
					__result = false;
					return;
				}
			}
			List<ItemDrop.ItemData> allItems = __instance.GetAllItems();
			if (allItems == null)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in allItems)
			{
				if (item != null && item.IsBackpack())
				{
					BackpackComponent backpackComponent = item.Data()?.GetOrCreate<BackpackComponent>();
					if (backpackComponent != null && !IsBackpackTeleportable(backpackComponent, allowAllItems))
					{
						__result = false;
						break;
					}
				}
			}
		}
	}

	private static bool _movingItemBetweenContainers;

	private static bool _droppingOutside;

	private static readonly Queue<KeyValuePair<ItemDrop.ItemData, DateTime>> ItemsAddedQueue = new Queue<KeyValuePair<ItemDrop.ItemData, DateTime>>();

	private static bool IsItemFromQueue(this ItemDrop.ItemData item)
	{
		if (ItemsAddedQueue.Any((KeyValuePair<ItemDrop.ItemData, DateTime> x) => x.Key.Equals(item)))
		{
			AdventureBackpacks.Log.Debug("Item " + item.m_shared.m_name + " Found!");
			return true;
		}
		AdventureBackpacks.Log.Debug("Item Not Found!");
		return false;
	}

	public static void ProcessItemsAddedQueue()
	{
		while (ItemsAddedQueue.Any() && DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds > 0.5)
		{
			AdventureBackpacks.Log.Debug($"Process Cache Removing {ItemsAddedQueue.Peek().Key.m_shared.m_name} for Date {ItemsAddedQueue.Peek().Value} with a difference of {DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds} total seconds.");
			ItemsAddedQueue.Dequeue();
		}
	}

	private static bool RemoveItemPrefix(Inventory __instance, ItemDrop.ItemData item)
	{
		if (__instance == null || Player.m_localPlayer == null)
		{
			return true;
		}
		if (_movingItemBetweenContainers || _droppingOutside)
		{
			return true;
		}
		if (CraftingContext.IsActive)
		{
			return true;
		}
		if (AdventureBackpacks.QuickDropping || AdventureBackpacks.BypassMoveProtection)
		{
			return true;
		}
		if (Player.m_localPlayer.IsDead())
		{
			return true;
		}
		if (__instance != Player.m_localPlayer.GetInventory())
		{
			return true;
		}
		if (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && !InventoryGui.instance.m_currentContainer.IsBackpackProxy() && __instance == InventoryGui.instance.m_currentContainer.GetInventory())
		{
			return true;
		}
		if (!item.TryGetBackpackItem(out var _))
		{
			return true;
		}
		AdventureBackpacks.Log.Debug("Checking for Backpack " + item.m_shared.m_name);
		if (item.IsItemFromQueue())
		{
			AdventureBackpacks.Log.Debug("Exiting RemoveItem for " + item.m_shared.m_name);
			return true;
		}
		BackpackComponent backpackComponent = item.Data().GetOrCreate<BackpackComponent>();
		if (backpackComponent == null || backpackComponent.ReadFailed) return false;
		Inventory inventory = backpackComponent.GetInventory();
		if (inventory == null || inventory.m_inventory.Count == 0)
		{
			return true;
		}
		if (!Backpacks.UnloadBeforeRemoval(Player.m_localPlayer, item))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_yard_sale_blocked");
			return false;
		}
		return true;
	}
}
