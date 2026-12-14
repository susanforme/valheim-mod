using System;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using AllInOne.PortalList;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static partial class LogisticsModule
{
	private const string Section = "Logistics";
	internal const int MaxWarehouse = 24;
	private static ConfigEntry<bool> warehouse, cargo, autoStore, existingOnly;
	private static ConfigEntry<float> range, cargoRange, groundRange;
	private static ConfigEntry<string> groundItems;
	private static string groundText;
	private static string[] groundFilter = Array.Empty<string>();

	internal static bool Enabled => Settings.Ready && warehouse?.Value == true;
	internal static bool CargoEnabled => Settings.Ready && cargo?.Value == true;
	internal static bool GroundEnabled => Settings.Ready && autoStore?.Value == true;
	internal static float Range => range.Value;
	internal static float CargoRange => cargoRange.Value;
	internal static float GroundRange => groundRange.Value;
	internal static bool GroundExistingOnly => existingOnly.Value;

	internal static void Bind()
	{
		var group = Loc.T("logistics.group");
		warehouse = Settings.Module(Section, "Warehouse", true, group, Loc.T("logistics.warehouse"), Loc.T("logistics.warehouse.help"));
		range = Settings.Module(Section, "Warehouse range", 15f, group, Loc.T("logistics.range"),
			Loc.T("logistics.range.help"), range: new AcceptableValueRange<float>(2, 40));
		cargo = Settings.Module(Section, "Cargo unloading", true, group, Loc.T("logistics.cargo"), Loc.T("logistics.cargo.help"));
		cargoRange = Settings.Module(Section, "Cargo range", 10f, group, Loc.T("logistics.cargo_range"),
			Loc.T("logistics.cargo_range.help"), range: new AcceptableValueRange<float>(2, 30));
		autoStore = Settings.Module(Section, "Ground collection", false, group, Loc.T("logistics.ground"), Loc.T("logistics.ground.help"));
		groundRange = Settings.Module(Section, "Ground collection range", 5f, group, Loc.T("logistics.ground_range"),
			Loc.T("logistics.ground_range.help"), range: new AcceptableValueRange<float>(1, 20));
		existingOnly = Settings.Module(Section, "Ground collection requires a match", true, group, Loc.T("logistics.ground_match"),
			Loc.T("logistics.ground_match.help"));
		groundItems = Settings.Module(Section, "Ground collection items", "", group, Loc.T("logistics.ground_items"),
			Loc.T("logistics.ground_items.help"));
	}

	internal static void Tick() => LogisticsAuthority.Tick();
	internal static void Reset() => LogisticsAuthority.Reset();
	internal static bool IsServerPatch(Type type) => type == typeof(LogisticsLocks);
	internal static bool Reserved(ZDO zdo) => LogisticsAuthority.Reserved(zdo);

	internal static bool CargoSource(Container box) => box &&
		(box.m_wagon || box.GetComponentInParent<Vagon>() || box.GetComponentInParent<Ship>());

	internal static bool IsStorage(Container box)
	{
		return ChestModule.Shareable(box) && box.isActiveAndEnabled && !box.m_loading && StorageType(box) &&
			(box.m_nview.GetZDO().GetLong(ZDOVars.s_creator) != 0 || box.m_name == "piece_chest_drawer" || CargoSource(box));
	}

	internal static bool StorageType(Container box)
	{
		if (box.GetComponentInParent<Player>() || box.GetComponentInParent<TombStone>() ||
			box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() ||
			box.m_defaultItems?.m_drops?.Count > 0) return false;
		return CargoSource(box) || box.GetComponentInParent<Piece>() || box.m_name == "piece_chest_drawer";
	}

	internal static bool Access(Container box, Player player) => Access(box, player, Range);

	private static bool Access(Container box, Player player, float reach)
	{
		return player && player == Player.m_localPlayer && !player.IsDead() && !player.IsTeleporting() &&
			IsStorage(box) && Within(player.transform.position, box.transform.position, reach) &&
			AllowsTransfer(box.m_nview.GetZDO(), box) &&
			box.CheckAccess(player.GetPlayerID()) &&
			(!box.m_checkGuardStone || PrivateArea.CheckAccess(box.transform.position, 0, flash: false));
	}

	internal static bool AllowsTransfer(ZDO record, Container live) =>
		ChestModule.AllowsNearby(record, live) && !(live && live.m_wagon && live.m_wagon.IsAttached());

	internal static bool ServerAccess(Container box, long user)
	{
		return user != 0 && IsStorage(box) && box.CheckAccess(user) &&
			(!box.m_checkGuardStone || PortalPermissions.CanChange(box.transform.position, user));
	}

	internal static bool Idle(Container box)
	{
		var zdo = box.m_nview.GetZDO();
		return !box.m_inUse && zdo.GetInt(ZDOVars.s_inUse) != 1 && !(box.m_wagon && box.m_wagon.IsAttached()) &&
			string.IsNullOrEmpty(zdo.GetString(SaveKeys.ChestReceipts));
	}

	internal static bool Within(Vector3 origin, Vector3 point, float radius) =>
		(point - origin).sqrMagnitude <= radius * radius;

	internal static bool AllowGround(Item item)
	{
		if (item?.m_dropPrefab == null || item.m_shared.m_questItem) return false;
		if (groundText != groundItems.Value)
		{
			groundText = groundItems.Value;
			groundFilter = groundText.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
				.Select(entry => entry.Trim()).Where(entry => entry.Length > 0).ToArray();
		}
		return groundFilter.Length == 0 || groundFilter.Contains(item.m_dropPrefab.name, StringComparer.OrdinalIgnoreCase);
	}

	internal static bool RequestMove(Container source, Vector2i slot, Container target, int amount)
	{
		var player = Player.m_localPlayer;
		return Enabled && source != target && Access(source, player) && Access(target, player) && Idle(source) && Idle(target) &&
			LogisticsAuthority.Request(LogisticsAuthority.Operation.Move, source, target, slot, amount);
	}

	internal static bool ProtectedSlot(Player player, Inventory bag, Vector2i slot, Item item)
	{
		var favorites = QuickStackStore.UserConfig.GetPlayerConfig(player.GetPlayerID());
		return slot.y == 0 || favorites.IsSlotFavorited(slot) ||
			QuickStackStore.CompatibilitySupport.IsEquipOrQuickSlot(bag.GetHeight(), bag.GetWidth(), slot) ||
			item != null && (item.m_equipped || favorites.IsItemNameFavorited(item.m_shared));
	}

	internal static bool RequestDrop(Container source, Vector2i from, Container destination, Vector2i to, int amount)
	{
		var player = Player.m_localPlayer;
		if (!Enabled || !player || player.IsDead() || player.IsTeleporting() || ChestTransfers.Busy) return false;
		// Only a literal null denotes the backpack. A destroyed Unity component
		// must never redirect a pending mouse drop into the player's inventory.
		bool fromBag = source is null, toBag = destination is null;
		if (!fromBag && !Access(source, player) || !toBag && !Access(destination, player)) return false;
		var bag = player.GetInventory();
		var origin = fromBag ? bag : source.GetInventory();
		var target = toBag ? bag : destination.GetInventory();
		if (!ChestOrder.Valid(origin, from) || !ChestOrder.Valid(target, to) || origin == target && from == to) return false;
		var item = ChestOrder.At(origin, from);
		var other = ChestOrder.At(target, to);
		if (item == null || item.m_equipped || item.m_shared.m_questItem || amount < 1 || amount > item.m_stack ||
			other != null && (other.m_equipped || other.m_shared.m_questItem) ||
			fromBag && ProtectedSlot(player, bag, from, item) || toBag && ProtectedSlot(player, bag, to, other))
			return false;
		if (other != null && !LogisticsInventory.StackCompatible(item, other))
		{
			if (amount != item.m_stack || amount > item.m_shared.m_maxStackSize ||
				other.m_stack > other.m_shared.m_maxStackSize) return false;
		}
		else
		{
			amount = Math.Min(amount, ChestOrder.Capacity(target, item, to));
			if (amount <= 0) return false;
		}
		if (fromBag && toBag)
		{
			var move = new ChestOrder { Kind = ActionKind.Move, Slot = from, Destination = to,
				Amount = amount, Expected = item, Other = other };
			if (!move.Apply(bag)) return false;
			bag.Changed();
			return true;
		}
		if (fromBag || toBag || source == destination)
		{
			var kind = fromBag ? ActionKind.Put : toBag ? ActionKind.Take : ActionKind.Move;
			return ChestTransfers.Start(fromBag ? destination : source, kind == ActionKind.Move ? null : bag,
				kind, item, amount, to, swap: true, warehouse: true);
		}
		return Idle(source) && Idle(destination) &&
			LogisticsAuthority.Request(LogisticsAuthority.Operation.Move, source, destination, from, amount, to);
	}

	internal static bool RequestSort(Container source) => Enabled && Access(source, Player.m_localPlayer) && Idle(source) &&
		LogisticsAuthority.Request(LogisticsAuthority.Operation.Sort, source, null, default, 0);

	internal static bool RequestSortAll() => Enabled && Player.m_localPlayer &&
		LogisticsAuthority.Request(LogisticsAuthority.Operation.SortAll, null, null, default, 0);

	internal static bool RequestGather(Container target, Container source, Vector2i slot)
	{
		var player = Player.m_localPlayer;
		return Enabled && Access(source, player) && Access(target, player) && Idle(source) && Idle(target) &&
			!CargoSource(source) && !CargoSource(target) &&
			LogisticsAuthority.Request(LogisticsAuthority.Operation.Gather, source, target, slot, 0);
	}

	internal static bool RequestTidy() => Enabled && Player.m_localPlayer &&
		LogisticsAuthority.Request(LogisticsAuthority.Operation.Tidy, null, null, default, 0);

	internal static bool CanUnload(Container box, Player player) => CargoEnabled && CargoSource(box) &&
		Access(box, player, InteractionRange(box)) && Idle(box) && box.m_nview.GetZDO().GetLong(ZDOVars.s_user) == 0;

	internal static bool RequestUnload(Container source) => CanUnload(source, Player.m_localPlayer) &&
		LogisticsAuthority.Request(LogisticsAuthority.Operation.Unload, source, null, default, 0);

	internal static float InteractionRange(Container source) => 5f + Mathf.Max(0, source.m_hoverOffset);

	internal static bool RequestTake(Container source, Vector2i slot, int amount)
	{
		var player = Player.m_localPlayer;
		if (!Enabled || !Access(source, player)) return false;
		var item = ChestOrder.At(source.GetInventory(), slot);
		if (item == null) return false;
		var bag = player.GetInventory();
		amount = Math.Min(amount, ChestOrder.Capacity(ChestTransfers.Preview(bag) ?? bag, item, ChestOrder.Any));
		return ChestTransfers.Start(source, bag, ActionKind.Take, item, amount, ChestOrder.Any, warehouse: true);
	}

	internal static bool RequestAll(Container box, bool take)
	{
		var player = Player.m_localPlayer;
		if (!Enabled || !Access(box, player) || ChestTransfers.Busy) return false;
		var bag = player.GetInventory();
		var from = take ? box.GetInventory() : bag;
		bool queued = false;
		// Use StackTools' ordering and exclusions, but submit each stack through
		// the warehouse transaction even when the requester owns the container.
		foreach (var expected in QuickStackStore.StoreTakeAllModule.OrderedItems(player, from, take))
		{
			// Host commits replace the live chest's item references synchronously.
			var item = ChestOrder.At(from, expected.m_gridPos);
			if (!ChestOrder.Equal(item, expected) || item.m_shared.m_questItem) continue;
			queued |= ChestTransfers.Start(box, bag, take ? ActionKind.Take : ActionKind.Put,
				item, item.m_stack, ChestOrder.Any, warehouse: true);
		}
		return queued;
	}

	internal static bool RequestStore(Container target, Vector2i playerSlot, int amount)
	{
		var player = Player.m_localPlayer;
		if (!Enabled || !Access(target, player)) return false;
		var bag = player.GetInventory();
		var item = ChestOrder.At(bag, playerSlot);
		if (item == null || ProtectedSlot(player, bag, playerSlot, item)) return false;
		return ChestTransfers.Start(target, bag, ActionKind.Put, item, amount, ChestOrder.Any, warehouse: true);
	}
}
