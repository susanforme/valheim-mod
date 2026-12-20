using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class ItemsSlotsValidation
{
	internal static class SlotsValidation
	{
		[HarmonyPatch(typeof(Humanoid), "SetupEquipment")]
		private static class Humanoid_SetupEquipment_MarkSlotsDirty
		{
			private static void Postfix(Humanoid __instance)
			{
				if (__instance is Player player && Slots.IsValidPlayer(player) && !player.m_isLoading)
				{
					MarkDirty();
				}
			}
		}

		[HarmonyPatch(typeof(Player), "OnInventoryChanged")]
		private static class Player_OnInventoryChanged_ValidateInventory
		{
			[HarmonyPostfix]
			private static void AllInOne_ValidateInventory(Player __instance)
			{
				Slots.ClearCachedItems();
				if (Slots.IsValidPlayer(__instance) && !__instance.m_isLoading)
				{
					var gui = InventoryGui.instance;
					if (gui && gui.m_dragGo && gui.m_dragInventory == Slots.PlayerInventory) EquipmentPanel.MarkDirty();
					ItemsValidation.MarkDirty();
					MarkDirty();
				}
			}
		}

		private static bool isDirty;

		internal static bool IsDirty => isDirty;

		internal static void MarkDirty()
		{
			isDirty = true;
		}

		internal static void Validate()
		{
			if (!isDirty || !Player.m_localPlayer || Player.m_localPlayer.m_isLoading || Slots.PlayerInventory == null)
			{
				return;
			}
			isDirty = false;
			using (PlayerInventoryOperations.Batch(Slots.PlayerInventory))
			{
				PlayerInventoryOperations.EnsureCurrentGeometry();
				for (int i = 0; i < Slots.slots.Length; i++)
				{
					Slots.Slot slot = Slots.slots[i];
					ItemDrop.ItemData item = slot.Item;
					if (item == null)
					{
						continue;
					}
					if (item.m_gridPos != slot.GridPosition)
					{
						slot.ClearItemCache();
					}
					else
					{
						if (PlayerInventoryOperations.IsPlacementValid(item, out var issue, out var _))
						{
							continue;
						}
						SlotSettings.LogInfo($"SlotValidation: Item {item.m_shared.m_name} no longer has a valid placement in slot {slot}");
						if ((!item.m_equipped && !Player.m_localPlayer.IsItemEquiped(item)) || !TryPlaceEquippedItem(item))
						{
							if (issue == PlayerInventoryOperations.PlacementIssue.InactiveSlot || issue == PlayerInventoryOperations.PlacementIssue.InvalidForSlot)
							{
								TryRelocateInvalidSlotWithoutDisplacing(item);
							}
							else
							{
								PlayerInventoryOperations.RelocateToBestAvailable(item, deferIfNoSpace: true);
							}
						}
					}
				}
			}
		}
	}

	internal static class ItemsValidation
	{
		[HarmonyPatch(typeof(Inventory), "MoveAll")]
		internal static class Inventory_MoveAll_ValidateItemPositions
		{
			private static void Postfix(Inventory __instance, Inventory fromInventory)
			{
				if (__instance == Slots.PlayerInventory || fromInventory == Slots.PlayerInventory)
				{
					MarkDirty();
					SlotsValidation.MarkDirty();
				}
			}
		}

		[HarmonyPatch(typeof(TombStone), "EasyFitInInventory")]
		internal static class TombStone_EasyFitInInventory_ValidateItemPositions
		{
			private static void Postfix(Player player)
			{
				if (Slots.IsValidPlayer(player))
				{
					MarkDirty();
					SlotsValidation.MarkDirty();
				}
			}
		}

		[HarmonyPatch]
		public static class Humanoid_OnEquipUnequip
		{
			private static IEnumerable<MethodBase> TargetMethods()
			{
				yield return AccessTools.Method(typeof(Humanoid), "EquipItem");
				yield return AccessTools.Method(typeof(Humanoid), "UnequipItem");
			}

			private static void Prefix(Humanoid __instance)
			{
				if (Slots.IsValidPlayer(__instance))
				{
					MarkDirty();
					SlotsValidation.MarkDirty();
				}
			}
		}

		private static bool isDirty;

		internal static bool IsDirty => isDirty;

		internal static void MarkDirty()
		{
			isDirty = true;
		}

		internal static void Validate()
		{
			if (!isDirty || !Player.m_localPlayer || Player.m_localPlayer.m_isLoading || Slots.PlayerInventory?.m_inventory == null)
			{
				return;
			}
			isDirty = false;
			using (PlayerInventoryOperations.Batch(Slots.PlayerInventory))
			{
				PlayerInventoryOperations.EnsureCurrentGeometry();
				PlayerInventoryOperations.RepairStructuralIntegrity();
				List<ItemDrop.ItemData> list = (from entry in Slots.PlayerInventory.m_inventory.Select((ItemDrop.ItemData item, int index) => new
					{
						Item = item,
						Index = index
					})
					orderby entry.Item?.m_gridPos.y ?? int.MaxValue, entry.Item?.m_gridPos.x ?? int.MaxValue, entry.Index
					select entry.Item).ToList();
				foreach (ItemDrop.ItemData item in list)
				{
					if (item == null)
					{
						continue;
					}
					if (!PlayerInventoryOperations.IsPlacementValid(item, out var issue, out _))
					{
						SlotSettings.LogWarning($"ItemsValidation: Item {item.m_shared.m_name} {item.m_gridPos} has invalid placement: {PlayerInventoryOperations.DescribePlacementIssue(issue)}");
						if (issue == PlayerInventoryOperations.PlacementIssue.InvalidStack)
						{
							PlayerInventoryOperations.Remove(item);
							continue;
						}
						bool equipped = item.m_equipped || Slots.CurrentPlayer?.IsItemEquiped(item) == true;
						if (!equipped || !TryPlaceEquippedItem(item))
						{
							bool moved = issue is PlayerInventoryOperations.PlacementIssue.InactiveSlot or PlayerInventoryOperations.PlacementIssue.InvalidForSlot
								? TryRelocateInvalidSlotWithoutDisplacing(item)
								: PlayerInventoryOperations.RelocateToBestAvailable(item, deferIfNoSpace: true);
							if (!moved) continue;
						}
						if (!Slots.PlayerInventory.ContainsItem(item)) continue;
						if (!PlayerInventoryOperations.IsPlacementValid(item, out issue, out _))
						{
							SlotSettings.LogWarning($"ItemsValidation: Item {item.m_shared.m_name} remains invalid after relocation attempt: {PlayerInventoryOperations.DescribePlacementIssue(issue)}");
							continue;
						}
					}
					if (EquippedItemNeedsEquipmentSlot(item))
					{
						SlotSettings.LogInfo($"ItemsValidation: Equipped item {item.m_shared.m_name} {item.m_gridPos} is not in its preferred equipment slot");
						TryPlaceEquippedItem(item);
					}
				}
				if (!PlayerInventoryOperations.IsInventoryPlacementValid(out var invalidItem, out var issue2))
				{
					string text = invalidItem?.m_shared?.m_name ?? "<unknown>";
					SlotSettings.LogWarning("ItemsValidation: Player inventory placement invariant is still broken by " + text + ": " + PlayerInventoryOperations.DescribePlacementIssue(issue2));
				}
				foreach (ItemDrop.ItemData item2 in Slots.PlayerInventory.m_inventory.ToList())
				{
					if (item2 != null && PlayerInventoryOperations.IsPlacementValid(item2, out var _, out var slot2) && slot2 != null)
					{
						Slots.PruneLastEquippedSlotFromItem(item2);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_DeferValidationUntilAllPostfixesFinish
	{
		[HarmonyPriority(800)]
		private static void Prefix()
		{
			playerLoadDepth++;
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer()
		{
			playerLoadDepth = Math.Max(0, playerLoadDepth - 1);
		}
	}

	private static int playerLoadDepth;

	private static bool validationInProgress;

	internal static bool HasPendingValidation => ItemsValidation.IsDirty || SlotsValidation.IsDirty;

	public static void ValidateSlots()
	{
		SlotsValidation.MarkDirty();
	}

	public static void ValidateItems()
	{
		ItemsValidation.MarkDirty();
	}

	public static void Validate()
	{
		if (validationInProgress || playerLoadDepth > 0 || !Player.m_localPlayer || Player.m_localPlayer.m_isLoading || Slots.PlayerInventory == null || (!ItemsValidation.IsDirty && !SlotsValidation.IsDirty))
		{
			return;
		}
		validationInProgress = true;
		try
		{
			for (int i = 0; i < 64; i++)
			{
				ItemsValidation.Validate();
				SlotsValidation.Validate();
				ItemDrop.ItemData invalidItem;
				PlayerInventoryOperations.PlacementIssue issue;
				bool flag = PlayerInventoryOperations.IsInventoryPlacementValid(out invalidItem, out issue) && DeferredInventory.TryRestoreAvailable();
				if (!ItemsValidation.IsDirty && !SlotsValidation.IsDirty && !flag)
				{
					return;
				}
			}
			if (ItemsValidation.IsDirty || SlotsValidation.IsDirty)
			{
				SlotSettings.LogWarning("Inventory validation reached its safety pass limit before reaching a stable state.");
			}
		}
		finally
		{
			validationInProgress = false;
		}
	}

	private static bool TryPlaceEquippedItem(ItemDrop.ItemData item)
	{
		if (item == null || Slots.PlayerInventory == null || !Slots.PlayerInventory.ContainsItem(item))
		{
			return false;
		}
		if (Slots.TryFindFreeEquipmentSlotForItem(item, out var slot))
		{
			Vector2i gridPos = item.m_gridPos;
			if (PlayerInventoryOperations.MoveToSlot(item, slot))
			{
				SlotSettings.LogDebug(string.Format("Equipped item {0} was moved from {1} to equipment slot {2} {3}", new object[4]
				{
					item.m_shared.m_name,
					gridPos,
					slot,
					slot.GridPosition
				}));
				return true;
			}
		}
		if (!Slots.TryFindFirstUnequippedSlotForItem(item, out var slot2))
		{
			return false;
		}
		if (slot2.IsFree)
		{
			Vector2i gridPos2 = item.m_gridPos;
			if (PlayerInventoryOperations.MoveToSlot(item, slot2))
			{
				SlotSettings.LogDebug(string.Format("Equipped item {0} was moved from {1} to unequipped slot {2} {3}", new object[4]
				{
					item.m_shared.m_name,
					gridPos2,
					slot2,
					slot2.GridPosition
				}));
				return true;
			}
			return false;
		}
		ItemDrop.ItemData item2 = slot2.Item;
		if (item2 == null)
		{
			return false;
		}
		Vector2i gridPos3 = item.m_gridPos;
		Vector2i gridPos4 = item2.m_gridPos;
		if (!PlayerInventoryOperations.Swap(item, item2))
		{
			return false;
		}
		SlotSettings.LogDebug(string.Format("Equipped item {0} {1} was swapped with unequipped {2} {3} into slot {4}", new object[5]
		{
			item.m_shared.m_name,
			gridPos3,
			item2.m_shared.m_name,
			gridPos4,
			slot2
		}));
		return true;
	}

	internal static bool TryRelocateInvalidSlotWithoutDisplacing(ItemDrop.ItemData item)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (item == null || playerInventory == null || !playerInventory.ContainsItem(item))
		{
			return false;
		}
		Slots.ClearCachedItems();
		if (Slots.TryGetSavedPlayerSlot(item, out var slot) && slot.IsActive && slot.ItemFits(item) && (slot.IsFree || slot.Item == item) && PlayerInventoryOperations.MoveToSlot(item, slot))
		{
			return true;
		}
		if (playerInventory.TopFirst(item))
		{
			for (int i = 0; i < Slots.InventoryHeightPlayer; i++)
			{
				for (int j = 0; j < Slots.InventoryWidth; j++)
				{
					if (playerInventory.GetItemAt(j, i) == null && PlayerInventoryOperations.Move(item, new Vector2i(j, i)))
					{
						return true;
					}
				}
			}
		}
		else
		{
			for (int num = Slots.InventoryHeightPlayer - 1; num >= 0; num--)
			{
				for (int k = 0; k < Slots.InventoryWidth; k++)
				{
					if (playerInventory.GetItemAt(k, num) == null && PlayerInventoryOperations.Move(item, new Vector2i(k, num)))
					{
						return true;
					}
				}
			}
		}
		if (Slots.TryFindEmptyQuickSlot(out var slot2) && slot2.ItemFits(item) && PlayerInventoryOperations.MoveToSlot(item, slot2))
		{
			return true;
		}
		if (Slots.TryFindFreeSlotForItem(item, out var slot3) && PlayerInventoryOperations.MoveToSlot(item, slot3))
		{
			return true;
		}
		return DeferredInventory.DeferExisting(item, "no non-disruptive destination remained for an invalid slot resident");
	}

	private static bool EquippedItemNeedsEquipmentSlot(ItemDrop.ItemData item)
	{
		if (item == null || Slots.CurrentPlayer == null || !Slots.CurrentPlayer.IsItemEquiped(item) || !Slots.IsEquipmentSlotItem(item))
		{
			return false;
		}
		Slots.Slot itemSlot = Slots.GetItemSlot(item);
		if (itemSlot == null || !itemSlot.IsEquipmentSlot)
		{
			return true;
		}
		return !SlotSettings.customSlotItemsCanUseRegularEquipmentSlots.Value && !itemSlot.IsCustomSlot && Slots.IsCustomSlotItem(item);
	}
}
