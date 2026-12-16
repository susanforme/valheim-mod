using System;
using System.Collections.Generic;
using AllInOne;
using UnityEngine;

namespace TeleportCreatures;

// Reserve at departure, while the server still knows the origin. The approved
// owner performs collision checks at the destination (often unloaded on a server).
internal static class TransportAuthority
{
	private const int MaxBatch = 128;
	private static ZRoutedRpc router;
	private static readonly PendingRequests<ZDOID, (long User, float Until)> Reservations = new(
		static (_, lease, now) => lease.Until < now);
	private static readonly Dictionary<int, HashSet<ZDOID>> Requests = new();
	private static readonly HashSet<ZDOID> Granted = new();
	private static readonly RequestSequence Departures = new();
	private static float deadline, nextSweep;
	private static Player waiting;

	internal static void Reset()
	{
		Requests.Clear();
		Granted.Clear();
		waiting = null;
	}

	internal static void Tick()
	{
		if (router != ZRoutedRpc.instance)
		{
			Reset();
			Reservations.Entries.Clear();
			router = ZRoutedRpc.instance;
			if (router != null)
			{
				router.Register<ZPackage>(NetworkProtocol.TransportRequest, ReceiveRequest);
				router.Register<ZPackage>(NetworkProtocol.TransportReply, ReceiveReply);
			}
		}
		if (Reservations.Entries.Count != 0 && Time.unscaledTime >= nextSweep)
		{
			nextSweep = Time.unscaledTime + 5;
			Reservations.Sweep(Time.unscaledTime);
		}
		if (waiting != null && (Requests.Count == 0 || Time.unscaledTime > deadline))
		{
			var player = waiting;
			waiting = null;
			if (player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting() || !TransportModule.IsEnabled)
			{
				Reset();
				AllyTransport.CancelPendingTransports();
				return;
			}
			PlayerCreatureArrivalPatch.Finish(player);
		}
	}

	internal static void Request(IReadOnlyList<AllyTransport.PendingCreature> list, TransportTransitionKind kind, PortalContext source, bool mount)
	{
		if (ZNet.instance == null || !TransportModule.IsEnabled || AllInOne.Settings.Dedicated) return;
		if (ZNet.instance.IsServer())
		{
			var local = Player.m_localPlayer;
			if (!local || local.IsDead() || ZDOMan.instance == null || ZNetScene.instance == null) return;
			var player = ZDOMan.instance.GetZDO(local.GetZDOID());
			long sender = ZNet.GetUID();
			if (!TryContext(player, sender, kind, source?.Source ?? ZDOID.None, mount, out var context)) return;
			foreach (var creature in list)
				if (Check(player, creature.Id, kind, context, mount, creature.IsEnemy) &&
					Reserve(creature.Id, sender)) Grant(creature.Id);
			return;
		}
		if (router == null) return;
		deadline = Time.unscaledTime + 8f;
		for (int start = 0; start < list.Count; start += MaxBatch)
		{
			int count = Math.Min(MaxBatch, list.Count - start);
			var packet = NetworkProtocol.CreatePacket();
			if (!Departures.TryIssue(out int serial)) return;
			packet.Write(serial);
			packet.Write((int)kind);
			packet.Write(source?.Source ?? ZDOID.None);
			packet.Write(mount);
			packet.Write(count);
			var requested = new HashSet<ZDOID>();
			for (int i = 0; i < count; ++i)
			{
				var creature = list[start+i];
				packet.Write(creature.Id);
				packet.Write(creature.IsEnemy);
				requested.Add(creature.Id);
			}
			Requests[serial] = requested;
			router.InvokeRoutedRPC(NetworkProtocol.TransportRequest, packet);
		}
	}

	internal static bool WaitForServer(Player player)
	{
		if (Requests.Count == 0 || Time.unscaledTime > deadline) return false;
		waiting = player;
		return true;
	}

	// Acquire an instance only on approval, while its origin zone is still loaded.
	// Never reclaim at arrival if another peer took over during loading.
	private static void Grant(ZDOID id)
	{
		var view = ZNetScene.instance?.FindInstance(id)?.GetComponent<ZNetView>();
		if (view && view.IsValid() && !view.IsOwner()) view.ClaimOwnership();
		Granted.Add(id);
	}

	internal static bool Consume(ZDOID creature) => Granted.Remove(creature);

	private static bool Reserve(ZDOID id, long sender)
	{
		if (Reservations.Entries.TryGetValue(id, out var prior) && prior.User != sender && Time.unscaledTime < prior.Until) return false;
		Reservations.Entries[id] = (sender, Time.unscaledTime + 15f);
		return true;
	}

	private static bool TryContext(ZDO player, long sender, TransportTransitionKind kind, ZDOID source,
		bool mount, out PortalContext context)
	{
		context = null;
		if (player == null || !player.IsValid() || player.GetOwner() != sender ||
			!(player.GetFloat(ZDOVars.s_health, 1f) > 0)) return false;
		if (kind != TransportTransitionKind.Portal) return true;
		if (source.IsNone())
		{
			// Mounts have no portal context and are validated by their current rider in Check.
			if (mount) return true;
			if (!TransportModule.DirectTravelAllowed) return false;
			context = new PortalContext("AllInOne", "");
			return true;
		}
		var origin = ZDOMan.instance.GetZDO(source);
		var portal = PortalMapNetwork.Prefab(origin);
		if (portal == null || !(Vector3.Distance(origin.GetPosition(), player.GetPosition()) <=
			PortalMapPolicy.SourceRange(portal.m_activationRange))) return false;
		context = new PortalContext(portal.name, origin.GetString(ZDOVars.s_tag));
		return true;
	}

