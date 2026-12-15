using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

// Dedicated servers can replicate a remote zone's ZDOs without instantiating
// its Unity objects. Container positions and policies stay available there.
internal static partial class LogisticsWorld
{
	private static class Objects
	{
		internal static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> Find =
			AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
				AccessTools.Method(typeof(ZDOMan), "FindObjects",
					new[] { typeof(Vector2s), typeof(List<ZDO>), typeof(HashSet<ZoneSystem.SectorIndex>) }));
	}

	internal sealed class Box
	{
		internal readonly ZDO Record;
		internal readonly Container Prefab;
		internal readonly string PrefabName;
		internal readonly Vector3 Offset;
		internal readonly bool Cargo;
		internal bool Changed;

		internal Box(ZDO record, GameObject root, Container prefab)
		{
			Record = record;
			Prefab = prefab;
			PrefabName = root.name;
			Offset = root.transform.InverseTransformPoint(prefab.transform.position);
			Cargo = LogisticsModule.CargoSource(prefab);
		}

		internal Vector3 Position => Record.GetPosition() + Record.GetRotation() * Offset;

		internal Container Live
		{
			get
			{
				var obj = ZNetScene.instance.FindInstance(Record.m_uid);
				var box = obj ? obj.GetComponentInChildren<Container>(true) : null;
				return box && box.m_nview && box.m_nview.IsValid() && box.m_nview.GetZDO() == Record ? box : null;
			}
		}

		internal bool Idle
		{
			get
			{
				if (!Record.IsValid() || Record.GetInt(ZDOVars.s_inUse) != 0 ||
					Cargo && (Record.GetBool(ZDOVars.s_attachJointHash) || VehicleAccess.Busy(Record.m_uid) ||
						MultiUser.ChestAuthority.InFlight(Record.m_uid)) ||
					!string.IsNullOrEmpty(Record.GetString(SaveKeys.ChestReceipts))) return false;
				var box = Live;
				return box ? LogisticsModule.Idle(box) : Prefab.m_name != "piece_chest_drawer";
			}
		}

		internal bool CanAccess(long user)
		{
			if (!Record.IsValid() || user == 0 || Record.GetBool(SaveKeys.ChestIgnore)) return false;
			var box = Live;
			if (box) return LogisticsModule.ServerAccess(box, user);
			if (!ContainerAccess.Allows(Prefab, Record, user)) return false;
			return !Prefab.m_checkGuardStone || WorldAccess.CanChange(Position, user);
		}

		internal bool AllowsTransfer
		{
			get
			{
				var live = Live;
				return Record.IsValid() && (live || Prefab.m_name != "piece_chest_drawer") &&
					LogisticsModule.AllowsTransfer(Record, live);
			}
		}
	}

	internal static Box FindBox(ZDOID id) => FindBox(ZDOMan.instance.GetZDO(id));

	internal static Box FindBox(ZDO record)
	{
		if (record == null || !record.IsValid() || record.GetBool(SaveKeys.ChestIgnore)) return null;
		var root = ZNetScene.instance.GetPrefab(record.GetPrefab());
		var prefab = root ? root.GetComponentInChildren<Container>(true) : null;
		if (!prefab || !LogisticsModule.StorageType(prefab) || !LogisticsModule.CargoSource(prefab) &&
			prefab.m_name != "piece_chest_drawer" && record.GetLong(ZDOVars.s_creator) == 0) return null;
		return new Box(record, root, prefab);
	}

	internal static List<ZDO> Nearby(Vector3 center, float radius)
	{
		var objects = new List<ZDO>();
		Fill(ZoneSystem.GetZone(center), Extent(radius), objects, new HashSet<ZoneSystem.SectorIndex>());
		return objects;
	}

	private static bool HasContainer(int hash)
	{
		var root = ZNetScene.instance.GetPrefab(hash);
		return root && root.GetComponentInChildren<Container>(true) != null;
	}

	private static int Extent(float radius) => Mathf.Max(1, Mathf.CeilToInt(radius / 64f));

	private static void Fill(Vector2s sector, int extent, List<ZDO> objects, HashSet<ZoneSystem.SectorIndex> seen)
	{
		for (int x = -extent; x <= extent; ++x)
		for (int y = -extent; y <= extent; ++y)
			Objects.Find(ZDOMan.instance, new Vector2s(sector.x + x, sector.y + y), objects, seen);
	}

	internal static Item GroundItem(ZDO record)
	{
		if (record == null || !record.IsValid() || record.GetBool(ZDOVars.s_piece) ||
			record.GetByteArray(ZDOVars.s_itemData) is not { Length: > 2 }) return null;
		long spawn = record.GetLong(ZDOVars.s_spawnTime);
		if (spawn <= 0 || ZNet.instance.GetTime().Ticks - spawn < TimeSpan.TicksPerSecond * (double)GroundStorage.Delay) return null;
		var prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var itemDrop)) return null;
		var live = LiveDrop(record);
		if (live && (live.m_pickupRequester || live.IsPiece())) return null;
		if (prefab.TryGetComponent<Fish>(out _))
		{
			if (record.GetInt(ZDOVars.s_hooked) != 0) return null;
			// A headless zone can lack live water simulation. Never infer a
			// stranded fish from altitude alone when water collection is off.
			if (!GroundStorage.FishSuction && (!live || !live.TryGetComponent<Fish>(out var fish) ||
				!fish.IsOutOfWater())) return null;
		}
		else if (!itemDrop.m_autoPickup) return null;
		var item = itemDrop.m_itemData.Clone();
		try { ItemDrop.LoadFromZDO(item, record); }
		catch (System.IO.IOException) { return null; }
		catch (ArgumentException) { return null; }
		item.m_dropPrefab = prefab;
		return item.m_stack > 0 ? item : null;
	}

	internal static ItemDrop LiveDrop(ZDO record)
	{
		var go = ZNetScene.instance.FindInstance(record.m_uid);
		var drop = go ? go.GetComponent<ItemDrop>() : null;
		return drop && drop.m_nview && drop.m_nview.IsValid() && drop.m_nview.GetZDO() == record ? drop : null;
	}

	internal static Inventory ReadInventory(Box box) => ReadInventory(box, out _);

	internal static Inventory ReadInventory(Box box, out Vector2i capacity, bool warehouse = false)
	{
		capacity = default;
		if ((warehouse ? !box.AllowsTransfer : !box.Idle) || ObjectDB.instance == null) return null;
		int width = box.Prefab.m_width;
		int height = ChestSizes.ConfiguredHeight(box.Prefab);
		if (box.Cargo)
		{
			width = Math.Max(width, box.Record.GetInt("Container.m_width"));
			height = Math.Max(height, box.Record.GetInt("Container.m_height"));
		}
		if (width < 1 || height < 1 || width > 128 || height > 128) return null;
		capacity = new Vector2i(width, height);

		// Never reload an open chest from a replica or take ownership from its user.
		// The owner applies each order to a fresh snapshot of the live inventory.
		if (warehouse && box.Live is Container live && live && live.m_inUse)
			return box.Record.IsOwner() ? MultiUser.ChestOrder.Copy(live.GetInventory()) : null;
		return ReadSnapshot(box.Record, box.Prefab.m_name, width, height);
	}

	// A pulled cart is not idle for unloading but its server-side cargo must
	// still be decoded before a portal transfer, including in unloaded zones.
	internal static Inventory ReadCargo(ZDO record, Container box)
	{
		int width = Math.Max(box.m_width, record.GetInt("Container.m_width"));
		int height = Math.Max(box.m_height, record.GetInt("Container.m_height"));
		if (width < 1 || height < 1 || width > 128 || height > 128 || !ObjectDB.instance) return null;
		return ReadSnapshot(record, box.m_name, width, height);
	}

	private static Inventory ReadSnapshot(ZDO record, string name, int width, int height)
	{
		if (!ContainerContents.TryRead(record, out var contents)) return null;
		var inventory = new Inventory(name, null, width, height);
		if (contents == null || contents.Length == 0) return inventory;
		var packet = new ZPackage(contents);
		var version = (Version.Item)packet.ReadInt();
		if (version >= Version.Item.Smaller)
		{
			int count = packet.ReadUShort();
			for (int i = 0; i < count; ++i)
			{
				var (hash, item) = Item.Load(packet, version);
				var prefab = ObjectDB.instance.GetItemPrefab(hash);
				if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var source) || item.m_stack < 1) return null;
				item.m_dropPrefab = prefab;
				item.m_shared = source.m_itemData.m_shared;
				inventory.m_inventory.Add(item);
			}
			if (packet.GetPos() != packet.Size()) return null;
		}
		else
		{
			int count = packet.ReadInt();
			var legacy = new Inventory(true);
			var legacyData = new ZPackage(contents);
			legacy.Load(legacyData);
			if (legacyData.GetPos() != legacyData.Size() || legacy.GetAllItems().Count != count) return null;
			foreach (var item in legacy.GetAllItems())
			{
				if (!item.m_dropPrefab || !item.m_dropPrefab.TryGetComponent<ItemDrop>(out var source)) return null;
				item.m_shared = source.m_itemData.m_shared;
				inventory.m_inventory.Add(item);
			}
		}
		// Saved items can occupy slots outside a freshly lowered capacity.
		// Keep those positions addressable through the entire transfer.
		var occupied = new HashSet<Vector2i>();
		foreach (var item in inventory.GetAllItems())
		{
			var slot = item.m_gridPos;
			if (slot.x < 0 || slot.y < 0 || slot.x > 128 || slot.y > 128 || !occupied.Add(slot)) return null;
			inventory.m_width = Math.Max(inventory.m_width, slot.x + 1);
			inventory.m_height = Math.Max(inventory.m_height, slot.y + 1);
		}
		return inventory;
	}

	internal static void UpdateLive(Box box, Inventory source)
	{
		var live = box.Live;
		if (!live || live.m_inventory == null) return;
		live.m_lastRevision = box.Record.DataRevision;
		var target = live.m_inventory;
		target.m_inventory.Clear();
		target.m_inventory.AddRange(source.m_inventory);
	}

	internal static void NotifyInventory(Box box)
	{
		var live = box.Live;
		if (!live || live.m_inventory == null) return;
		try
		{
			live.m_inventory.Changed();
			if (!Settings.Dedicated) MultiUser.Client.ChestPatches.RefreshDrag(live.m_inventory);
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("logistics.error", error.Message));
		}
	}
}
