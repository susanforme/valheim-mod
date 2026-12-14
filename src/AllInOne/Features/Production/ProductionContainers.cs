using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using AllInOne.PortalList;
using UnityEngine;

namespace AllInOne;

// A station runs on the current owner of its ZDO. Its creator supplies the
// access identity, so the result does not depend on which peer owns the zone.
internal static class ProductionContainers
{
	private static float pruneAt;

	internal static List<Container> Nearby(GameObject station, float radius, bool checkWard,
		bool playerBuiltOnly = false, bool includeOpen = false)
	{
		var result = new List<Container>();
		var position = station.transform.position;
		var piece = station.GetComponentInParent<Piece>();
		long creator = piece ? piece.GetCreator() : 0L;
		var net = ZNet.instance;
		var local = Settings.Dedicated ? null : Player.m_localPlayer;
		if (local && net && net.IsServer() && !ZNet.IsOpenServer()) creator = local.GetPlayerID();
		bool canRequest = !playerBuiltOnly && local && local.GetPlayerID() == creator;
		bool isServer = net && net.IsServer();
		float radiusSquared = radius * radius;
		if (Time.unscaledTime >= pruneAt)
		{
			pruneAt = Time.unscaledTime + 10f;
			ContainerScanner.All.RemoveWhere(box => !box);
		}
		foreach (Container box in ContainerScanner.All)
		{
			if (!box || (box.transform.position - position).sqrMagnitude > radiusSquared || !Available(box) ||
				(!includeOpen && ContainerScanner.IsOpen(box)) || !box.CheckAccess(creator)) continue;
			if (!box.m_nview.IsOwner() && (playerBuiltOnly ||
				(box.m_nview.GetZDO().HasOwner() ? !canRequest : !isServer))) continue;
			if (box.GetComponentInParent<Player>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>() ||
				box.GetComponentInParent<Incinerator>() || box.GetComponentInParent<TombStone>() ||
				(box.m_defaultItems?.m_drops?.Count ?? 0) != 0) continue;
			if (playerBuiltOnly && !PlayerBuilt(box)) continue;
			if (checkWard && (playerBuiltOnly || box.m_checkGuardStone) &&
				!PortalPermissions.CanChange(box.transform.position, creator)) continue;
			result.Add(box);
		}
		result.Sort((left, right) => (left.transform.position - position).sqrMagnitude
			.CompareTo((right.transform.position - position).sqrMagnitude));
		return result;
	}

	internal static bool CanWrite(Container box) => Available(box) && box.m_nview.IsOwner() && !ContainerScanner.IsOpen(box);

	internal static bool Acquire(Container box)
	{
		if (!Available(box) || ContainerScanner.IsOpen(box)) return false;
		var view = box.m_nview;
		if (view.IsOwner()) return ChestHandoff.Acquire(box);
		if (!view.GetZDO().HasOwner() && ZNet.instance && ZNet.instance.IsServer())
		{
			view.ClaimOwnership();
			return CanWrite(box) && ChestHandoff.Acquire(box);
		}
		// Only a real client who passed the actor check can request the native idle
		// handoff. Prefetch does not claim the chest on a failed or delayed reply.
		if (!Settings.Dedicated && Player.m_localPlayer) ChestHandoff.Prefetch(box);
		return false;
	}

	internal static bool TryStore(List<Container> boxes, ItemDrop prefab, int amount, bool preferExisting, bool cheated = false)
	{
		if (!prefab || amount <= 0) return false;
		var item = prefab.m_itemData.Clone();
		item.m_dropPrefab = prefab.gameObject;
		item.m_worldLevel = (byte)Game.m_worldLevel;
		item.m_cheated |= cheated;
		return (preferExisting && Store(matchingOnly: true)) || Store(matchingOnly: false);

		bool Store(bool matchingOnly)
		{
			foreach (Container box in boxes)
			{
				if (!CanWrite(box) || (matchingOnly && !box.GetInventory().HaveItem(item.m_shared.m_name))) continue;
				if (TryStore(box, item, amount)) return true;
			}
			return false;
		}
	}

	internal static bool TryStore(Container box, ItemDrop.ItemData item, int amount)
	{
		if (!CanWrite(box) || !DrawerRules.Accepts(box, item)) return false;
		box.Load();
		var inventory = box.GetInventory();
		var copy = ChestOrder.Copy(inventory);
		for (int remaining = amount; remaining > 0;)
		{
			int chunk = Math.Min(remaining, ChestOrder.Capacity(copy, item, ChestOrder.Any));
			if (chunk <= 0 || !ChestOrder.Insert(copy, ChestOrder.Portion(item, chunk), ChestOrder.Any)) return false;
			remaining -= chunk;
		}
		if (!CanWrite(box)) return false;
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
		return !state.GetBool(SaveKeys.ChestIgnore) && string.IsNullOrEmpty(state.GetString(SaveKeys.ChestReceipts));
	}

	private static bool PlayerBuilt(Container box)
	{
		var piece = box.GetComponentInParent<Piece>();
		return piece && piece.IsPlacedByPlayer() && !box.GetComponentInParent<Vagon>() &&
			!box.GetComponentInParent<Ship>();
	}
}