	private static void ReceiveRequest(long sender, ZPackage packet)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || !TransportModule.IsEnabled ||
			ZDOMan.instance == null || ZNetScene.instance == null || packet == null || packet.Size() > 2048) return;
		var peer = PeerSession.GetClient(sender);
		if (!WorldAccess.RemotePlayer(peer, out _, out _, out var player)) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			var kind = (TransportTransitionKind)packet.ReadInt();
			if (!Enum.IsDefined(typeof(TransportTransitionKind), kind)) return;
			var source = packet.ReadZDOID();
			bool mount = packet.ReadBool();
			int count = packet.ReadInt();
			if (token <= 0 || count < 1 || count > MaxBatch || (mount && count != 1)) return;
			if (!TryContext(player, sender, kind, source, mount, out var context)) return;
			var requested = new Dictionary<ZDOID, bool>(count);
			for (int i = 0; i < count; i++)
			{
				var id = packet.ReadZDOID();
				if (id.IsNone() || requested.ContainsKey(id)) return;
				requested.Add(id, packet.ReadBool());
			}
			if (packet.GetPos() != packet.Size()) return;
			var allowed = new List<ZDOID>(count);
			foreach (var item in requested)
				if (Check(player, item.Key, kind, context, mount, item.Value) && Reserve(item.Key, sender))
					allowed.Add(item.Key);
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(token);
			reply.Write(allowed.Count);
			foreach (var id in allowed) reply.Write(id);
			router.InvokeRoutedRPC(sender, NetworkProtocol.TransportReply, reply);
		}
		catch (Exception error) { TransportModule.Diagnostics?.Write("Rejected creature request: " + error.Message); }
	}

	private static bool Check(ZDO player, ZDOID id, TransportTransitionKind kind, PortalContext context, bool mount, bool enemy)
	{
		var entity = ZDOMan.instance.GetZDO(id);
		if (entity == null || !entity.IsValid() || entity.GetBool(ZDOVars.s_tamed) == enemy || entity.GetFloat(ZDOVars.s_health, 1f) <= 0) return false;
		var prefab = ZNetScene.instance.GetPrefab(entity.GetPrefab());
		if (!prefab || !prefab.GetComponent<Character>() || prefab.GetComponent<Player>()) return false;
		var delta = entity.GetPosition() - player.GetPosition();
		var policy = TransportModule.ServerLimits;
		long rider = entity.GetLong(ZDOVars.s_user);
		bool basements = TransportModule.BasementsInstalled;
		if (mount)
			return !enemy && rider != 0 && rider == player.GetLong(ZDOVars.s_playerID) &&
				delta.sqrMagnitude <= 100f && policy.IsMountTransportAllowed(prefab.name, kind, basements);
		if (rider != 0) return false;
		var rules = policy.ServerPolicy;
		float radius = enemy ? rules.Enemies.MaximumSearchRadius : rules.Allies.MaximumSearchRadius;
		float height = enemy ? rules.Enemies.MaximumSearchHeightRadius : rules.Allies.MaximumSearchHeightRadius;
		if (!(Mathf.Abs(delta.y) <= height && delta.x * delta.x + delta.z * delta.z <= radius * radius)) return false;
		if (enemy)
			return prefab.GetComponent<MonsterAI>() && entity.GetBool(ZDOVars.s_alert) &&
				policy.ShouldScanEnemiesFor(kind, basements) && policy.IsEnemyAllowed(prefab.name, context);
		string follow = entity.GetString(ZDOVars.s_follow);
		return (string.IsNullOrEmpty(follow) || follow == player.GetString(ZDOVars.s_playerName)) &&
			policy.IsTransitionEnabled(kind, basements) && policy.IsAllowed(prefab.name, true, false, false, context);
	}

	private static void ReceiveReply(long sender, ZPackage packet)
	{
		if (!TransportModule.IsEnabled || ZNet.instance == null || ZNet.instance.IsServer() || ZNet.instance.GetPeer(sender)?.m_server != true ||
			packet == null || packet.Size() > 2048 || Time.unscaledTime > deadline) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			if (!Requests.TryGetValue(token, out var requested)) return;
			int count = packet.ReadInt();
			if (count < 0 || count > requested.Count) return;
			// Parse the entire approval before claiming any ownership or consuming the request.
			var approved = new HashSet<ZDOID>();
			for (int i = 0; i < count; ++i)
			{
				var id = packet.ReadZDOID();
				if (!requested.Contains(id) || !approved.Add(id)) return;
			}
			if (packet.GetPos() != packet.Size()) return;
			Requests.Remove(token);
			foreach (var id in approved) Grant(id);
		}
		catch (Exception error) { TransportModule.Diagnostics?.Write("Invalid creature approval: " + error.Message); }
	}
}
