using System;
using System.Collections.Generic;
using HarmonyLib;
using SoftReferenceableAssets;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Hold a small, short-lived set of *additional* async references. Calling
// PokeCanSpawnLocation here would install a first-spawn/proxy decision in the
// game's shared cache. That decision belongs to the actual spawn request.
[HarmonyPatch]
internal static class LocationWarmup
{
	private const int MaxLocations = 4, MaxRooms = 12;
	private const int MaxScan = 24;
	private const float Lifetime = 10f;
	private static readonly List<Lease> assets = new(MaxLocations + MaxRooms);
	private static readonly List<LocationLead> leads = new();
	private static ZoneSystem world;
	private static BoundaryLead boundary;
	private static readonly Dictionary<Vector2s, int> visited = new();
	private static int nextPlayer, nextProxy, waitingHash;
	private static float nextWork;
	private static bool unavailable;

	private sealed class Lease
	{
		internal SoftReference<GameObject> Asset;
		internal float ReleaseAt;
		internal bool Room, Checked;
		internal int ReadyFrame, ReadySession;
		internal Room.Theme Themes;
		internal int Index;
	}

	internal static bool Large(ZoneSystem.ZoneLocation location) => location != null &&
		LocationLead.Large(location.m_exteriorRadius, location.m_interiorRadius, location.m_unique,
			location.m_prefabName ?? location.m_name);

	internal static string Status(SoftReference<GameObject> prefab)
	{
		foreach (var lease in assets)
		{
			if (lease.Room || lease.Asset.m_assetID != prefab.m_assetID) continue;
			// First observed completion, in frames before the clone. No earlier
			// observation means the lease alone cannot establish readiness.
			return lease.ReadySession == PerformanceMetrics.Session ? $"leased readyFrames={Time.frameCount - lease.ReadyFrame}" : "leased";
		}
		return "unleased";
	}

	private static void Release(int index)
	{
		var lease = assets[index];
		assets.RemoveAt(index);
		try { lease.Asset.Release(); }
		catch (Exception error) { AllInOnePlugin.Log?.LogDebug(error); }
	}

