using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using UnityEngine;

namespace AllInOne;

// One owner update, one candidate search. Access and ownership are never cached across writes.
internal sealed partial class ProductionContainers
{
	// Match Smelter.Spawn and Fermenter.DelayedTap. The queued ingredient
	// is a bool, but the station itself uses CheatUtils' multi-state value.
	internal static bool OutputCheated(ZDO station, bool queued) =>
		(queued || CheatUtils.IsCheated(station)) && !PlayerProfile.s_bypassCheatChecks;

	internal readonly List<Container> Boxes = new();
	private readonly GameObject station;
	private readonly ZNetView view;
	private readonly long creator;
	private readonly int stationRevision;
	private readonly bool checkWard, playerBuiltOnly, allowHandoff;
	private readonly Smelter kiln;
	private bool requested;
	internal bool Waiting { get; private set; }
	private readonly float radiusSquared;

	internal static ProductionContainers Nearby(GameObject station, float radius, bool checkWard,
		bool playerBuiltOnly = false, bool includeOpen = false) =>
		new(station, radius, checkWard, playerBuiltOnly, includeOpen);

	internal static ProductionContainers ForKiln(Smelter kiln, float radius, bool checkWard) =>
		new(kiln.gameObject, radius, checkWard, playerBuiltOnly: true, includeOpen: true, kiln: kiln);

	internal static ProductionContainers ForFurnace(Smelter furnace, float radius, bool checkWard, bool coal) =>
		new(furnace.gameObject, radius, checkWard, playerBuiltOnly: true, includeOpen: false, coal: coal);

	private float DistanceSquared(Vector3 point)
	{
		float distance = (station.transform.position - point).sqrMagnitude;
		return kiln && kiln.m_outputPoint
			? Math.Min(distance, (kiln.m_outputPoint.position - point).sqrMagnitude) : distance;
	}

	private ProductionContainers(GameObject station, float radius, bool checkWard, bool playerBuiltOnly, bool includeOpen,
		Smelter kiln = null, bool coal = false)
	{
		this.station = station;
		this.kiln = kiln;
		allowHandoff = !playerBuiltOnly || kiln || coal;
		this.checkWard = checkWard;
		this.playerBuiltOnly = playerBuiltOnly;
		radiusSquared = radius * radius;
		if (!Settings.Ready || !station || !(radius > 0f)) return;
		view = station.GetComponent<ZNetView>();
		if (!view || !view.IsValid() || !view.IsOwner()) return;
		if (StationState.Paused(view.GetZDO())) return;
		stationRevision = view.GetZDO().OwnerRevision;
		var position = station.transform.position;
		var piece = station.GetComponentInParent<Piece>();
		creator = piece ? piece.GetCreator() : 0L;
		var net = ZNet.instance;
		var local = Settings.Dedicated ? null : Player.m_localPlayer;
		bool server = net && net.IsServer();
		if (creator == 0 && local && server && !ZNet.IsOpenServer()) creator = local.GetPlayerID();
		bool canRequest = local && (playerBuiltOnly || local.GetPlayerID() == creator);
		// One broad search covers both the kiln pivot and the outlet. Apply the
		// configured radius to each point independently, including at commit.
		bool dual = kiln && kiln.m_outputPoint;
		var outlet = dual ? kiln.m_outputPoint.position : position;
		float search = dual ? radius + Vector3.Distance(position, outlet) : radius;
		// Reuse these two positions only while selecting and sorting. Acquire
		// and Eligible continue to read live transforms for every transfer.
		float Distance(Vector3 point)
		{
			float d = (position - point).sqrMagnitude;
			return dual ? Math.Min(d, (outlet - point).sqrMagnitude) : d;
		}
		foreach (var box in ContainerScanner.Candidates(position, search))
		{
			if (!box || !(Distance(box.transform.position) <= radiusSquared) || !Available(box, allowBusy: kiln) ||
				(!includeOpen && ContainerScanner.IsOpen(box))) continue;
			if (!box.m_nview.IsOwner() && (!allowHandoff ||
				(box.m_nview.GetZDO().HasOwner() ? !canRequest : !server))) continue;
			if (box.GetComponentInParent<Player>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() ||
				box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<TombStone>() ||
				(box.m_defaultItems?.m_drops?.Count ?? 0) != 0) continue;
			if (playerBuiltOnly && !PlayerBuilt(box)) continue;
			if (Permitted(box)) Boxes.Add(box);
		}
		if (Boxes.Count > 1)
			Boxes.Sort((left, right) => Distance(left.transform.position)
				.CompareTo(Distance(right.transform.position)));
	}

	private bool Permitted(Container box) => ContainerAccess.AllowsLive(box, creator) &&
		(!(box.m_checkGuardStone || checkWard) || WorldAccess.CanChange(box.transform.position, creator));

	private bool Eligible(Container box) =>
		Settings.Ready && station && view && view.IsValid() && view.IsOwner() && view.GetZDO().OwnerRevision == stationRevision &&
		!StationState.Paused(view.GetZDO()) && Available(box) && !ContainerScanner.IsOpen(box) &&
		DistanceSquared(box.transform.position) <= radiusSquared;

