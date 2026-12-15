// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using AllInOne.Logistics;
using Item = ItemDrop.ItemData;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace AllInOne.Storage;

internal static partial class StorageTransfers
{
	private static bool ShouldQuickStackItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		return !item.m_equipped && !item.m_shared.m_questItem && item.m_shared.m_maxStackSize > 1 &&
			(item.m_gridPos.y > 0 || includeHotbar) && !playerConfig.IsItemNameOrSlotFavorited(item) &&
			!CompatibilitySupport.IsEquipOrQuickSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	internal static void DoQuickStack(Player player, bool onlyQuickStackToCurrentContainer = false, Container currentContainerOverride = null)
	{
		if (NearbyStorageWindow.IsOpen && !onlyQuickStackToCurrentContainer && !currentContainerOverride &&
			InventoryGui.instance && !InventoryGui.instance.m_currentContainer)
			Deposit(player);
		else Run(player, HandoffUse.Stack, onlyQuickStackToCurrentContainer, currentContainerOverride);
	}

	private static List<Container> WarehouseBoxes(Player player)
	{
		var center = player.transform.position;
		var area = WarehouseBase.At(center);
		if (!area.Inside) return new();
		return ContainerScanner.Candidates(center, area.Reach)
			.Where(box => LogisticsModule.Access(box, player) && CheckPieceConfigs(box) && !StoragePreferences.IsSkipped(box))
			.OrderBy(box => (box.transform.position - center).sqrMagnitude).ToList();
	}

	// Reuse the area permissions, filters and transfer tickets. The warehouse
	// also accepts new kinds and non-stackables, unlike ordinary quick stack.
	private static void Deposit(Player player)
	{
		if (!Active(player) || Session.Busy || ChestTransfers.Busy || LogisticsAuthority.AwaitingResult || !LogisticsModule.Enabled ||
			InventoryGui.instance.m_dragItem != null || InventoryGui.instance.m_splitDialog.IsActive ||
			!CompatibilitySupport.AllowAreaStackingRestocking()) return;
		if (!(Reach(HandoffUse.Stack) > 0)) return;
		var bag = player.GetInventory();
		var items = OrderedItems(player, bag, false);
		var boxes = WarehouseBoxes(player);
		var deposit = new ChestTransfers.WarehouseBatch();
		int token = Session.Begin();
		try
		{
			using var batch = InventoryFeatures.PlayerInventoryOperations.Batch(bag);
			var destinations = new List<(Container box, StackTargets index)>();
			foreach (var box in boxes)
			{
				if (!box.m_nview.HasOwner()) continue;
				if (!box.m_inUse) box.Load();
				destinations.Add((box, new StackTargets(box.GetInventory(), true)));
			}
			foreach (var item in items)
			{
				if (!bag.ContainsItem(item) || LogisticsModule.ProtectedSlot(player, bag, item.m_gridPos, item)) continue;
				string family = item.m_dropPrefab ? StorageGroups.Family(item.m_dropPrefab.name) : null;
				for (int priority = 0; priority < 3 && bag.ContainsItem(item); priority++)
				{
					if (priority == 1 && family == null) continue;
					foreach (var (box, index) in destinations)
					{
						if (index.Priority(item, family) != priority || !box || !box.m_nview || !box.m_nview.IsValid() ||
							!DrawerRules.Accepts(box, item) || !GroundStorage.Allows(box.m_nview.GetZDO(), item)) continue;
						var inventory = box.GetInventory();
						if (priority > 0 && inventory.m_inventory.Count >= inventory.GetWidth() * inventory.GetHeight()) continue;
						if (!ChestTransfers.Start(box, bag, ActionKind.Put, item, item.m_stack, ChestOrder.Any,
							warehouse: true, batch: deposit)) continue;
						index.Record(item, family);
						if (!bag.ContainsItem(item)) break;
					}
				}
			}
		}
		finally { Session.End(token); }
		deposit.Finish();
		if (!ChestTransfers.Busy && items.Count > 0) InventoryGui.instance.UpdateCraftingPanel();
	}