	internal static void Reset()
	{
		while (assets.Count != 0) Release(assets.Count - 1);
		leads.Clear();
		visited.Clear();
		boundary = default;
		world = null;
		nextPlayer = nextProxy = waitingHash = 0;
		nextWork = 0;
		unavailable = false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "OnDestroy")]
	private static void Destroy(ZoneSystem __instance)
	{
		if (ReferenceEquals(world, __instance)) Reset();
	}

	// A joining client does not have the server's complete location table.
	// Before IsActiveAreaLoaded succeeds the temporary list still belongs to
	// the previous pass. Inspect a bounded slice of the live input instead.
	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
	private static void AllInOne_Pending(ZNetScene __instance, List<ZDO> __0)
	{
		if (!world || unavailable || waitingHash != 0 || !Settings.Ready || Rules.Locations <= 0 ||
			!ZNet.instance || ZNet.instance.IsServer() || !world.m_locationProxyPrefab || FrameBudget.RemainingMs <= 0) return;
		var waiting = SceneCreation.NearListReady ? __instance.m_tempCurrentObjects2 : __0;
		if (waiting.Count == 0) return;
		using var slice = FrameBudget.Enter();
		int proxy = __instance.GetPrefabHash(world.m_locationProxyPrefab);
		for (int i = 0; i < Math.Min(waiting.Count, MaxScan); ++i)
		{
			if (nextProxy >= waiting.Count) nextProxy = 0;
			var data = waiting[nextProxy++];
			if (data == null || !data.IsValid() || data.Created || data.GetPrefab() != proxy) continue;
			waitingHash = data.GetInt(ZDOVars.s_location);
			if (waitingHash != 0) break;
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "Update")]
	private static void AllInOne_Tick(ZoneSystem __instance)
	{
		if (!ReferenceEquals(world, __instance))
		{
			Reset();
			world = __instance;
		}
		if (unavailable) return;
		var net = ZNet.instance;
		if (!Settings.Ready || Rules.Locations <= 0 || !net || net.HaveStopped ||
			ZNet.GetConnectionStatus() != ZNet.ConnectionStatus.Connected)
		{
			Reset();
			return;
		}
		float now = Time.unscaledTime;
		if (now < nextWork) return;
		nextWork = now + .05f;
		using var slice = FrameBudget.Enter();
		try
		{
			// Release even in a run of expensive frames.
			for (int i = assets.Count - 1; i >= 0; --i)
			{
				var lease = assets[i];
				if (lease.ReleaseAt <= now) Release(i);
				else if (PerformanceMetrics.Enabled && !lease.Room && lease.ReadySession != PerformanceMetrics.Session && lease.Asset.IsLoaded)
				{
					lease.ReadyFrame = Time.frameCount;
					lease.ReadySession = PerformanceMetrics.Session;
				}
			}
			if (FrameBudget.RemainingMs <= 0) return;
			if (!net.IsServer())
			{
				int hash = waitingHash;
				waitingHash = 0;
				if (hash != 0 && Warm(world.GetLocation(hash), now, false)) return;
				if (visited.Count != 0 && ScenePacing.Limited)
				{
					var position = net.GetReferencePosition();
					Incoming(position, ZoneSystem.GetZone(position), now, true);
				}
				return;
			}
			if (!world.LocationsGenerated) return;
			if (!Scan(net, now) && FrameBudget.RemainingMs > 0) WarmRoom(now);
		}
		catch (Exception error)
		{
			// A missing or incompatible mod asset must not break zone generation.
			Reset();
			world = __instance;
			unavailable = true;
			AllInOnePlugin.Log?.LogDebug(error);
		}
	}

	private static bool Scan(ZNet net, float now)
	{
		var peers = net.GetPeers();
		int local = Settings.Dedicated ? 0 : 1;
		int count = peers.Count + local;
		if (count == 0) return false;
		if (nextPlayer >= count) nextPlayer = 0;
		int slot = nextPlayer++;
		var peer = slot == 0 && local == 1 ? null : peers[slot - local];
		if (peer != null && !peer.IsReady()) return false;
		var position = peer == null ? net.GetReferencePosition() : peer.GetRefPos();
		var center = ZoneSystem.GetZone(position);
		if (peer == null && ScenePacing.Limited && Incoming(position, center, now, false)) return true;
		while (leads.Count <= slot) leads.Add(default);
		var lead = leads[slot];
		int radius = Math.Min(10, world.m_simulationDistance.TotalSimulationDistance + 1);
		for (int i = 0; i < MaxScan && lead.Next(center.x, center.y, radius, out int x, out int z); ++i)
		{
			var zone = new Vector2s(x, z);
			if (!world.m_locationInstances.TryGetValue(zone, out var entry) ||
				(entry.m_placed && (peer != null || world.m_zones.ContainsKey(zone)))) continue;
			if (!Warm(entry.m_location, now, !entry.m_placed)) continue;
			leads[slot] = lead;
			return true;
		}
		leads[slot] = lead;
		return false;
	}

	// A joining client learns only the hash of a house it has already seen.
	// This hint can request an asset, never a spawn or a network view.
	internal static void Remember(ZoneSystem source, Vector3 position, int hash)
	{
		if (!ReferenceEquals(source, world) || !ZNet.instance || ZNet.instance.IsServer()) return;
		var zone = ZoneSystem.GetZone(position);
		if (visited.Count >= 64 && !visited.ContainsKey(zone)) visited.Clear();
		visited[zone] = hash;
	}

	private static bool Incoming(Vector3 position, Vector2s center, float now, bool joining)
	{
		var origin = ZoneSystem.GetZonePos(center);
		if (!boundary.Approach(position.x, position.z, origin.x, origin.z, world.m_zoneSize, out int dx, out int dz)) return false;
		int radius = world.m_simulationDistance.NearSimulationDistance;
		if (radius < 1 || radius > 10) return false;
		for (int i = -radius; i <= radius; i++)
		{
			var zone = new Vector2s(center.x + dx * (radius + 1) + dz * i, center.y + dz * (radius + 1) + dx * i);
			if (world.m_zones.ContainsKey(zone)) continue;
			ZoneSystem.ZoneLocation location;
			if (joining)
			{
				if (!visited.TryGetValue(zone, out int hash)) continue;
				location = world.GetLocation(hash);
			}
			else
			{
				if (!world.m_locationInstances.TryGetValue(zone, out var entry) || !entry.m_placed) continue;
				location = entry.m_location;
			}
			if (location == null || !location.m_enable || !LocationLead.HeavyHouse(location.m_prefabName ?? location.m_name)) continue;
			foreach (var lease in assets)
				if (!lease.Room && lease.Asset.m_assetID == location.m_prefab.m_assetID)
					lease.ReleaseAt = now + Lifetime;
			if (Warm(location, now, false)) return true;
		}
		return false;
	}

	private static bool Warm(ZoneSystem.ZoneLocation location, float now, bool first)
	{
		if (!Large(location) || !location.m_enable) return false;
		return Load(location.m_prefab, now, room: false, inspect: first);
	}

	private static bool Load(SoftReference<GameObject> reference, float now, bool room, bool inspect = false)
	{
		if (!reference.IsValid || reference.IsLoaded || reference.IsLoading) return false;
		int count = 0;
		foreach (var held in assets)
		{
			if (held.Asset.m_assetID == reference.m_assetID) return false;
			if (held.Room == room) count++;
		}
		if (count >= (room ? MaxRooms : MaxLocations)) return false;
		reference.LoadAsync();
		assets.Add(new Lease { Asset = reference, ReleaseAt = now + Lifetime, Room = room, Checked = !inspect });
		return true;
	}

	private static void WarmRoom(float now)
	{
		// DungeonGenerator.GetAvailableRoomPrefabs clears a static scratch list.
		// Read the theme and room table directly and split requests across frames.
		if (!DungeonDB.instance) return;
		var rooms = DungeonDB.GetRooms();
		int reads = 0;
		for (int i = 0; i < assets.Count; ++i)
		{
			var lease = assets[i];
			if (lease.Room || lease.ReleaseAt <= now + 1f) continue;
			if (!lease.Checked)
			{
				if (!lease.Asset.IsLoaded) continue;
				lease.Checked = true;
				var prefab = lease.Asset.Asset;
				if (!prefab) continue;
				var generator = prefab.GetComponentInChildren<DungeonGenerator>(true);
				if (generator) lease.Themes = generator.m_themes;
				return;
			}
			if (lease.Themes == Room.Theme.None) continue;
			while (lease.Index < rooms.Count && reads++ < MaxScan && FrameBudget.RemainingMs > 0)
			{
				var room = rooms[lease.Index++];
				if (room != null && room.m_enabled && (room.m_theme & lease.Themes) != 0 &&
					Load(room.m_prefab, now, room: true)) return;
			}
			if (reads >= MaxScan) return;
		}
	}
}