	private bool Acquire(Container box)
	{
		if (!Eligible(box))
		{
			if (kiln && box && (ContainerScanner.IsOpen(box) || !ResourceTurn.CanAutomate(box))) Waiting = true;
			return false;
		}
		var owner = box.m_nview;
		if (!owner.IsOwner())
		{
			if (!allowHandoff || !Permitted(box)) return false;
			if (!owner.GetZDO().HasOwner() && ZNet.instance && ZNet.instance.IsServer())
				owner.ClaimOwnership();
			else
			{
				if (!Settings.Dedicated && Player.m_localPlayer && (playerBuiltOnly || Player.m_localPlayer.GetPlayerID() == creator))
				{
					if (playerBuiltOnly && requested) return false;
					ChestHandoff.Prefetch(box, view);
					requested = true;
					Waiting = true;
				}
				return false;
			}
		}
		var record = owner.GetZDO();
		int revision = record.OwnerRevision;
		if (!owner.IsOwner() || !ChestHandoff.Acquire(box))
		{
			if (kiln) Waiting = true;
			return false;
		}
		return Eligible(box) && owner.IsOwner() &&
			ReferenceEquals(record, owner.GetZDO()) && record.OwnerRevision == revision;
	}

	internal bool HasAtLeast(string name, int threshold) => CountStock(name, threshold, estimate: false);

	private bool CountStock(string name, int threshold, bool estimate)
	{
		if (threshold <= 0) return true;
		foreach (var box in Boxes)
		{
			// A handoff or inventory callback may have revoked a different chest.
			// Remote stock is not a reserve until it can be spent by this owner.
			if (!Eligible(box) || !estimate && !box.m_nview.IsOwner()) continue;
			int available = box.GetInventory().CountItems(name);
			if (available <= 0 || !estimate && !Permitted(box)) continue;
			threshold -= available;
			if (threshold <= 0) return true;
		}
		return false;
	}

	// Shared automation keeps a total across usable chests. Per-device automation keeps one per chest.
	internal bool TryTake(string name, int reserve, out bool cheated)
	{
		cheated = false;
		// An upper bound can only reject a withdrawal. After acquiring a chest,
		// recheck every contributing source once and abort on a shared shortage.
		if (reserve == int.MaxValue || reserve > 0 && !CountStock(name, reserve + 1, estimate: true)) return false;
		foreach (var box in Boxes)
		{
			if (!Prepare(box, name, 0)) continue;
			if (reserve > 0 && !HasAtLeast(name, reserve + 1)) return false;
			if (Consume(box, name, out cheated)) return true;
		}
		return false;
	}

	internal bool TryTakeFuel(ItemDrop fuel, int keepInBox)
	{
		// Avoid bouncing a shared chest between peers if we already have fuel.
		string name = fuel.m_itemData.m_shared.m_name;
		foreach (var box in Boxes)
			if (box && box.m_nview && box.m_nview.IsOwner() && TryTake(box, name, keepInBox, out _)) return true;
		if (!allowHandoff) return false;
		foreach (var box in Boxes)
		{
			if (!box || !box.m_nview || box.m_nview.IsOwner()) continue;
			if (TryTake(box, name, keepInBox, out _)) return true;
			if (Waiting) break;
		}
		return false;
	}

	internal bool TryTake(Container box, string name, int keepInBox, out bool cheated)
	{
		cheated = false;
		return Prepare(box, name, keepInBox) && Consume(box, name, out cheated);
	}

	private bool Prepare(Container box, string name, int keepInBox)
	{
		if (!box || string.IsNullOrEmpty(name) || !box.GetInventory().HaveItem(name) ||
			keepInBox > 0 && box.GetInventory().CountItems(name) <= keepInBox || !Acquire(box)) return false;
		return keepInBox <= 0 || box.GetInventory().CountItems(name) > keepInBox;
	}

	private bool Consume(Container box, string name, out bool cheated)
	{
		cheated = false;
		var inventory = box.GetInventory();
		var item = inventory.GetItem(name);
		if (item == null || item.m_stack <= 0 || item.m_dropPrefab && StationFeed.IsRareWoodPrefab(item.m_dropPrefab.name) ||
			!Permitted(box) || !inventory.RemoveItem(item, 1)) return false;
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
		if (!box || amount <= 0 || !DrawerRules.Accepts(box, item)) return false;
		if (kiln && ChestOrder.Capacity(box.GetInventory(), item, ChestOrder.Any) <= 0) return false;
		if (!Acquire(box)) return false;
		var inventory = box.GetInventory();
		if (ChestOrder.Capacity(inventory, item, ChestOrder.Any) <= 0) return false;
		var copy = ChestOrder.Copy(inventory);
		for (int remaining = amount; remaining > 0;)
		{
			int chunk = Math.Min(remaining, ChestOrder.Capacity(copy, item, ChestOrder.Any));
			if (chunk <= 0 || !ChestOrder.Insert(copy, ChestOrder.Portion(item, chunk), ChestOrder.Any)) return false;
			remaining -= chunk;
		}
		if (!Eligible(box) || !box.m_nview.IsOwner() || !Permitted(box) || !DrawerRules.Accepts(box, item)) return false;
		inventory.m_inventory.Clear();
		inventory.m_inventory.AddRange(copy.m_inventory);
		box.Save();
		inventory.Changed();
		return true;
	}

	private static bool Available(Container box, bool allowBusy = false)
	{
		if (!box || box.m_loading || box.GetInventory() == null || !box.m_nview ||
			!box.m_nview.IsValid() || (box.m_wagon && box.m_wagon.InUse())) return false;
		var state = box.m_nview.GetZDO();
		return (allowBusy || ResourceTurn.CanAutomate(box)) && !state.GetBool(SaveKeys.ChestIgnore) &&
			string.IsNullOrEmpty(state.GetString(SaveKeys.ChestReceipts));
	}

	internal static bool PlayerBuilt(Container box)
	{
		var piece = box.GetComponentInParent<Piece>();
		return piece && piece.IsPlacedByPlayer() && !box.GetComponentInParent<Vagon>() &&
			!box.GetComponentInParent<Ship>();
	}
}
