using System;
using System.Collections;
using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using UnityEngine;

namespace AllInOne.Storage;

internal static partial class StorageTransfers
{
	private static readonly TransferSession Session = new();
	internal static bool WaitingForOwner => Session.Busy;
	internal static bool VisitingNearby { get; private set; }
	private static bool MultiUser => ChestModule.Enabled;

	internal static void ResetSession()
	{
		Session.Reset();
		VisitingNearby = false;
	}

	internal static bool IsTrueSingleplayer() => !ZNet.m_openServer && !ZNet.m_publicServer &&
		ZNet.instance && ZNet.instance.IsServer() && !ZNet.instance.IsDedicated() && ZNet.instance.GetPeers().Count == 0;

	internal static bool CheckPieceConfigs(Container box) => box.m_piece
		? box.m_piece.IsPlacedByPlayer() || StorageSettings.QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.Value
		: box.m_name == "piece_chest_drawer" || StorageSettings.QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers.Value;

	private static bool Active(Player player) => Settings.Ready && player && player == Player.m_localPlayer &&
		!player.IsDead() && !player.IsTeleporting();

	internal static bool CanAccess(StockBox box, Player player) => box && (box.Direct ? CanAccess(box.Live, player) : LogisticsModule.Access(box, player));

	internal static bool CanAccess(Container box, Player player)
	{
		if (!Active(player) || !box || !box.m_nview || !box.m_nview.IsValid() ||
			box.m_inventory == null || box.m_inventory == player.GetInventory()) return false;
		var owner = box.m_nview.GetComponent<Player>();
		return (!owner || owner == player) && ContainerScanner.CanAccess(box, player.GetPlayerID());
	}

	private static bool Available(Container box, Player player, bool nearby)
	{
		if (!CanAccess(box, player) || StoragePreferences.IsSkipped(box)) return false;
		if (!nearby) return box.IsOwner() || MultiUser && ChestModule.Shareable(box);
		if (box == InventoryGui.instance.m_currentContainer || !CheckPieceConfigs(box) ||
			!LogisticsModule.AllowsTransfer(box.m_nview.GetZDO(), box)) return false;
		if (MultiUser) return box.m_nview.IsOwner() || ChestModule.Shareable(box);
		return (!box.m_wagon || !box.m_wagon.InUse()) &&
			(IsTrueSingleplayer() || !box.transform.root.GetComponentInChildren<Ship>());
	}

	private static float Reach(HandoffUse use) => use == HandoffUse.Stack
		? StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value
		: StorageSettings.RestockConfig.RestockFromNearbyRange.Value;

	private static TransferScope Scope(Container opened, bool currentOnly, HandoffUse use)
	{
		bool area = !opened || (use == HandoffUse.Stack
			? StorageSettings.QuickStackConfig.QuickStackHotkeyBehaviorWhenContainerOpen.Value != StorageSettings.QuickStackBehavior.QuickStackOnlyToCurrentContainer
			: StorageSettings.RestockConfig.RestockHotkeyBehaviorWhenContainerOpen.Value != StorageSettings.RestockBehavior.RestockOnlyFromCurrentContainer);
		return new TransferScope(opened, currentOnly, area && CompatibilitySupport.AllowAreaStackingRestocking(), Reach(use));
	}