	// The requester and owner use the same test for a matching item. The
	// requester builds one index per box, rather than rescanning every stack.
	internal readonly struct StackTargets
	{
		private readonly HashSet<string> names;
		private readonly string restricted;
		private readonly bool trophies;
		private readonly HashSet<string> families;

		internal StackTargets(Inventory inventory, bool group = false)
		{
			names = null;
			families = group ? new HashSet<string>() : null;
			trophies = false;
			if (CompatibilitySupport.TryGetRestrictedContainer(inventory.m_name, out restricted)) return;
			restricted = null;
			names = new HashSet<string>();
			foreach (var item in inventory.GetAllItems())
			{
				Record(item, group && item.m_dropPrefab ? StorageGroups.Family(item.m_dropPrefab.name) : null);
				if (item.m_shared.m_itemType == Item.ItemType.Trophy) trophies = true;
			}
		}

		internal void Record(Item item, string family)
		{
			names?.Add(item.m_shared.m_name);
			if (family != null) families?.Add(family);
		}

		internal int Priority(Item item, string family) => Matches(item) ? 0 :
			restricted != null ? -1 : family != null && families.Contains(family) ? 1 : 2;

		internal bool Matches(Item item)
		{
			if (item?.m_shared == null) return false;
			if (restricted != null) return item.m_dropPrefab && restricted == item.m_dropPrefab.name;
			return names.Contains(item.m_shared.m_name) || trophies && item.m_shared.m_itemType == Item.ItemType.Trophy &&
				StorageSettings.QuickStackConfig.QuickStackTrophiesIntoSameContainer.Value;
		}
	}

	private static void Stack(Player player, Container opened, List<Container> boxes)
	{
		var bag = player.GetInventory();
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool includeHotbar = StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value != StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar &&
			StorageSettings.QuickStackConfig.QuickStackIncludesHotkeyBar.Value;
		var items = bag.m_inventory.Where(item => ShouldQuickStackItem(item, config, bag.GetHeight(), bag.GetWidth(), includeHotbar)).ToList();
		if (items.Count == 0)
		{
			if (StorageSettings.QuickStackConfig.ShowQuickStackResultMessage.Value)
				player.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageNothing, "QuickStackResultMessageNothing"));
			return;
		}
		items.Sort((a,b) => Helper.CompareSlotOrder(b.m_gridPos, a.m_gridPos));
		int moved = Visit(player, opened, boxes, HandoffUse.Stack, box =>
		{
			var inventory = box.GetInventory();
			var targets = new StackTargets(inventory);
			int count = 0;
			for (int i = items.Count - 1; i >= 0; --i)
			{
				var item = items[i];
				if (!targets.Matches(item) || !bag.ContainsItem(item) || !DrawerRules.Accepts(box, item) ||
					!GroundStorage.Allows(box.m_nview.GetZDO(), item)) continue;
				if (!TransferStack(player, box, item, take: false)) continue;
				if (bag.ContainsItem(item)) continue;
				items.RemoveAt(i);
				count++;
			}
			return count;
		}, () => items.Count == 0);
		ReportQuickStackResult(player, moved);
	}

	public static void ReportQuickStackResult(Player player, int movedCount)
	{
		if (StorageSettings.QuickStackConfig.ShowQuickStackResultMessage.Value)
		{
			NearbyStorageWindow.Notify(movedCount switch
			{
				0 => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageNone, "QuickStackResultMessageNone"),
				1 => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageOne, "QuickStackResultMessageOne"),
				_ => string.Format(LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageMore, "QuickStackResultMessageMore"), movedCount),
			});
		}
	}
}

[HarmonyPatch(typeof(Container))]
public static class StackAllPatch
{
	[HarmonyPatch("RPC_StackResponse")]
	[HarmonyPrefix]
	public static bool ContainerStackAllPatch(Container __instance, bool granted)
	{
		if (granted && (!Player.m_localPlayer || !ContainerScanner.CanAccess(__instance, Player.m_localPlayer.GetPlayerID()) ||
			!WorldAccess.Within(Player.m_localPlayer.transform.position, __instance.transform.position,
				Player.m_localPlayer.m_maxInteractDistance + 1f + Mathf.Max(0f, __instance.m_hoverOffset)))) return false;
		if (!AllInOne.Settings.Ready || !StorageSettings.QuickStackConfig.ChangeHoldToStackFeatureToUseModdedQuickStackingLogic.Value)
		{
			return true;
		}
		if (!Player.m_localPlayer)
		{
			return false;
		}
		if (granted)
		{
			StorageTransfers.DoQuickStack(Player.m_localPlayer, onlyQuickStackToCurrentContainer: true, __instance);
		}
		else
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_inuse", 0, (Sprite)null, false);
		}
		return false;
	}
}
