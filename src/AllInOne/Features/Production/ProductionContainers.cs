using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using UnityEngine;

namespace AllInOne;

// One owner update, one candidate search. Access and ownership are never cached across writes.
internal sealed class ProductionContainers
{
	internal readonly List<Container> Boxes = new();
	private readonly GameObject station;
	private readonly ZNetView view;
	private readonly long creator;
	private readonly int stationRevision;
	private readonly bool checkWard, playerBuiltOnly;
	private readonly float radiusSquared;

	internal static ProductionContainers Nearby(GameObject station, float radius, bool checkWard,
		bool playerBuiltOnly = false, bool includeOpen = false) =>
		new(station, radius, checkWard, playerBuiltOnly, includeOpen);

	private ProductionContainers(GameObject station, float radius, bool checkWard, bool playerBuiltOnly, bool includeOpen)
	{
		this.station = station;
		this.checkWard = checkWard;
		this.playerBuiltOnly = playerBuiltOnly;
		radiusSquared = radius * radius;
		if (!Settings.Ready || !station || !(radius > 0f)) return;
		view = station.GetComponent<ZNetView>();
		if (!view || !view.IsValid() || !view.IsOwner()) return;
		stationRevision = view.GetZDO().OwnerRevision;
		var position = station.transform.position;
		var piece = station.GetComponentInParent<Piece>();
		creator = piece ? piece.GetCreator() : 0L;
		var net = ZNet.instance;
		var local = Settings.Dedicated ? null : Player.m_localPlayer;
		bool server = net && net.IsServer();
		if (creator == 0 && local && server && !ZNet.IsOpenServer()) creator = local.GetPlayerID();
		bool canRequest = !playerBuiltOnly && local && local.GetPlayerID() == creator;
		foreach (var box in ContainerScanner.Candidates(position, radius))
		{
			if (!Available(box) || (box.transform.position - position).sqrMagnitude > radiusSquared ||
				(!includeOpen && ContainerScanner.IsOpen(box))) continue;
			if (!box.m_nview.IsOwner() && (playerBuiltOnly ||
				(box.m_nview.GetZDO().HasOwner() ? !canRequest : !server))) continue;
			if (box.GetComponentInParent<Player>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() ||
				box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<TombStone>() ||
				(box.m_defaultItems?.m_drops?.Count ?? 0) != 0) continue;
			if (playerBuiltOnly && !PlayerBuilt(box)) continue;
			if (Permitted(box)) Boxes.Add(box);
		}
		if (Boxes.Count > 1)
			Boxes.Sort((left, right) => (left.transform.position - position).sqrMagnitude
				.CompareTo((right.transform.position - position).sqrMagnitude));
	}

	private bool Permitted(Container box) => ContainerAccess.AllowsLive(box, creator) &&
		(!(box.m_checkGuardStone || playerBuiltOnly && checkWard) || WorldAccess.CanChange(box.transform.position, creator));

	private bool Eligible(Container box) =>
		Settings.Ready && station && view && view.IsValid() && view.IsOwner() && view.GetZDO().OwnerRevision == stationRevision &&
		Available(box) && !ContainerScanner.IsOpen(box) && ResourceTurn.CanAutomate(box) &&
		(box.transform.position - station.transform.position).sqrMagnitude <= radiusSquared;

	private bool Acquire(Container box)
	{
		if (!Eligible(box)) return false;
		var owner = box.m_nview;
		if (!owner.IsOwner())
		{
			if (playerBuiltOnly || !Permitted(box)) return false;
			if (!owner.GetZDO().HasOwner() && ZNet.instance && ZNet.instance.IsServer())
				owner.ClaimOwnership();
			else
			{
				if (!Settings.Dedicated && Player.m_localPlayer && Player.m_localPlayer.GetPlayerID() == creator)
					ChestHandoff.Prefetch(box);
				return false;
			}
		}
		var record = owner.GetZDO();
		int revision = record.OwnerRevision;
		return owner.IsOwner() && ChestHandoff.Acquire(box) && Eligible(box) && owner.IsOwner() &&
			ReferenceEquals(record, owner.GetZDO()) && record.OwnerRevision == revision;
	}