	// Every hotkey, controller or warehouse action enters here. Capture the
	// candidate list once, but check position, permissions and ownership on use.
	private static void Run(Player player, HandoffUse use, bool onlyCurrent, Container explicitBox = null)
	{
		if (!Active(player) || !InventoryGui.instance || !InventoryGui.instance.m_container ||
			Session.Busy || ChestTransfers.Busy) return;
		var opened = explicitBox ?? InventoryGui.instance.m_currentContainer;
		var scope = Scope(opened, onlyCurrent, use);
		bool warehouse = scope.Nearby && LogisticsModule.Enabled;
		if (warehouse && !BaseStock.Ready)
		{
			BaseStock.Demand();
			NearbyStorageWindow.Notify(Loc.T("ChestTransfers.Chest_connection_not_ready_Try_again_shortly"));
			return;
		}
		warehouse &= BaseStock.Inside;
		if ((warehouse || NearbyStorageWindow.IsOpen) && (LogisticsAuthority.AwaitingResult ||
			InventoryGui.instance.m_dragItem != null || InventoryGui.instance.m_splitDialog.IsActive)) return;
		if (warehouse)
		{
			if (use == HandoffUse.Stack) { Deposit(player, opened); return; }
			int id = Session.Begin();
			try { Restock(player, null, null, WarehouseBoxes(player, opened)); }
			finally { Session.End(id); }
			if (!ChestTransfers.Busy && InventoryGui.instance) InventoryGui.instance.UpdateCraftingPanel();
			return;
		}
		var candidates = new List<Container>();
		List<Container> pending = null;
		if (scope.Current && Available(opened, player, false)) candidates.Add(opened);
		if (scope.Nearby)
		{
			var position = player.transform.position;
			foreach (var box in ContainerScanner.Candidates(position, Reach(use)))
			{
				if (!box || !scope.InRange((position - box.transform.position).sqrMagnitude) ||
					!box.m_nview || !box.m_nview.IsValid() || !box.m_nview.HasOwner() || box == opened) continue;
				candidates.Add(box);
				if (!MultiUser && !box.IsOwner() && Available(box, player, true)) (pending ??= new()).Add(box);
			}
		}
		int token = Session.Begin();
		if (pending != null)
		{
			player.StartCoroutine(Acquire(player, opened, candidates, pending, use, token));
			return;
		}
		try { Execute(player, opened, candidates, use); }
		finally { Session.End(token); }
	}

	private static IEnumerator Acquire(Player player, Container opened, List<Container> candidates,
		List<Container> pending, HandoffUse use, int token)
	{
		try
		{
			foreach (var box in pending) ChestHandoff.Prefetch(box, use);
			float deadline = Time.unscaledTime + 2.8f;
			while (Time.unscaledTime < deadline && pending.Count != 0)
			{
				yield return null;
				if (!Session.Current(token) || !Active(player) || !InventoryGui.instance ||
					InventoryGui.instance.m_currentContainer != opened || ChestTransfers.Busy) yield break;
				pending.RemoveAll(static box => !box || !box.m_nview || !box.m_nview.IsValid() ||
					box.IsOwner() && ChestHandoff.Acquire(box));
			}
			if (Session.Current(token)) Execute(player, opened, candidates, use);
		}
		finally { Session.End(token); }
	}

	private static void Execute(Player player, Container opened, List<Container> candidates, HandoffUse use)
	{
		InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		if (use == HandoffUse.Stack) Stack(player, opened, candidates);
		else Restock(player, opened, candidates);
	}

	private static int Visit(Player player, Container opened, List<Container> containers, HandoffUse use, Func<Container,int> move, Func<bool> done)
	{
		int moved = 0;
		foreach (var box in containers)
		{
			if (done() || !Active(player) || !InventoryGui.instance) break;
			bool nearby = box != opened;
			bool Allowed() => box && (!nearby || Scope(opened, false, use).InRange(
				(player.transform.position - box.transform.position).sqrMagnitude)) && Available(box, player, nearby);
			if (!Allowed()) continue;
			bool exclusive = nearby && !MultiUser;
			if (exclusive && (!box.IsOwner() || !ChestHandoff.Acquire(box) || !Allowed())) continue;
			VisitingNearby = nearby;
			try
			{
				if (exclusive) SetNonMUCContainerInUse(box, true);
				moved += move(box);
			}
			finally
			{
				VisitingNearby = false;
				if (exclusive && box && box.m_nview && box.m_nview.IsValid() && box.IsOwner())
					SetNonMUCContainerInUse(box, false);
			}
		}
		return moved;
	}
	internal static void SetNonMUCContainerInUse(Container container, bool isInUse)
	{
		container.m_inUse = isInUse;
		if (StorageSettings.QuickStackRestockConfig.SuppressContainerSoundAndVisuals.Value)
		{
			container.m_nview.GetZDO().Set("InUse", isInUse ? 1 : 0);
		}
		else
		{
			container.SetInUse(isInUse);
		}
		ZDOMan.instance.ForceSendZDO(ZNet.GetUID(), container.m_nview.GetZDO().m_uid);
	}
}
