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
	private static ZNetScene wardScene;
	private static int prefabCount, namedCount;
	// Reuse search buffers on the Unity thread only. FindObjects runs afresh
	// for every check, so a ward change takes effect even within the same frame.
	private sealed class Search : IDisposable
	{
		internal readonly HashSet<ZoneSystem.SectorIndex> Seen = new();
		internal readonly List<ZDO> Objects = new();

		internal static Search Rent()
		{
			var search = spare ?? new Search();
			spare = null;
			return search;
		}

		public void Dispose()
		{
			Seen.Clear();
			Objects.Clear();
			spare = this;
		}
	}
	private static Search spare = new();

	// Some game builds expose these methods only in publicized reference assemblies.
	private static class Access
	{
		internal static readonly AccessTools.FieldRef<ZNetPeer, long> PeerPlayer =
			AccessTools.FieldRefAccess<ZNetPeer, long>("m_playerID");
	}

	internal static bool Within(Vector3 origin, Vector3 point, float radius) =>
		WorldRange.Near(point.x - origin.x, point.y - origin.y, point.z - origin.z, radius);

	internal static void Clear()
	{
		Wards.Clear();
		wardScene = null;
		prefabCount = namedCount = 0;
		radius = 0;
	}

	// A client-owned chest may receive the host's RPC before the host's Player
	// exists locally. Only accept a live character in the server's roster, never
	// a claimed player ID or a public map pin on its own.
	internal static bool HostCharacter(long sender, long id, out Vector3 position)
	{
		position = default;
		var net = ZNet.instance;
		if (!Settings.Ready || !net || net.HaveStopped || net.IsServer() || !ZNetScene.instance ||
			ZDOMan.instance == null || sender == 0 || id == 0) return false;
		var server = net.GetServerPeer();
		if (server == null || server.m_uid != sender || !server.IsReady() ||
			server.m_rpc == null || !server.m_rpc.IsConnected()) return false;
		foreach (var info in net.GetPlayerList())
		{
			if (info.m_characterID.IsNone()) continue;
			var record = ZDOMan.instance.GetZDO(info.m_characterID);
			if (record == null || !record.IsValid() || record.GetOwner() != sender ||
				record.GetLong(ZDOVars.s_playerID) != id) continue;
			var prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
			float health = record.GetFloat(ZDOVars.s_health, 0f);
			if (!prefab || !prefab.TryGetComponent<Player>(out _) || !WorldRange.Finite(health) || health <= 0) return false;
			position = record.GetPosition();
			return WorldRange.Near(position.x, position.y, position.z, 100000f);
		}
		return false;
	}

	// Most requests need identity and position only. Name resolution scans the
	// player list and is reserved for the few operations that display an author.
	internal static bool PlayerFor(long sender, out long id, out Vector3 position) =>
		ResolvePlayer(sender, out id, out position, out _);

	// The host's tool comes from the local player. Remote tools come from the
	// character record whose owner, prefab, health, position and identity were checked.
	internal static bool ResolvePlayer(long sender, out long id, out Vector3 position, out ZDO character)
	{
		id = 0;
		position = default;
		character = null;
		var net = ZNet.instance;
		if (!Settings.Ready || !net || net.HaveStopped) return false;
		if (sender == ZNet.GetUID())
		{
			if (Settings.Dedicated || !Player.m_localPlayer || Player.m_localPlayer.IsDead() ||
				!(Player.m_localPlayer.GetHealth() > 0)) return false;
			position = Player.m_localPlayer.transform.position;
			id = Player.m_localPlayer.GetPlayerID();
			return id != 0 && WorldRange.Near(position.x, position.y, position.z, 100000f);
		}
		return ResolveCharacter(net.GetPeer(sender), sender, out id, out position, out character);
	}

	// Keep the character used for the identity check. Consumers can inspect equipment
	// and placement on this same record without a second ZDO lookup.
	internal static bool RemotePlayer(ZNetPeer peer, out long id, out Vector3 position, out ZDO character) =>
		RemoteCharacter(peer, out id, out position, out character, allowZero: false);

	// Only the rescue authority may resolve a character waiting at zero health.
	internal static bool RescueCharacter(ZNetPeer peer, out long id, out Vector3 position, out ZDO character) =>
		RemoteCharacter(peer, out id, out position, out character, allowZero: true);

	private static bool RemoteCharacter(ZNetPeer peer, out long id, out Vector3 position, out ZDO character, bool allowZero)
	{
		id = 0;
		position = default;
		character = null;
		var net = ZNet.instance;
		return Settings.Ready && net && net.IsServer() && !net.HaveStopped && peer != null &&
			peer.m_uid != ZNet.GetUID() && ReferenceEquals(net.GetPeer(peer.m_uid), peer) &&
			ResolveCharacter(peer, peer.m_uid, out id, out position, out character, allowZero);
	}

	private static bool ResolveCharacter(ZNetPeer peer, long sender, out long id, out Vector3 position, out ZDO result,
		bool allowZero = false)
	{
		id = 0;
		position = default;
		result = null;
		if (peer == null || peer.m_uid != sender || !peer.IsReady() || peer.m_rpc == null || !peer.m_rpc.IsConnected() ||
			peer.m_characterID.IsNone() || ZDOMan.instance == null || !ZNetScene.instance) return false;
		var character = ZDOMan.instance.GetZDO(peer.m_characterID);
		if (character == null || !character.IsValid() || character.GetOwner() != sender) return false;
		var prefab = ZNetScene.instance.GetPrefab(character.GetPrefab());
		if (!prefab || !prefab.TryGetComponent<Player>(out _)) return false;
		float health = character.GetFloat(ZDOVars.s_health, 1f);
		if (!WorldRange.Finite(health) || !(health > 0 || allowZero && health == 0)) return false;
		// A late or stale PlayerID message must not grant the permissions of
		// a different character. Some peers only populate the character ZDO.
		long actor = character.GetLong(ZDOVars.s_playerID);
		long reported = Access.PeerPlayer(peer);
		if (actor == 0 || reported != 0 && reported != actor) return false;
		position = character.GetPosition();
		if (!WorldRange.Near(position.x, position.y, position.z, 100000f)) return false;
		id = actor;
		result = character;
		return true;
	}

	internal static bool PlayerFor(long sender, out long id, out Vector3 position, out string author)
	{
		author = "";
		if (!PlayerFor(sender, out id, out position)) return false;
		if (sender == ZNet.GetUID())
		{
			author = UserInfo.GetLocalUser().UserId.ToString();
			return true;
		}
		var peer = ZNet.instance.GetPeer(sender);
		if (peer == null) return false;
		foreach (var info in ZNet.instance.GetPlayerList())
			if (info.m_characterID == peer.m_characterID) { author = info.m_userInfo.m_id.ToString(); break; }
		return true;
	}

	private static void RefreshWards(ZNetScene scene)
	{
		if (ReferenceEquals(wardScene, scene) && prefabCount == scene.m_prefabs.Count &&
			namedCount == scene.m_namedPrefabs.Count) return;
		Wards.Clear();
		radius = 0;
		foreach (var prefab in scene.m_prefabs)
			if (prefab && prefab.TryGetComponent(out PrivateArea ward))
				Remember(prefab.name.GetStableHashCode(), ward);
		// Runtime additions from other modules need not be present in m_prefabs.
		foreach (var entry in scene.m_namedPrefabs)
			if (entry.Value && entry.Value.TryGetComponent(out PrivateArea ward))
				Remember(entry.Key, ward);
		wardScene = scene;
		prefabCount = scene.m_prefabs.Count;
		namedCount = scene.m_namedPrefabs.Count;

		static void Remember(int hash, PrivateArea area)
		{
			Wards[hash] = area;
			radius = Mathf.Max(radius, area.m_radius);
		}
	}

	internal static bool CanChange(ZDO record, long playerId) => CanChange(record.GetPosition(), playerId);

	internal static bool CanChange(Vector3 point, long playerId, float padding = 0f, List<Vector3> footprint = null)
	{
		if (!ZNetScene.instance || ZDOMan.instance == null || !WorldRange.Near(point.x, point.y, point.z, 100000f) || !(padding >= 0f && padding <= 256f)) return false;
		RefreshWards(ZNetScene.instance);
		using var search = Search.Rent();
		return Check(search, point, playerId, padding, footprint);
	}

	private static bool Check(Search search, Vector3 point, long playerId, float padding, List<Vector3> footprint)
	{
		WorldSectors.Fill(ZoneSystem.GetZone(point), WorldSectors.Extent(radius + padding), search.Objects, search.Seen);
		return CheckWards(search.Objects, point, playerId, padding, footprint);
	}

	// One synchronous server scan. Share sector reads, never a permission decision.
	internal sealed class WardBatch
	{
		private readonly Dictionary<Vector2s, List<ZDO>> sectors = new();
		private readonly long user;

		internal WardBatch(long user)
		{
			this.user = user;
			RefreshWards(ZNetScene.instance);
		}

		internal bool Allows(Vector3 point)
		{
			if (user == 0 || !WorldRange.Near(point.x, point.y, point.z, 100000f)) return false;
			var sector = ZoneSystem.GetZone(point);
			if (!sectors.TryGetValue(sector, out var wards))
			{
				using var search = Search.Rent();
				WorldSectors.Fill(sector, WorldSectors.Extent(radius), search.Objects, search.Seen);
				sectors.Add(sector, wards = search.Objects.FindAll(z => Wards.ContainsKey(z.GetPrefab())));
			}
			return CheckWards(wards, point, user, 0, null);
		}
	}

	private static bool CheckWards(List<ZDO> objects, Vector3 point, long playerId, float padding, List<Vector3> footprint)
	{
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