	internal bool HasAtLeast(string name, int threshold)
	{
		if (threshold <= 0) return true;
		foreach (var box in Boxes)
		{
			if (!box || ContainerScanner.IsOpen(box) || !ResourceTurn.CanAutomate(box)) continue;
			threshold -= box.GetInventory().CountItems(name);
			if (threshold <= 0) return true;
		}
		return false;
	}

	// Shared automation keeps a total across usable chests. Per-device automation keeps one per chest.
	internal bool TryTake(string name, int reserve, out bool cheated)
	{
		cheated = false;
		if (reserve > 0 && !HasAtLeast(name, reserve + 1)) return false;
		foreach (var box in Boxes)
			if (TryTake(box, name, 0, out cheated, reserve)) return true;
		return false;
	}

	internal bool TryTake(Container box, string name, int keepInBox, out bool cheated, int totalReserve = 0)
	{
		cheated = false;
		if (!box || string.IsNullOrEmpty(name) || !box.GetInventory().HaveItem(name) ||
			keepInBox > 0 && box.GetInventory().CountItems(name) <= keepInBox || !Acquire(box)) return false;
		var inventory = box.GetInventory();
		if (keepInBox > 0 && inventory.CountItems(name) <= keepInBox ||
			totalReserve > 0 && !HasAtLeast(name, totalReserve + 1)) return false;
		var item = inventory.GetItem(name);
		if (item == null || item.m_stack <= 0 || !Permitted(box) || !inventory.RemoveItem(item, 1)) return false;
		cheated = item.m_cheated;
		box.Save();
		return true;
	}

	internal bool TryStore(ItemDrop prefab, int amount, bool preferExisting, bool cheated = false)
	{
		if (!prefab || amount <= 0) return false;
		var item = prefab.m_itemData.Clone();
		item.m_dropPrefab = prefab.gameObject;
		item.m_worldLevel = (byte)Game.m_worldLevel;
		item.m_cheated |= cheated;
		for (int pass = preferExisting ? 1 : 0; pass >= 0; pass--)
			foreach (var box in Boxes)
			{
				if (!box || preferExisting && box.GetInventory().HaveItem(item.m_shared.m_name) != (pass == 1)) continue;
				if (TryStore(box, item, amount)) return true;
			}
		return false;
	}

	internal bool TryStore(Container box, ItemDrop.ItemData item, int amount)
	{
		if (!box || amount <= 0 || !DrawerRules.Accepts(box, item) || !Acquire(box)) return false;
		var inventory = box.GetInventory();
		if (ChestOrder.Capacity(inventory, item, ChestOrder.Any) <= 0) return false;
		var copy = ChestOrder.Copy(inventory);
		for (int remaining = amount; remaining > 0;)
		{
			int chunk = Math.Min(remaining, ChestOrder.Capacity(copy, item, ChestOrder.Any));
			if (chunk <= 0 || !ChestOrder.Insert(copy, ChestOrder.Portion(item, chunk), ChestOrder.Any)) return false;
			remaining -= chunk;
		}
		if (!Eligible(box) || !box.m_nview.IsOwner() || !Permitted(box)) return false;
		inventory.m_inventory.Clear();
		inventory.m_inventory.AddRange(copy.m_inventory);
		box.Save();
		inventory.Changed();
		return true;
	}

	private static bool Available(Container box)
	{
		if (!box || box.m_loading || box.GetInventory() == null || !box.m_nview ||
			!box.m_nview.IsValid() || (box.m_wagon && box.m_wagon.InUse())) return false;
		var state = box.m_nview.GetZDO();
		return !Logistics.LogisticsModule.Reserved(state) && !state.GetBool(SaveKeys.ChestIgnore) &&
			string.IsNullOrEmpty(state.GetString(SaveKeys.ChestReceipts));
	}

	private static bool PlayerBuilt(Container box)
	{
		var piece = box.GetComponentInParent<Piece>();
		return piece && piece.IsPlacedByPlayer() && !box.GetComponentInParent<Vagon>() &&
			!box.GetComponentInParent<Ship>();
	}
}
