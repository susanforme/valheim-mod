using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// The common plugin ticks before any module. Only active modules install handlers.
// Gameplay messages, request sequencing and authority checks remain module-specific.
internal static class PeerSession
{
	private static readonly List<IPeerChannel> Channels = new();
	private static Dictionary<ZRpc, ZNetPeer> ready = new(), scanning = new();
	private static ZNet session;
	private static float nextScan;

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || net.HaveStopped)
		{
			if (!ReferenceEquals(session, null)) Reset();
			return;
		}
		if (!ReferenceEquals(net, session))
		{
			Reset();
			session = net;
		}
		if (Time.unscaledTime < nextScan) return;
		nextScan = Time.unscaledTime + .2f;
		bool server = net.IsServer();
		var host = server ? null : net.GetServerPeer();
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc != null && peer.IsReady() && rpc.IsConnected() &&
				(server || (peer.m_server && peer == host))) scanning[rpc] = peer;
		}

		foreach (var pair in ready)
			if (!scanning.TryGetValue(pair.Key, out var current) || !ReferenceEquals(current, pair.Value))
				foreach (var channel in Channels) channel.Remove(pair.Key);
		foreach (var pair in scanning)
			if (!ready.TryGetValue(pair.Key, out var previous) || !ReferenceEquals(previous, pair.Value))
				foreach (var channel in Channels) channel.Connect(pair.Key, server);
		(ready, scanning) = (scanning, ready);
		scanning.Clear();
		foreach (var channel in Channels)
			if (channel.BeginRetry()) Register(channel);
	}

	internal static bool Activate(IPeerChannel channel)
	{
		if (!session || !ReferenceEquals(session, ZNet.instance)) return false;
		Channels.Add(channel);
		Register(channel);
		return true;
	}

	private static void Register(IPeerChannel channel)
	{
		bool server = session.IsServer();
		foreach (var rpc in ready.Keys) channel.Connect(rpc, server);
	}

	internal static void Deactivate(IPeerChannel channel) => Channels.Remove(channel);

	internal static bool Current => session && !session.HaveStopped && ReferenceEquals(session, ZNet.instance);

	// Keep the live peer rather than a snapshot of m_characterID, which can
	// change between scans when a player respawns or switches characters.
	internal static ZNetPeer GetPeer(ZRpc rpc) =>
		Current && rpc != null && ready.TryGetValue(rpc, out var peer) &&
		peer.m_rpc == rpc && peer.IsReady() && rpc.IsConnected() &&
		(session.IsServer() || (peer.m_server && ReferenceEquals(peer, session.GetServerPeer()))) ? peer : null;

	// Authorize against the current transport, including handlers installed directly by
	// OnNewConnection before the next registration scan. Host actions stay explicit.
	internal static ZNetPeer GetClient(ZRpc rpc)
	{
		var net = ZNet.instance;
		if (rpc == null || !Serving(net)) return null;
		var peer = net.GetPeer(rpc);
		return Connected(peer) && ReferenceEquals(peer.m_rpc, rpc) ? peer : null;
	}

	// Only for the sender supplied by the router. Never take this id from a packet.
	internal static ZNetPeer GetClient(long sender)
	{
		var net = ZNet.instance;
		if (!Serving(net)) return null;
		var peer = net.GetPeer(sender);
		return Connected(peer) && peer.m_uid == sender ? peer : null;
	}

	private static bool Serving(ZNet net) => Settings.Ready && net && !net.HaveStopped && net.IsServer();
	private static bool Connected(ZNetPeer peer) => peer != null && peer.m_uid != ZNet.GetUID() &&
		peer.IsReady() && peer.m_rpc != null && peer.m_rpc.IsConnected();

	internal static bool IsAdmin(ZNetPeer peer)
	{
		if (peer == null || !ReferenceEquals(GetClient(peer.m_rpc), peer)) return false;
		var host = peer.m_rpc.GetSocket()?.GetHostName();
		return !string.IsNullOrEmpty(host) && ZNet.instance.IsAdmin(host);
	}

	internal static void Disconnect(ZRpc rpc)
	{
		if (rpc == null || !ready.Remove(rpc)) return;
		foreach (var channel in Channels) channel.Remove(rpc);
	}

	internal static void Reset()
	{
		foreach (var channel in Channels) channel.Reset();
		Channels.Clear();
		ready.Clear();
		scanning.Clear();
		session = null;
		nextScan = 0;
	}
}

