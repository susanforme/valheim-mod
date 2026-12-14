// Server checks use the connected peer, including in zones without a local player.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class WorldAccess
{
	private static readonly Dictionary<int, PrivateArea> Wards = new();
	private static float radius;
	private static bool loadedPrefabs;
	// Reuse search buffers on the Unity thread only. FindObjects runs afresh
	// for every check, so a ward change takes effect even within the same frame.
	private sealed class Search
	{
		internal readonly HashSet<ZoneSystem.SectorIndex> Seen = new();
		internal readonly List<ZDO> Objects = new();
	}
	private static Search spare = new();

	// Some game builds expose these methods only in publicized reference assemblies.
	private static class Access
	{
		internal static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> Find =
			AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
				AccessTools.Method(typeof(ZDOMan), "FindObjects", new[] { typeof(Vector2s), typeof(List<ZDO>), typeof(HashSet<ZoneSystem.SectorIndex>) }));
		internal static readonly AccessTools.FieldRef<ZNetPeer, long> PeerPlayer =
			AccessTools.FieldRefAccess<ZNetPeer, long>("m_playerID");
	}

	internal static bool Within(Vector3 origin, Vector3 point, float radius) =>
		WorldRange.Near(point.x - origin.x, point.y - origin.y, point.z - origin.z, radius);

	internal static void Clear()
	{
		Wards.Clear();
		loadedPrefabs = false;
		radius = 0;
	}

	internal static bool PlayerFor(long sender, out long id, out Vector3 position, out string author)
	{
		id = 0;
		position = default;
		author = "";
		if (sender == ZNet.GetUID())
		{
			if (Settings.Dedicated || !Player.m_localPlayer || Player.m_localPlayer.IsDead()) return false;
			position = Player.m_localPlayer.transform.position;
			id = Player.m_localPlayer.GetPlayerID();
			author = UserInfo.GetLocalUser().UserId.ToString();
			return true;
		}
		var peer = ZNet.instance.GetPeer(sender);
		if (peer == null || !peer.IsReady() || peer.m_characterID.IsNone()) return false;
		var character = ZDOMan.instance.GetZDO(peer.m_characterID);
		if (character == null || !character.IsValid() || character.GetOwner() != sender || character.GetFloat(ZDOVars.s_health, 1f) <= 0) return false;
		position = character.GetPosition();
		id = Access.PeerPlayer(peer);
		if (id == 0L) id = character.GetLong(ZDOVars.s_playerID);
		foreach (var info in ZNet.instance.GetPlayerList())
			if (info.m_characterID == peer.m_characterID) { author = info.m_userInfo.m_id.ToString(); break; }
		return id != 0;
	}

	internal static bool CanChange(ZDO record, long playerId) => CanChange(record.GetPosition(), playerId);

	internal static bool CanChange(Vector3 point, long playerId, float padding = 0f, List<Vector3> footprint = null)
	{
		if (!ZNetScene.instance || ZDOMan.instance == null || !WorldRange.Near(point.x, point.y, point.z, 100000f) || !(padding >= 0f && padding <= 256f)) return false;
		if (!loadedPrefabs)
		{
			foreach (var prefab in ZNetScene.instance.m_prefabs)
			{
				if (!prefab || !prefab.TryGetComponent(out PrivateArea area)) continue;
				Wards[prefab.name.GetStableHashCode()] = area;
				radius = Mathf.Max(radius, area.m_radius);
			}
			loadedPrefabs = ZNetScene.instance.m_prefabs.Count != 0;
		}
		var search = spare ?? new Search();
		spare = null;
		try { return Check(search, point, playerId, padding, footprint); }
		finally
		{
			search.Seen.Clear();
			search.Objects.Clear();
			spare = search;
		}
	}

	private static bool Check(Search search, Vector3 point, long playerId, float padding, List<Vector3> footprint)
	{
		var centre = ZoneSystem.GetZone(point);
		var seen = search.Seen;
		var objects = search.Objects;
		int extent = Math.Max(1, Mathf.CeilToInt((radius + padding) / 64f));
		for (int x = -extent; x <= extent; ++x)
		for (int y = -extent; y <= extent; ++y)
			Access.Find(ZDOMan.instance, new Vector2s(centre.x + x, centre.y + y), objects, seen);

		foreach (var obj in objects)
		{
			if (!Wards.TryGetValue(obj.GetPrefab(), out var ward) ||
				!obj.GetBool(ZDOVars.s_enabled, ward.m_enabledByDefault)) continue;
			var delta = point - obj.GetPosition();
			if (delta.x * delta.x + delta.z * delta.z > (ward.m_radius + padding) * (ward.m_radius + padding)) continue;
			// A terrain batch covers a 64 m square. Check exact edited cells within
			// the search circle so a ward outside a winding road does not block it.
			if (footprint != null)
			{
				var pos = obj.GetPosition();
				bool touches = false;
				foreach (var cell in footprint)
				{
					float dx = cell.x - pos.x, dz = cell.z - pos.z;
					if (dx * dx + dz * dz <= ward.m_radius * ward.m_radius) { touches = true; break; }
				}
				if (!touches) continue;
			}
			// Server-owned AI has no player identity. It may only act outside all active wards.
			if (playerId == 0) return false;
			if (obj.GetLong(ZDOVars.s_creator) == playerId) continue;

			// Prefer the game's own permission check when the server simulates this ward.
			var instance = ZNetScene.instance.FindInstance(obj.m_uid);
			if (instance && instance.TryGetComponent(out PrivateArea loaded))
			{
				if (!WardAccess.Permitted(loaded, playerId)) return false;
				continue;
			}
			bool permitted = false;
			int count = Math.Min(1024, obj.GetInt(ZDOVars.s_permitted));
			for (int i = 0; i < count; i++)
				if (obj.GetLong("pu" + i) == playerId) { permitted = true; break; }
			if (!permitted) return false;
		}
		return true;
	}
}
