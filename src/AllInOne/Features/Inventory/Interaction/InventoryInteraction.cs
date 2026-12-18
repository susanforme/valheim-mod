using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using AllInOne.InventoryFeatures.Storage;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class InventoryInteraction
{
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnRightClickItem))]
	private static class WornGear
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First + 100)]
		private static bool AllInOne_BlockUnequip(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item) =>
			grid != __instance.m_playerGrid || item == null || !Player.m_localPlayer ||
			!Slots.IsItemInEquipmentSlot(item) || !Player.m_localPlayer.IsItemEquiped(item);
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_SetInventoryHeight
	{
		private static void Postfix(Player __instance)
		{
			__instance.m_inventory.m_height = Slots.InventoryHeightFull;
		}
	}

	[HarmonyPatch(typeof(Player), "SetInventorySize")]
	private static class Player_SetInventorySize_PreserveExtraSlots
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Player __instance, int rows)
		{
			if (__instance != Slots.CurrentPlayer)
			{
				return true;
			}
			using (PlayerInventoryOperations.Batch(__instance.GetInventory()))
			{
				rows = Mathf.Clamp(rows, 0, 9);
				__instance.AddUniqueKeyValue("invrows", rows.ToString());
				Slots.UpdateSlotsGridPosition();
				LightenedSlots.UpdateState();
				if ((bool)InventoryGui.instance)
				{
					InventoryGui.instance.SetInventorySize(rows);
				}
				EquipmentPanel.MarkDirty();
				EquipmentPanel.UpdateSidePanels();
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetInventorySize")]
	private static class InventoryGui_SetInventorySize_PreservePanelBaseline
	{
		private static void Prefix(ref int rows)
		{
			if (Slots.PlayerInventory != null)
			{
				rows = 4;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "DropInvalidItems")]
	private static class Humanoid_DropInvalidItems_ReconcilePlayerItems
	{
		private static bool Prefix(Humanoid __instance)
		{
			if (__instance != Slots.CurrentPlayer)
			{
				return true;
			}
			using (PlayerInventoryOperations.Batch(__instance.GetInventory()))
			{
				PlayerInventoryOperations.EnsureCurrentGeometry();
				ItemsSlotsValidation.ValidateItems();
				ItemsSlotsValidation.ValidateSlots();
				ItemsSlotsValidation.Validate();
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class Player_OnSpawned_UpdateInventoryOnSpawn
	{
		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer) && !SlotSettings.IsAwaitingForSlotsUpdate())
			{
				UpdatePlayerInventorySize();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_UpdateInventoryHeight
	{
		private static Container tombstoneContainer;

		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				__instance.m_inventory.m_height = Slots.InventoryHeightFull;
				if ((object)tombstoneContainer == null)
				{
					tombstoneContainer = __instance.m_tombstone.GetComponent<Container>();
				}
				if (tombstoneContainer != null)
				{
					tombstoneContainer.m_height = Mathf.Max(tombstoneContainer.m_height, __instance.m_inventory.m_height);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Save")]
	private static class Player_Save_SaveLastEquippedSlots
	{
		private static void Prefix(Player __instance)
		{
			if (__instance.GetInventory() == Slots.PlayerInventory)
			{
				Slots.SaveLastEquippedSlotsToItems();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "AutoPickup")]
	public static class Player_AutoPickup_PreventAutoPickupInExtraSlots
	{
		internal static bool Active { get; private set; }
		public static bool preventAddItem => Active && SlotSettings.preventAutoPickup.Value;

		internal readonly struct Scope : IDisposable
		{
			private readonly bool previous;
			private readonly (ItemDrop.ItemData, Inventory, Vector2i, float) priorPickup;

			internal Scope(Player player)
			{
				previous = Active;
				priorPickup = AutomaticPickup.Current;
				AutomaticPickup.Current = default;
				Active = player == Slots.CurrentPlayer && Settings.Ready;
			}

			public void Dispose()
			{
				AutomaticPickup.Current = priorPickup;
				Active = previous;
			}
		}

		[HarmonyPriority(800)]
		private static void Prefix(Player __instance, out Scope? __state) => __state = new Scope(__instance);

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
			instructions
				.MethodReplacer(typeof(Inventory).GetMethod(nameof(Inventory.CanAddItem), new[] { typeof(ItemDrop.ItemData), typeof(int) }),
					typeof(AutomaticPickup).GetMethod(nameof(AutomaticPickup.CanAdd), BindingFlags.NonPublic | BindingFlags.Static))
				.MethodReplacer(typeof(ItemDrop.ItemData).GetMethod(nameof(ItemDrop.ItemData.GetWeight), new[] { typeof(int) }),
					typeof(AutomaticPickup).GetMethod(nameof(AutomaticPickup.Weight), BindingFlags.NonPublic | BindingFlags.Static));

		private static void Finalizer(Scope? __state) => __state?.Dispose();
	}

	[HarmonyPatch(typeof(Inventory), "SlotsUsedPercentage")]
	private static class Inventory_SlotsUsedPercentage_ExcludeRedundantSlots
	{
		private static void Postfix(Inventory __instance, ref float __result)
		{
			if (!__instance.m_temoraryInventory && __instance == Slots.PlayerInventory)
			{
				__result = (float)__instance.m_inventory.Count / (float)Slots.InventorySizeActive * 100f;
				SlotSettings.LogDebug($"Inventory.SlotsUsedPercentage: {__result}");
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "GetEmptySlots")]
	private static class Inventory_GetEmptySlots_CheckRegularInventoryAndQuickSlots
	{
		[HarmonyPriority(800)]
		private static void Postfix(Inventory __instance, ref int __result)
		{
			if (!__instance.m_temoraryInventory && __instance == Slots.PlayerInventory)
			{
				__result = GetPlayerEmptySlots(__instance);
				if (AllInOnePlugin.Log.DebugEnabled)
				{
					SlotSettings.LogDebug($"Inventory.GetEmptySlots: {__result}, PreventAutoPickupInQuickSlots: {Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem}");
				}
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.Pickup))]
	private static class Humanoid_Pickup
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> AllInOne_Pickup(IEnumerable<CodeInstruction> instructions) =>
			instructions.MethodReplacer(
				typeof(Inventory).GetMethod(nameof(Inventory.AddItem), new[] { typeof(ItemDrop.ItemData) }),
				typeof(ManualPickup).GetMethod(nameof(ManualPickup.AddItem), BindingFlags.NonPublic | BindingFlags.Static));
	}

	[HarmonyPatch(typeof(Inventory), "FindEmptySlot")]
	private static class Inventory_FindEmptySlot_FindAppropriateSlot
	{
		[HarmonyPrefix, HarmonyPriority(800)]
		private static bool AllInOne_FindEmptySlot(Inventory __instance, out int? __state, ref Vector2i __result, bool __runOriginal)
		{
			__state = null;
			if (!__runOriginal) return true;
			if (!__instance.m_temoraryInventory && __instance == Slots.PlayerInventory)
			{
				if (Player_AutoPickup_PreventAutoPickupInExtraSlots.Active && AutomaticPickup.Current.Item != null)
				{
					__result = AutomaticPickup.Current.Cell;
					if (__result.x >= 0 && __instance.GetItemAt(__result.x, __result.y) != null)
						__result = Slots.emptyPosition;
					return false;
				}
				__state = __instance.m_height;
				__instance.m_height = Slots.InventoryHeightPlayer;
				if (ManualPickup.TryFindSlot(__instance, out var cell))
				{
					__result = cell;
					return false;
				}
				// Crafted items and warehouse withdrawals use pickup's ordinary rows,
				// locked-cell checks and hotbar fallback. Explicit drops keep their target.
				if (Settings.Ready && Player.m_localPlayer && !Player.m_localPlayer.m_isLoading &&
					__instance == Player.m_localPlayer.GetInventory())
				{
					__result = AutomaticPickup.FindSlot(__instance);
					return false;
				}
			}
			return true;
		}

		[HarmonyPostfix, HarmonyPriority(800)]
		private static void AllInOne_ApplySlotFallback(Inventory __instance, ref int? __state, ref Vector2i __result)
		{
			if (__state.HasValue)
			{
				__instance.m_height = __state.Value;
				__state = null;
				AllInOne.EquipmentRow.PreferNormal(__instance, ref __result);
				if (__result == Slots.emptyPosition && Slots.TryFindFreeEquipmentSlotForItem(Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot, out var slot))
				{
					__result = slot.GridPosition;
					SlotSettings.LogDebug($"Inventory.FindEmptySlot free equipment slot for AddItem_ByName item {Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot.m_shared.m_name} {__result}");
				}
				if (__result == Slots.emptyPosition && Slots.TryFindFreeSlotForItem(Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot, out var slot2))
				{
					__result = slot2.GridPosition;
					SlotSettings.LogDebug($"Inventory.FindEmptySlot free slot for AddItem_ByName item {Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot.m_shared.m_name} {__result}");
				}
				if (__result == Slots.emptyPosition && !Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem)
				{
					__result = Slots.FindEmptyQuickSlot();
					SlotSettings.LogDebug($"Inventory.FindEmptySlot free quick slot {__result}");
				}
				if (__result == Slots.emptyPosition && Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot != null && Slots.TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot: true, out var gridPos))
				{
					__result = gridPos;
					SlotSettings.LogDebug($"Inventory.FindEmptySlot made free space for AddItem_ByName item {Inventory_AddItem_ByName_FindAppropriateSlot.itemToFindSlot.m_shared.m_name} {__result}");
				}
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(800)]
		private static void AllInOne_RestoreSlotHeight(Inventory __instance, ref int? __state)
		{
			if (__state.HasValue)
			{
				__instance.m_height = __state.Value;
			}
			__state = null;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	internal static class InventoryGui_DoCrafting_UpgradeInSlot
	{
		internal sealed class UpgradeState
		{
			internal UpgradeState Previous;

			internal Inventory Inventory;

			internal ItemDrop.ItemData Source;

			internal Vector2i SourcePosition;

			internal string PrefabName;

			internal HashSet<ItemDrop.ItemData> ItemsBefore;
		}

		private static UpgradeState current;

		[HarmonyPriority(800)]
		private static void Prefix(out UpgradeState __state)
		{
			__state = new UpgradeState
			{
				Previous = current
			};
			current = __state;
		}

		private static void CaptureUpgrade(InventoryGui gui, Player player)
		{
			UpgradeState upgradeState = current;
			Inventory inventory = player?.GetInventory();
			if (upgradeState == null || upgradeState.ItemsBefore != null || inventory == null || inventory != Slots.PlayerInventory)
			{
				return;
			}
			ItemDrop.ItemData craftUpgradeItem = gui.m_craftUpgradeItem;
			if (craftUpgradeItem != null && (bool)craftUpgradeItem.m_dropPrefab && inventory.ContainsItem(craftUpgradeItem))
			{
				Slots.Slot slotInGrid = Slots.GetSlotInGrid(craftUpgradeItem.m_gridPos);
				if (slotInGrid != null && !slotInGrid.IsEmptySlot)
				{
					upgradeState.Inventory = inventory;
					upgradeState.Source = craftUpgradeItem;
					upgradeState.SourcePosition = craftUpgradeItem.m_gridPos;
					upgradeState.PrefabName = craftUpgradeItem.m_dropPrefab.name;
					upgradeState.ItemsBefore = new HashSet<ItemDrop.ItemData>(inventory.m_inventory, PlayerInventoryOperations.ItemReferenceComparer.Instance);
				}
			}
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			yield return new CodeInstruction(OpCodes.Ldarg_0);
			yield return new CodeInstruction(OpCodes.Ldarg_1);
			yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(InventoryGui_DoCrafting_UpgradeInSlot), "CaptureUpgrade"));
			foreach (CodeInstruction instruction in instructions)
			{
				yield return instruction;
			}
		}

		private static void ReturnReplacementToSourcePosition(UpgradeState state)
		{
			if (state.ItemsBefore == null || state.Inventory != Slots.PlayerInventory || state.Inventory.m_inventory.Any((ItemDrop.ItemData item) => item == state.Source))
			{
				return;
			}
			ItemDrop.ItemData itemData = null;
			foreach (ItemDrop.ItemData item in state.Inventory.m_inventory)
			{
				if (item != null && !state.ItemsBefore.Contains(item) && (bool)item.m_dropPrefab && string.Equals(item.m_dropPrefab.name, state.PrefabName, StringComparison.Ordinal))
				{
					if (itemData != null && itemData != item)
					{
						SlotSettings.LogWarning("Multiple new items match upgraded prefab " + state.PrefabName + "; their positions were left unchanged.");
						return;
					}
					itemData = item;
				}
			}
			if (itemData != null && !(itemData.m_gridPos == state.SourcePosition))
			{
				if (PlayerInventoryOperations.Move(itemData, state.SourcePosition))
				{
					SlotSettings.LogDebug($"Returned upgraded item {state.PrefabName} to {state.SourcePosition}");
				}
				else
				{
					SlotSettings.LogDebug($"Left upgraded item {state.PrefabName} at {itemData.m_gridPos}: original position {state.SourcePosition} is unavailable.");
				}
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(ref UpgradeState __state)
		{
			UpgradeState upgradeState = __state;
			if (upgradeState == null)
			{
				return;
			}
			__state = null;
			current = null;
			try
			{
				ReturnReplacementToSourcePosition(upgradeState);
			}
			catch (Exception arg)
			{
				SlotSettings.LogWarning($"Failed to return an upgraded item to its original position:\n{arg}");
			}
			finally
			{
				current = upgradeState.Previous;
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "HaveEmptySlot")]
	private static class Inventory_HaveEmptySlot_CheckRegularInventoryAndQuickSlots
	{
		[HarmonyPriority(800)]
		private static void Postfix(Inventory __instance, ref bool __result)
		{
			if (!__instance.m_temoraryInventory && __instance == Slots.PlayerInventory)
			{
				__result = GetPlayerEmptySlots(__instance) > 0;
			}
		}
	}

	// Vanilla routes release-to-drop through OnReleasedItem only for touch.
	// Preserve click-to-pick-up when the mouse is released over the source.
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateItemDrag))]
	private static class ReleaseOverEquipmentSlot
	{
		[HarmonyPostfix]
		private static void AllInOne_ReleaseGear(InventoryGui __instance)
		{
			if (!__instance.m_dragGo || __instance.m_dragItem == null || !ZInput.IsMouseActive() ||
				ZInput.IsTouchActive() || !ZInput.GetMouseButtonUp(0) || __instance.m_splitDialog.IsActive) return;
			var grid = __instance.m_playerGrid;
			if (GridHover.Cell(grid) is not Vector2i pos ||
				(Slots.GetSlotInGrid(pos) is not { IsEquipmentSlot: true, IsActive: true } &&
				 !(__instance.m_dragInventory == grid.m_inventory && Slots.IsItemInEquipmentSlot(__instance.m_dragItem))) ||
				(__instance.m_dragInventory == grid.m_inventory && __instance.m_dragItem.m_gridPos == pos)) return;
			__instance.OnReleasedItem(grid, grid.m_inventory.GetItemAt(pos.x, pos.y), pos);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	public static class InventoryGui_OnSelectedItem_GetEquippedDragItem
	{
		[HarmonyPrefix]
		public static bool AllInOne_DropGear(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, Vector2i pos)
		{
			if ((bool)Player.m_localPlayer && !Player.m_localPlayer.IsTeleporting() && (bool)__instance.m_dragGo && __instance.m_dragItem != null && __instance.m_dragInventory != null)
			{
				// Vanilla unequips both items before DropItem and re-equips the old
				// resident afterwards. Handle deliberate gear drops before either step.
				var slot = grid ? Slots.GetSlotInGrid(pos) : null;
				bool leaving = grid && __instance.m_dragInventory == grid.m_inventory &&
					Slots.IsItemInEquipmentSlot(__instance.m_dragItem) && pos.y >= 0 && pos.y < Slots.InventoryHeightPlayer;
				if (grid && grid.m_inventory == Slots.PlayerInventory && (leaving || slot is { IsEquipmentSlot: true }))
				{
					if (leaving ? EquipmentDrop.TryRemove(Player.m_localPlayer, __instance.m_dragItem, __instance.m_dragAmount, pos, item)
						: DropEquipment(__instance, grid, slot, item))
					{
						__instance.SetActiveGroup(grid.m_uiGroup, playSound: false);
						__instance.m_moveItemEffects.Create(__instance.transform.position, Quaternion.identity);
						__instance.IsSplitDropping = false;
						if (ZInput.IsTouchActive()) grid.SetTouchSelection(pos);
						__instance.SetupDragItem(null, null, 1);
						__instance.UpdateCraftingPanel();
					}
					return false;
				}
				return PassDropItem("InventoryGui.OnSelectedItem", grid, __instance.m_dragInventory, __instance.m_dragItem, pos);
			}
			return true;
		}
	}

	private static bool DropEquipment(InventoryGui gui, InventoryGrid grid, Slots.Slot slot, ItemDrop.ItemData resident)
	{
		if (!global::ExtraSlots.API.IsReady() || SlotSettings.IsAwaitingForSlotsUpdate()) return false;
		var player = Player.m_localPlayer;
		var from = gui.m_dragInventory;
		var bag = grid.m_inventory;
		var item = gui.m_dragItem;
		int amount = gui.m_dragAmount;
		if (from == bag) return EquipmentDrop.TryEquip(player, item, amount, slot, resident);

		// Take into an empty cell before swapping. Never send worn equipment
		// back to a chest, or undress the player while waiting for its owner.
		var box = gui.m_currentContainer;
		if (!EquipmentDrop.CanAccept(player, item, amount, slot, resident) || item.m_shared.m_questItem ||
			!from.ContainsItem(item) || !BackpackAccess.CanTransfer(player, box, from, bag, item)) return false;
		var pos = resident == null ? slot.GridPosition : EquipmentRow.FindFreeNormal(bag);
		if (pos.x < 0) return false;
		void Delivered(ItemDrop.ItemData placed) => EquipmentDrop.EquipDelivered(player, placed, item, slot, resident);
		if (ChestModule.Remote(from, out var remote))
			return remote == box && ChestTransfers.Start(box, bag, ActionKind.Take, item, amount, pos, onDelivered: Delivered);

		if ((!box.IsBackpackProxy() && !box.IsOwner()) || !grid.DropItem(from, item, amount, pos)) return false;
		Delivered(bag.GetItemAt(pos.x, pos.y));
		return true;
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	public static class InventoryGrid_DropItem_DropPrevention
	{
		public static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos)
		{
			return PassDropItem("InventoryGrid.DropItem", __instance, fromInventory, item, pos);
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	private static class Inventory_AddItem_ItemData_amount_x_y_TargetPositionRerouting
	{
		[HarmonyPriority(0)]
		private static void Prefix(Inventory __instance, ItemDrop.ItemData item, ref int x, ref int y)
		{
			if (__instance.m_temoraryInventory || item?.m_shared == null)
			{
				return;
			}
			if (__instance != Slots.PlayerInventory)
			{
				if (Inventory_AddItem_OnLoad_FindAppropriateSlot.IsLoading(__instance) && item.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsEquippedSlot) && item.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsEquippedBy) && (x >= __instance.m_width || y >= __instance.m_height))
				{
					int width = __instance.m_width;
					int height = __instance.m_height;
					__instance.m_width = Mathf.Max(__instance.m_width, x + 1);
					__instance.m_height = Mathf.Max(__instance.m_height, y + 1);
					SlotSettings.LogDebug(string.Format("Inventory \"{0}\" loading: expanded {1}x{2} -> {3}x{4} for {5} at {6},{7}", new object[8]
					{
						__instance.m_name,
						width,
						height,
						__instance.m_width,
						__instance.m_height,
						item.m_shared.m_name,
						x,
						y
					}));
				}
			}
			else
			{
				if (Inventory_AddItem_OnLoad_FindAppropriateSlot.IsLoading(__instance) && Slots.CurrentPlayer.m_isLoading)
				{
					return;
				}
				ItemDrop.ItemData itemAt = __instance.GetItemAt(x, y);
				if (itemAt != null)
				{
					SlotSettings.LogDebug(string.Format("Inventory.AddItem X Y item {0} adding at {1},{2} position is taken {3}", new object[4]
					{
						item.m_shared.m_name,
						x,
						y,
						itemAt.m_shared?.m_name ?? itemAt.m_dropPrefab?.name ?? "<unmaterialized item>"
					}));
					return;
				}
				Slots.Slot slotInGrid = Slots.GetSlotInGrid(new Vector2i(x, y));
				if (slotInGrid != null && (!slotInGrid.IsActive || slotInGrid.IsEmptySlot || !slotInGrid.ItemFits(item)))
				{
					SlotSettings.LogDebug(string.Format("Inventory.AddItem X Y item {0} adding at {1},{2} unfits slot {3} {4}", new object[5]
					{
						item.m_shared.m_name,
						x,
						y,
						slotInGrid,
						slotInGrid.GridPosition
					}));
					Vector2i gridPos;
					if (Slots.TryFindFreeSlotForItem(item, out var slot))
					{
						SlotSettings.LogDebug(string.Format("Inventory.AddItem X Y Rerouted {0} from {1},{2} to free slot {3} {4}", new object[5]
						{
							item.m_shared.m_name,
							x,
							y,
							slot,
							slot.GridPosition
						}));
						x = slot.GridPosition.x;
						y = slot.GridPosition.y;
					}
					else if (Slots.TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot: true, out gridPos))
					{
						SlotSettings.LogDebug(string.Format("Inventory.AddItem X Y Rerouted {0} from {1},{2} to created free space {3}", new object[4]
						{
							item.m_shared.m_name,
							x,
							y,
							gridPos
						}));
						x = gridPos.x;
						y = gridPos.y;
					}
				}
			}
		}

		[HarmonyPriority(0)]
		private static void Postfix(Inventory __instance, ItemDrop.ItemData item, int x, int y, int amount, ref bool __result)
		{
			if (!__instance.m_temoraryInventory && item?.m_shared != null && __instance == Slots.PlayerInventory && Inventory_AddItem_OnLoad_FindAppropriateSlot.IsLoading(__instance) && !__result)
			{
				amount = Mathf.Min(amount, item.m_stack);
				ItemDrop.ItemData itemData = item.Clone();
				itemData.m_stack = amount;
				SlotSettings.LogMessage(string.Format("Item dissappearing prevention at Inventory.AddItem_OnLoad -> Inventory.AddItem_ItemData_amount_x_y: item {0} at {1},{2} amount {3}", new object[4]
				{
					item.m_shared.m_name,
					x,
					y,
					amount
				}));
				Vector2i vector2i = Slots.emptyPosition;
				Slots.Slot slot2;
				Vector2i gridPos;
				if (Slots.TryFindFreeEquipmentSlotForItem(itemData, out var slot))
				{
					vector2i = slot.GridPosition;
					SlotSettings.LogDebug(string.Format("Inventory.AddItem_ItemData_amount_x_y found free equipment slot for item {0}. Position rerouted {1},{2} -> {3}", new object[4]
					{
						itemData.m_shared.m_name,
						x,
						y,
						vector2i
					}));
				}
				else if (Slots.TryFindFreeSlotForItem(itemData, out slot2))
				{
					vector2i = slot2.GridPosition;
					SlotSettings.LogDebug(string.Format("Inventory.AddItem_ItemData_amount_x_y found free slot for item {0}. Position rerouted {1},{2} -> {3}", new object[4]
					{
						itemData.m_shared.m_name,
						x,
						y,
						vector2i
					}));
				}
				else if (Slots.TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot: true, out gridPos))
				{
					vector2i = gridPos;
					SlotSettings.LogDebug(string.Format("Inventory.AddItem_ItemData_amount_x_y made free space for item {0}. Position rerouted {1},{2} -> {3}", new object[4]
					{
						itemData.m_shared.m_name,
						x,
						y,
						vector2i
					}));
				}
				bool flag = vector2i != Slots.emptyPosition && PlayerInventoryOperations.InsertExisting(itemData, vector2i);
				if (!flag)
				{
					Vector2i vector2i2 = new Vector2i(0, Slots.InventoryHeightFull);
					flag = PlayerInventoryOperations.InsertForReconciliation(itemData, vector2i2);
					SlotSettings.LogWarning($"Inventory.AddItem_ItemData_amount_x_y temporarily staged {itemData.m_shared.m_name} at {vector2i2} for reconciliation");
				}
				if (flag)
				{
					item.m_stack -= amount;
					__result = true;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "CanAddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	private static class Inventory_CanAddItem_ItemData_TryFindAppropriateExtraSlot
	{
		private sealed class CapacityQueryState
		{
			private readonly List<(int Index, ItemDrop.ItemData Item)> removedItems = new List<(int, ItemDrop.ItemData)>(40);

			internal readonly Dictionary<Vector2i, ItemDrop.ItemData> ReservedItems = new Dictionary<Vector2i, ItemDrop.ItemData>(40);

			internal CapacityQueryState Previous;

			internal Inventory Inventory;

			private int originalHeight;

			private bool restored;

			private bool released;

			internal void Begin(Inventory target)
			{
				Inventory = target;
				originalHeight = target.m_height;
				restored = false;
				released = false;
				Previous = current;
				current = this;
				target.m_height = Slots.InventoryHeightPlayer;
				for (int num = target.m_inventory.Count - 1; num >= 0; num--)
				{
					ItemDrop.ItemData itemData = target.m_inventory[num];
					if (itemData != null && API.IsItemInSlot(itemData))
					{
						removedItems.Add((num, itemData));
						ReservedItems[itemData.m_gridPos] = itemData;
						target.m_inventory.RemoveAt(num);
					}
				}
			}

			internal void Restore()
			{
				if (restored || Inventory == null)
				{
					return;
				}
				Inventory.m_height = originalHeight;
				for (int num = removedItems.Count - 1; num >= 0; num--)
				{
					var (val, item) = removedItems[num];
					if (!Inventory.m_inventory.Contains(item))
					{
						Inventory.m_inventory.Insert(Math.Min(val, Inventory.m_inventory.Count), item);
					}
				}
				restored = true;
				current = Previous;
				if (!IsActive(Inventory))
				{
					Slots.ClearCachedItems();
				}
			}

			internal void Release()
			{
				if (!released)
				{
					released = true;
					removedItems.Clear();
					ReservedItems.Clear();
					Previous = null;
					Inventory = null;
					if (statePool.Count < 8)
					{
						statePool.Push(this);
					}
				}
			}
		}

		private static readonly Stack<CapacityQueryState> statePool = new Stack<CapacityQueryState>();

		private static CapacityQueryState current;

		internal static bool TryGetReservedItem(Inventory inventory, Vector2i position, out ItemDrop.ItemData item)
		{
			for (CapacityQueryState previous = current; previous != null; previous = previous.Previous)
			{
				if (previous.Inventory == inventory && previous.ReservedItems.TryGetValue(position, out item))
				{
					return true;
				}
			}
			item = null;
			return false;
		}

		private static bool IsActive(Inventory inventory)
		{
			for (CapacityQueryState previous = current; previous != null; previous = previous.Previous)
			{
				if (previous.Inventory == inventory)
				{
					return true;
				}
			}
			return false;
		}

		private static long GetReservedStackSpace(Inventory inventory, ItemDrop.ItemData incoming)
		{
			long num = 0L;
			HashSet<ItemDrop.ItemData> hashSet = null;
			for (CapacityQueryState previous = current; previous != null; previous = previous.Previous)
			{
				if (previous.Inventory == inventory)
				{
					foreach (ItemDrop.ItemData value in previous.ReservedItems.Values)
					{
						if (value?.m_shared != null && !(value.m_shared.m_name != incoming.m_shared.m_name) && value.m_worldLevel == incoming.m_worldLevel && !inventory.m_inventory.Contains(value))
						{
							if (hashSet == null)
							{
								hashSet = new HashSet<ItemDrop.ItemData>();
							}
							if (hashSet.Add(value))
							{
								num += Math.Max(0, value.m_shared.m_maxStackSize - value.m_stack);
							}
						}
					}
				}
			}
			return num;
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, ItemDrop.ItemData item, out CapacityQueryState __state)
		{
			__state = null;
			if (!__instance.m_temoraryInventory && item?.m_shared != null && __instance == Slots.PlayerInventory)
			{
				__state = ((statePool.Count > 0) ? statePool.Pop() : new CapacityQueryState());
				__state.Begin(__instance);
			}
		}

		[HarmonyPriority(800)]
		private static void Postfix(Inventory __instance, ItemDrop.ItemData item, int stack, bool __runOriginal, CapacityQueryState __state, ref bool __result)
		{
			__state?.Restore();
			if (!((__state == null || !__runOriginal) | __result) && item?.m_shared != null)
			{
				int num = ((stack > 0) ? stack : item.m_stack);
				long num2 = Math.Max(0, __instance.FindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel)) + GetReservedStackSpace(__instance, item);
				long num3 = (long)Math.Max(0, __instance.GetEmptySlots()) * (long)item.m_shared.m_maxStackSize;
				long num4 = Math.Max(0L, num2) + num3;
				Slots.Slot slot;
				if (__result = num4 >= num)
				{
					SlotSettings.LogDebug(string.Format("Inventory.CanAddItem_ItemData_int item {0} result {1}, free stack space: {2}, free quick slot stack space: {3}, have free stack space", new object[4]
					{
						item.m_shared.m_name,
						__result,
						num2,
						num3
					}));
				}
				else if (num <= item.m_shared.m_maxStackSize && !Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem && (__result = Slots.TryFindFreeSlotForItem(item, out slot)))
				{
					SlotSettings.LogDebug(string.Format("Inventory.CanAddItem_ItemData_int item {0} result {1}, free stack space: {2}, free quick slot stack space: {3}, no free stack space, free single slot found {4} {5}", new object[6]
					{
						item.m_shared.m_name,
						__result,
						num2,
						num3,
						slot,
						slot.GridPosition
					}));
				}
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(ref CapacityQueryState __state)
		{
			__state?.Restore();
			CapacityQueryState capacityQueryState = __state;
			__state = null;
			capacityQueryState?.Release();
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	private static class Inventory_AddItem_ItemData_TryFindAppropriateExtraSlot
	{
		[HarmonyPriority(800)]
		private static void Postfix(Inventory __instance, ItemDrop.ItemData item, bool __runOriginal, ref bool __result)
		{
			if (AutomaticPickup.Current.Item == item) return;
			if (!__instance.m_temoraryInventory && item?.m_shared != null && __instance == Slots.PlayerInventory && !__result && __runOriginal && !Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem && Slots.TryFindFreeSlotForItem(item, out var slot))
			{
				SlotSettings.LogDebug($"Inventory.AddItem_Item item {item.m_shared.m_name} found free slot {slot} {slot.GridPosition}");
				if (PlayerInventoryOperations.InsertExisting(item, slot.GridPosition))
				{
					__result = true;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Vector2i)
	})]
	private static class Inventory_AddItem_ItemData_pos_TargetPositionRerouting
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref Vector2i pos, ref bool __result)
		{
			if (__instance.m_temoraryInventory || __instance != Slots.PlayerInventory)
			{
				return true;
			}
			if (item?.m_shared == null)
			{
				return true;
			}
			bool flag = pos.x >= 0 && pos.x < Slots.InventoryWidth && pos.y >= 0 && pos.y < Slots.InventoryHeightFull;
			Slots.Slot slot = (flag ? Slots.GetSlotInGrid(pos) : null);
			bool flag2 = flag && (pos.y < Slots.InventoryHeightPlayer || (slot != null && slot.IsActive && !slot.IsEmptySlot && slot.ItemFits(item)));
			if ((flag && __instance.GetItemAt(pos.x, pos.y) != null) || flag2)
			{
				return true;
			}
			if (item.m_shared.m_maxStackSize > 1)
			{
				int num = (from itemInv in __instance.GetAllItems()
					where itemInv?.m_shared != null && item.m_shared.m_name == itemInv.m_shared.m_name && item.m_quality == itemInv.m_quality && item.m_worldLevel == itemInv.m_worldLevel
					select itemInv).Sum((ItemDrop.ItemData itemInv) => itemInv.m_shared.m_maxStackSize - itemInv.m_stack);
				if (num >= item.m_stack)
				{
					return true;
				}
				SlotSettings.LogDebug(string.Format("Inventory.AddItem_Item_Vector2i item {0}x{1} adding at {2} not enough free stack space {3}", new object[4]
				{
					item.m_shared.m_name,
					item.m_stack,
					pos,
					num
				}));
			}
			if (Slots.TryFindFreeSlotForItem(item, out var slot2))
			{
				SlotSettings.LogDebug(string.Format("Inventory.AddItem_Item_Vector2i Rerouted {0} from {1} to free slot {2} {3}", new object[4]
				{
					item.m_shared.m_name,
					pos,
					slot2,
					slot2.GridPosition
				}));
				pos = slot2.GridPosition;
				return true;
			}
			if (Slots.TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot: true, out var gridPos))
			{
				SlotSettings.LogDebug($"Inventory.AddItem_Item_Vector2i Rerouted {item.m_shared.m_name} from {pos} to created free space {gridPos}");
				pos = gridPos;
				return true;
			}
			__result = __instance.AddItem(item);
			return false;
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
	public static class Inventory_AddItem_ByName_FindAppropriateSlot
	{
		internal sealed class CallState
		{
			internal CallState Previous;

			internal Inventory Inventory;

			internal ItemDrop.ItemData Candidate;

			internal ItemDrop.ItemData PendingDrop;
		}

		private static CallState current;

		public static ItemDrop.ItemData itemToFindSlot;

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, string name, int quality, int variant, out CallState __state)
		{
			__state = new CallState
			{
				Previous = current,
				Inventory = __instance
			};
			current = __state;
			itemToFindSlot = null;
			if (!__instance.m_temoraryInventory && __instance == Slots.PlayerInventory)
			{
				ItemDrop itemDrop = ObjectDB.instance?.GetItemPrefab(name)?.GetComponent<ItemDrop>();
				if (itemDrop?.m_itemData?.m_shared != null && itemDrop.m_itemData.m_shared.m_maxStackSize <= 1)
				{
					__state.Candidate = itemDrop.m_itemData.Clone();
					__state.Candidate.m_dropPrefab = itemDrop.gameObject;
					__state.Candidate.m_quality = quality;
					__state.Candidate.m_variant = variant;
					itemToFindSlot = __state.Candidate;
				}
			}
		}

		internal static void ObserveAddResult(Inventory inventory, ItemDrop.ItemData item, bool result)
		{
			if (current != null && current.Inventory == inventory && !inventory.m_temoraryInventory && item?.m_shared != null)
			{
				current.PendingDrop = (result ? null : item);
			}
		}

		private static GameObject DropCreatedItem(GameObject prefab, Vector3 position, Quaternion rotation)
		{
			ItemDrop.ItemData itemData = current?.PendingDrop;
			if (itemData == null || itemData.m_dropPrefab != prefab)
			{
				return UnityEngine.Object.Instantiate(prefab, position, rotation);
			}
			return ItemDrop.DropItem(itemData, itemData.m_stack, position, rotation).gameObject;
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			List<CodeInstruction> list2 = list.Where((CodeInstruction instruction) => instruction.operand is MethodInfo methodInfo && methodInfo.DeclaringType == typeof(UnityEngine.Object) && methodInfo.Name == "Instantiate" && methodInfo.ReturnType == typeof(GameObject) && (from parameter in methodInfo.GetParameters()
				select parameter.ParameterType).SequenceEqual(new Type[3]
			{
				typeof(GameObject),
				typeof(Vector3),
				typeof(Quaternion)
			})).ToList();
			if (list2.Count != 1)
			{
				throw new InvalidOperationException($"Expected one AddItem overflow drop, found {list2.Count}.");
			}
			list2[0].opcode = OpCodes.Call;
			list2[0].operand = AccessTools.Method(typeof(Inventory_AddItem_ByName_FindAppropriateSlot), "DropCreatedItem");
			return list;
		}

		[HarmonyPriority(0)]
		private static void Finalizer(CallState __state)
		{
			if (__state != null)
			{
				current = __state.Previous;
				itemToFindSlot = current?.Candidate;
			}
		}
	}

	[HarmonyPatch]
	private static class Inventory_AddItem_ObserveCreatedItemOverflow
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Inventory), "AddItem", new Type[1] { typeof(ItemDrop.ItemData) });
			yield return AccessTools.Method(typeof(Inventory), "AddItem", new Type[2]
			{
				typeof(ItemDrop.ItemData),
				typeof(Vector2i)
			});
		}

		[HarmonyPriority(0)]
		private static void Finalizer(Inventory __instance, ItemDrop.ItemData item, bool __result)
		{
			Inventory_AddItem_ByName_FindAppropriateSlot.ObserveAddResult(__instance, item, __result);
		}
	}

	[HarmonyPatch]
	public static class Inventory_AddItem_OnLoad_FindAppropriateSlot
	{
		private struct LoadState
		{
			internal bool Entered;

			internal bool InCall;

			internal Inventory Inventory;
		}

		public static bool inCall;

		private static Inventory loadingInventory;

		internal static bool IsLoading(Inventory inventory)
		{
			return inCall && loadingInventory == inventory;
		}

		private static IEnumerable<MethodBase> TargetMethods()
		{
			Type[] metadata = new Type[13]
			{
				typeof(int),
				typeof(float),
				typeof(Vector2i),
				typeof(bool),
				typeof(int),
				typeof(int),
				typeof(long),
				typeof(string),
				typeof(Dictionary<string, string>),
				typeof(int),
				typeof(bool),
				typeof(bool),
				typeof(bool)
			};
			yield return AccessTools.Method(typeof(Inventory), "AddItem", new Type[1] { typeof(string) }.Concat(metadata).ToArray());
			yield return AccessTools.Method(typeof(Inventory), "AddItem", new Type[1] { typeof(int) }.Concat(metadata).ToArray());
			yield return AccessTools.Method(typeof(Inventory), "AddItem", new Type[3]
			{
				typeof(int),
				typeof(ItemDrop.ItemData),
				typeof(bool)
			});
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, out LoadState __state)
		{
			__state = new LoadState
			{
				Entered = true,
				InCall = inCall,
				Inventory = loadingInventory
			};
			inCall = !__instance.m_temoraryInventory;
			loadingInventory = (inCall ? __instance : null);
		}

		[HarmonyPriority(0)]
		private static void Finalizer(LoadState __state)
		{
			if (__state.Entered)
			{
				inCall = __state.InCall;
				loadingInventory = __state.Inventory;
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveInventoryToGrave")]
	private static class Inventory_MoveInventoryToGrave_UpdateGraveInventory
	{
		private static void Prefix(Inventory original)
		{
			if (original != null && !original.m_temoraryInventory && original == Slots.PlayerInventory)
			{
				original.m_height = Slots.InventoryHeightFull;
			}
		}
	}

	public static void UpdatePlayerInventorySize()
	{
		if (!(Slots.CurrentPlayer == null))
		{
			if (Slots.CurrentPlayer.m_inventory.m_height != Slots.InventoryHeightFull)
			{
				SlotSettings.LogInfo($"Player inventory height changed {Slots.CurrentPlayer.m_inventory.m_height} -> {Slots.InventoryHeightFull}");
				Slots.CurrentPlayer.m_inventory.m_height = Slots.InventoryHeightFull;
				Slots.CurrentPlayer.m_inventory.Changed();
			}
			Container container = Slots.CurrentPlayer.m_tombstone?.GetComponent<Container>();
			if ((object)container != null)
			{
				container.m_height = Mathf.Max(container.m_height, Slots.InventoryHeightFull);
			}
			Slots.ClearCachedItems();
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
		}
	}

	internal static bool TryGetCapacityQueryItem(Inventory inventory, Vector2i position, out ItemDrop.ItemData item)
	{
		return Inventory_CanAddItem_ItemData_TryFindAppropriateExtraSlot.TryGetReservedItem(inventory, position, out item);
	}

	private static int GetPlayerEmptySlots(Inventory inventory)
	{
		if (inventory == null || inventory.m_temoraryInventory || inventory != Slots.PlayerInventory)
		{
			return 0;
		}
		int num = 0;
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (!Slots.IsItemInSlot(item))
			{
				num++;
			}
		}
		int num2 = Slots.InventoryHeightPlayer * inventory.m_width - num;
		if (!Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem)
		{
			Slots.Slot[] slots = Slots.slots;
			foreach (Slots.Slot slot in slots)
			{
				if (slot.IsFreeQuickSlot())
				{
					num2++;
				}
			}
		}
		return Math.Max(num2, 0);
	}

	private static bool PassDropItem(string source, InventoryGrid grid, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos)
	{
		if (fromInventory == null || fromInventory.m_temoraryInventory || grid?.m_inventory == null || grid.m_inventory.m_temoraryInventory || item?.m_shared == null)
		{
			return true;
		}
		if (fromInventory == grid.m_inventory && item.m_gridPos == pos)
		{
			return true;
		}
		if (grid.m_inventory == Slots.PlayerInventory)
		{
			Slots.Slot itemSlot = Slots.GetItemSlot(item);
			if (itemSlot != null && itemSlot.IsEquipmentSlot && Player.m_localPlayer.IsItemEquiped(item))
			{
				Slots.Slot slotInGrid = Slots.GetSlotInGrid(pos);
				if (slotInGrid == null)
				{
					SlotSettings.LogDebug(string.Format("{0} Prevented dropping equipped item {1} {2} into regular inventory {3}", new object[4]
					{
						source,
						item.m_shared.m_name,
						item.m_gridPos,
						pos
					}));
					return false;
				}
				if (!Slots.IsSameSlotType(itemSlot, slotInGrid))
				{
					SlotSettings.LogDebug(string.Format("{0} Prevented dropping equipped item {1} {2} into slot with other type {3}", new object[4]
					{
						source,
						item.m_shared.m_name,
						item.m_gridPos,
						slotInGrid
					}));
					return false;
				}
			}
		}
		if (grid.m_inventory == Slots.PlayerInventory)
		{
			Slots.Slot slotInGrid2 = Slots.GetSlotInGrid(pos);
			if (slotInGrid2 != null)
			{
				if (!slotInGrid2.ItemFits(item))
				{
					SlotSettings.LogDebug(string.Format("{0} Prevented dropping {1} {2} into unfit slot {3}", new object[4]
					{
						source,
						item.m_shared.m_name,
						item.m_gridPos,
						slotInGrid2
					}));
					return false;
				}
				if (slotInGrid2.IsEquipmentSlot && slotInGrid2.Item != null && Player.m_localPlayer.IsItemEquiped(slotInGrid2.Item))
				{
					Slots.Slot itemSlot2 = Slots.GetItemSlot(item);
					if (itemSlot2 == null || !itemSlot2.IsEquipmentSlot)
					{
						SlotSettings.LogDebug(string.Format("{0} Prevented dropping {1} {2} into occupied equipment slot {3}", new object[4]
						{
							source,
							item.m_shared.m_name,
							item.m_gridPos,
							slotInGrid2
						}));
						return false;
					}
				}
			}
		}
		ItemDrop.ItemData itemAt = grid.m_inventory.GetItemAt(pos.x, pos.y);
		if (itemAt?.m_shared != null && fromInventory == Slots.PlayerInventory)
		{
			Slots.Slot slotInGrid3 = Slots.GetSlotInGrid(item.m_gridPos);
			if (slotInGrid3 != null && !slotInGrid3.ItemFits(itemAt))
			{
				SlotSettings.LogDebug(string.Format("{0} Prevented swapping {1} {2} with unfit item {3} {4}", new object[5]
				{
					source,
					item.m_shared.m_name,
					slotInGrid3,
					itemAt.m_shared.m_name,
					pos
				}));
				return false;
			}
		}
		return true;
	}

	internal static void UpdateTotalWeight()
	{
		Slots.PlayerInventory?.UpdateTotalWeight();
	}
}