internal interface IPeerChannel
{
	bool BeginRetry();
	void Connect(ZRpc rpc, bool server);
	void Remove(ZRpc rpc);
	void Reset();
}

// Do not expose partially registered handlers. If registration fails the affected
// peer remains untrusted on this channel until every binding succeeds together.
internal sealed class PeerChannel<T> : IPeerChannel where T : new()
{
	private readonly Dictionary<ZRpc, T> states = new();
	private readonly Action<ZRpc, bool> register;
	private readonly string name;
	private readonly Action<T> disconnected;
	private bool active;
	private float retryAt;

	internal PeerChannel(string name, Action<ZRpc, ZPackage> handler, Action<T> disconnected = null)
	{
		this.name = name;
		this.disconnected = disconnected;
		var receive = Guard(handler);
		register = (rpc, _) => rpc.Register<ZPackage>(name, receive);
	}

	internal PeerChannel(string request, Action<ZRpc, ZPackage> onRequest, string reply, Action<ZRpc, ZPackage> onReply,
		string serverExtra = null, Action<ZRpc, ZPackage> onServerExtra = null,
		string clientExtra = null, Action<ZRpc, ZPackage> onClientExtra = null)
	{
		name = request;
		var receive = Guard(onRequest);
		var respond = Guard(onReply);
		var extraRequest = Guard(onServerExtra);
		var extraReply = Guard(onClientExtra);
		register = (rpc, server) =>
		{
			rpc.Register<ZPackage>(server ? request : reply, server ? receive : respond);
			if ((server ? serverExtra : clientExtra) is string extra)
				rpc.Register<ZPackage>(extra, server ? extraRequest : extraReply);
		};
	}

	private Action<ZRpc, ZPackage> Guard(Action<ZRpc, ZPackage> handler) => handler == null ? null : (rpc, packet) =>
	{
		// The peer can lose readiness or be replaced before the next 200 ms scan.
		if (Settings.Ready && PeerSession.GetPeer(rpc) != null && states.ContainsKey(rpc))
			handler(rpc, packet);
	};

	internal void Activate()
	{
		if (!active) active = PeerSession.Activate(this);
	}

	internal void Clear()
	{
		if (active) PeerSession.Deactivate(this);
		Reset();
	}

	public void Reset()
	{
		states.Clear();
		active = false;
		retryAt = 0;
	}

	public bool BeginRetry()
	{
		if (retryAt <= 0 || Time.unscaledTime < retryAt) return false;
		retryAt = 0;
		return true;
	}

	public void Connect(ZRpc rpc, bool server)
	{
		if (states.ContainsKey(rpc)) return;
		try
		{
			register(rpc, server);
			states.Add(rpc, new T());
		}
		catch (Exception error)
		{
			if (retryAt == 0) retryAt = Time.unscaledTime + 1;
			AllInOnePlugin.Log.LogWarning(string.Format("Failed to register network channel {0}. Will retry. {1}", name, error.Message));
		}
	}

	public void Remove(ZRpc rpc)
	{
		if (!states.TryGetValue(rpc, out var state)) return;
		states.Remove(rpc);
		try { disconnected?.Invoke(state); }
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(string.Format("Could not fully clear state for disconnected channel {0}. {1}", name, error.Message));
		}
	}

	internal Dictionary<ZRpc, T> Entries => states;
	internal bool ContainsKey(ZRpc rpc) => states.ContainsKey(rpc);
	internal bool TryGetValue(ZRpc rpc, out T state) => states.TryGetValue(rpc, out state);
	internal T this[ZRpc rpc] { get => states[rpc]; set => states[rpc] = value; }
}
