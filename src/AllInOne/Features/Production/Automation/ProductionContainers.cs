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
	private readonly int stationRevision, graphRevision;
	private readonly ZDOID stationId;
	private readonly bool routed;
	private readonly bool checkWard, playerBuiltOnly, allowHandoff;
	private readonly Smelter kiln;
	private readonly BaseCoverage lineArea;
	private BaseCoverage managedArea;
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
		graphRevision = LineGraph.Version;
		stationId = view.GetZDO().m_uid;
		routed = LineBoxes.Routed(stationId);
		allowHandoff |= routed;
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
		bool checkedArea = false;
		List<Container> priority = null;
		// Keep the spatial query local. Resolve assigned chests by ID, including
		// those inside the radius, so a chest is considered exactly once.
		var nearby = ContainerScanner.Candidates(position, search);
		var assigned = routed ? LineBoxes.At(stationId) : Array.Empty<ZDOID>();
		for (int i = 0; i < nearby.Count + assigned.Count; i++)
		{
			bool linked = i >= nearby.Count;
			var box = linked ? ContainerScanner.Resolve(assigned[i - nearby.Count]) : nearby[i];
			if (linked && (!box || Settings.Dedicated && box.m_nview && !box.m_nview.IsOwner()) &&
				LineBoxes.CanRequest(stationId, assigned[i - nearby.Count], false, true))
				LineDispatch.NeedStock(stationId);
			if (!box) continue;
			if (!Available(box, allowBusy: kiln))
			{
				// A concurrent withdrawal can reserve the assigned output chest
				// before Fallback even sees it. Keep the lot in the outbox.
				if (linked && includeOpen && LineBoxes.CanRequest(stationId, assigned[i - nearby.Count], true, true))
					Waiting = true;
				continue;
			}
			if (!includeOpen && ContainerScanner.IsOpen(box)) continue;
			if (!linked && (Distance(box.transform.position) > radiusSquared || Linked(box))) continue;
			if (!box.m_nview.IsOwner() && (!allowHandoff && !linked ||
				(box.m_nview.GetZDO().HasOwner() ? !(canRequest || linked && local) : !server))) continue;
			if (box.GetComponentInParent<Player>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() ||
				box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<TombStone>() ||
				(box.m_defaultItems?.m_drops?.Count ?? 0) != 0) continue;
			if (playerBuiltOnly && !PlayerBuilt(box)) continue;
			if (!checkedArea)
			{
				lineArea = LineDispatch.ContainerArea(view.GetZDO(), position);
				checkedArea = true;
			}
			if (!InArea(box) || !Permitted(box)) continue;
			if (linked && LineGraph.Connected(box.m_nview.GetZDO().m_uid, stationId)) (priority ??= new()).Add(box);
			else Boxes.Add(box);
		}
		int Compare(Container a, Container b) => Distance(a.transform.position).CompareTo(Distance(b.transform.position));
		if (Boxes.Count > 1) Boxes.Sort(Compare);
		if (priority != null)
		{
			if (priority.Count > 1) priority.Sort(Compare);
			Boxes.InsertRange(0, priority);
		}
	}

	internal bool Upstream(Container box)
	{
		return routed && LineGraph.Connected(box.m_nview.GetZDO().m_uid, stationId) && Linked(box);
	}

	private bool Linked(Container box) => routed && LineBoxes.Linked(stationId, box.m_nview.GetZDO().m_uid);

	private bool InArea(Container box)
	{
		if (lineArea != null) return lineArea.Contains(box.transform.position);
		if (!LineBoxes.Managed(box.m_nview.GetZDO().m_uid)) return true;
		managedArea ??= BaseDetection.MembershipAt(station.transform.position);
		return managedArea.Contains(box.transform.position);
	}

	private bool Permitted(Container box)
	{
		if (!ContainerAccess.AllowsLive(box, creator)) return false;
		if (LineBoxes.Managed(box.m_nview.GetZDO().m_uid))
			return PlayerBuilt(box) && WorldAccess.CanChange(view.GetZDO(), creator) && WorldAccess.CanChange(box.transform.position, creator);
		return !(box.m_checkGuardStone || checkWard) || WorldAccess.CanChange(box.transform.position, creator);
	}

	private bool Eligible(Container box) =>
		Settings.Ready && station && view && view.IsValid() && view.IsOwner() && view.GetZDO().OwnerRevision == stationRevision &&
		graphRevision == LineGraph.Version && !StationState.Paused(view.GetZDO()) && Available(box) && !ContainerScanner.IsOpen(box) &&
		(DistanceSquared(box.transform.position) <= radiusSquared || Linked(box)) && InArea(box);

	// An extended search must not widen the opposite direction (e.g. a fuel
	// chest outside the ordinary radius cannot receive unassigned products).
	private bool Route(Container box, bool deposit, GameObject prefab, out int keep)
	{
		keep = 0;
		if (!box || !box.m_nview || !box.m_nview.IsValid() || graphRevision != LineGraph.Version) return false;
		if (!routed && !LineBoxes.Managed(box.m_nview.GetZDO().m_uid)) return true;
		return LineBoxes.Allows(stationId, box.m_nview.GetZDO().m_uid, deposit, prefab ? prefab.name : null,
			DistanceSquared(box.transform.position) <= radiusSquared, Linked(box), out keep);
	}

	internal bool CanStore(Container box) => Route(box, true, null, out _);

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
			if (playerBuiltOnly && requested && owner.GetZDO().HasOwner()) return false;
			bool linked = Linked(box);
			if ((!allowHandoff && !linked) || !Permitted(box)) return false;
			if (!owner.GetZDO().HasOwner() && ZNet.instance && ZNet.instance.IsServer())
				owner.ClaimOwnership();
			else
			{
				if (!Settings.Dedicated && Player.m_localPlayer && (linked || playerBuiltOnly || Player.m_localPlayer.GetPlayerID() == creator))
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
			if (kiln || CanStore(box) && Linked(box)) Waiting = true;
			return false;
		}
		return Eligible(box) && owner.IsOwner() &&
			ReferenceEquals(record, owner.GetZDO()) && record.OwnerRevision == revision;
	}

	internal bool HasAtLeast(string name, int threshold) => CountStock(name, threshold, estimate: false);

	private bool CountStock(string name, int threshold, bool estimate, bool input = false)
	{
		if (threshold <= 0) return true;
		foreach (var box in Boxes)
		{
			// A handoff or inventory callback may have revoked a different chest.
			// Remote stock is not a reserve until it can be spent by this owner.
			if (!Eligible(box) || !estimate && !box.m_nview.IsOwner()) continue;
			if (input && !Route(box, false, box.GetInventory().GetItem(name)?.m_dropPrefab, out _)) continue;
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
		if (reserve == int.MaxValue || reserve > 0 && !CountStock(name, reserve + 1, estimate: true, input: true)) return false;
		foreach (var box in Boxes)
		{
			if (!Prepare(box, name, 0)) continue;
			if (reserve > 0 && !CountStock(name, reserve + 1, estimate: false, input: true)) return false;
			if (Consume(box, name, out cheated)) return true;
		}
		return false;
	}

	internal bool TryTakeFuel(ItemDrop fuel, int keepInBox)
	{
		string name = fuel.m_itemData.m_shared.m_name;
		// Routed boxes are sorted upstream first. For ordinary devices prefer
		// locally owned fuel to avoid bouncing a chest between peers.
		if (routed) return TryTakeInOrder(name, keepInBox, out _);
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

	internal bool TryTakeInOrder(string name, int keepInBox, out bool cheated)
	{
		foreach (var box in Boxes)
			if (TryTake(box, name, keepInBox, out cheated)) return true;
		cheated = false;
		return false;
	}

	internal bool TryTake(Container box, string name, int keepInBox, out bool cheated)
	{
		cheated = false;
		return Prepare(box, name, keepInBox) && Consume(box, name, out cheated);
	}

	private bool Prepare(Container box, string name, int keepInBox)
	{
		if (!box || string.IsNullOrEmpty(name)) return false;
		return EnoughInBox(box, name, keepInBox) && Acquire(box) && EnoughInBox(box, name, keepInBox);
	}

	private bool EnoughInBox(Container box, string name, int keepInBox)
	{
		var inventory = box.GetInventory();
		var item = inventory.GetItem(name);
		if (item == null || !Route(box, false, item.m_dropPrefab, out int reserve)) return false;
		int keep = Math.Max(reserve, keepInBox);
		return keep <= 0 || inventory.CountItems(name) > keep;
	}

	private bool Consume(Container box, string name, out bool cheated)
	{
		cheated = false;
		var inventory = box.GetInventory();
		var item = inventory.GetItem(name);
		if (item == null || item.m_stack <= 0 || item.m_equipped || item.m_shared.m_questItem || item.m_worldLevel < Game.m_worldLevel ||
			item.m_dropPrefab && StationFeed.IsRareWoodPrefab(item.m_dropPrefab.name) ||
			!Eligible(box) || !box.m_nview.IsOwner() || !Permitted(box) || !inventory.RemoveItem(item, 1)) return false;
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

	internal bool TryStore(Container box, ItemDrop.ItemData item, int amount) =>
		Store(box, item, amount, null);

	// A line can spread one lot over multiple boxes. Debit the exact saved
	// count before inventory listeners can observe the newly inserted items.
	internal bool Store(Container box, ItemDrop.ItemData item, int amount, Action<int> debit)
	{
		if (!CanStore(box) || amount <= 0 || !DrawerRules.Accepts(box, item)) return false;
		if (kiln && ChestOrder.Capacity(box.GetInventory(), item, ChestOrder.Any) <= 0) return false;
		if (!Acquire(box)) return false;
		var inventory = box.GetInventory();
		if (ChestOrder.Capacity(inventory, item, ChestOrder.Any) <= 0) return false;
		var copy = ChestOrder.Copy(inventory);
		int remaining = amount;
		while (remaining > 0)
		{
			int chunk = Math.Min(remaining, ChestOrder.Capacity(copy, item, ChestOrder.Any));
			if (chunk <= 0) break;
			if (!ChestOrder.Insert(copy, ChestOrder.Portion(item, chunk), ChestOrder.Any)) return false;
			remaining -= chunk;
		}
		if (remaining == amount || remaining > 0 && debit == null ||
			!Eligible(box) || !box.m_nview.IsOwner() || !CanStore(box) || !Permitted(box) || !DrawerRules.Accepts(box, item)) return false;
		inventory.m_inventory.Clear();
		inventory.m_inventory.AddRange(copy.m_inventory);
		box.Save();
		debit?.Invoke(amount - remaining);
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
