using System;
using System.Collections.Generic;
using AllInOne;
using UnityEngine;

static void Require(bool value, string reason)
{
	if (!value) throw new Exception(reason);
}

// ZRpc identifies methods by a stable hash, even if they are registered by separate features.
var methods = new HashSet<int>();
foreach (var field in typeof(NetworkProtocol).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic))
{
	if (field.GetRawConstantValue() is not string name || !name.StartsWith("AllInOne.", StringComparison.Ordinal)) continue;
	int a = 5381, b = 5381;
	for (int i = 0; i < name.Length; i++)
	{
		if ((i & 1) == 0) a = unchecked(a * 33) ^ name[i];
		else b = unchecked(b * 33) ^ name[i];
	}
	Require(methods.Add(unchecked(a + b * 1566083941)), "RPC collision: " + name);
}

var server = ZNet.instance = new ZNet(true);
var first = new ZNetPeer();
var late = new ZNetPeer { Ready = false };
server.Peers.Add(first);
server.Peers.Add(late);
// Raw Blueprint handlers can run before the first channel scan. Authority must
// follow the current transport, even in the interval between scans.
Require(PeerSession.GetClient(first.m_rpc) == first && PeerSession.GetClient(first.m_uid) == first,
	"Server rejected a ready connection before registration scan.");
Require(PeerSession.GetClient(late.m_rpc) == null && !PeerSession.IsAdmin(null), "Missing or unready client authorized.");
Require(!PeerSession.IsAdmin(first), "Non-admin granted privileges.");
first.m_rpc.Host = "admin";
Require(PeerSession.IsAdmin(first), "New admin status was not observed.");
first.m_rpc.Connected = false;
Require(PeerSession.GetClient(first.m_uid) == null && !PeerSession.IsAdmin(first), "Disconnected admin retained permission.");
first.m_rpc.Connected = true;
first.m_uid = ZNet.GetUID();
Require(PeerSession.GetClient(first.m_rpc) == null && !PeerSession.IsAdmin(first), "Remote connection presented the host UID.");
first.m_uid = 2;
Settings.Ready = false;
Require(PeerSession.GetClient(first.m_rpc) == null && !PeerSession.IsAdmin(first), "Rules not ready.");
Settings.Ready = true;
server.Peers.Remove(first);
Require(!PeerSession.IsAdmin(first), "Former connection kept administrative rights.");
server.Peers.Insert(0, first);
first.m_rpc.Host = "user";
Require(!PeerSession.IsAdmin(first), "Admin revocation was cached.");
int received = 0;
var inventory = new PeerChannel<int>("inventory", Receive);
var machine = new PeerChannel<int>("machine", Receive);
void Receive(ZRpc sender, ZPackage packet) => received++;
first.m_rpc.FailNext = "machine";
PeerSession.Tick();
inventory.Activate();
machine.Activate();
Require(!machine.ContainsKey(first.m_rpc) && inventory.ContainsKey(first.m_rpc), "A failed registration blocked a working channel or was marked successful.");
Require(!inventory.ContainsKey(late.m_rpc), "Registered a peer before handshake completion.");
Require(PeerSession.GetPeer(first.m_rpc) == first && PeerSession.GetPeer(late.m_rpc) == null,
	"Wardrobe lookup included an unready connection.");
first.m_characterID = new ZDOID(1);
Require(PeerSession.GetPeer(first.m_rpc).m_characterID == new ZDOID(1), "Character assignment was not live.");
first.m_characterID = new ZDOID(2);
Require(PeerSession.GetPeer(first.m_rpc).m_characterID == new ZDOID(2), "Character switch left the old character cached.");
Require(AllInOnePlugin.Log.Warnings == 1, "Registration failure was silent.");
inventory[first.m_rpc] = 42;
Time.unscaledTime += 2f;
late.Ready = true;
PeerSession.Tick();
Require(machine.ContainsKey(first.m_rpc) && machine.ContainsKey(late.m_rpc) && inventory.ContainsKey(late.m_rpc), "Retry or late join failed.");
Require(inventory[first.m_rpc] == 42 && first.m_rpc.RegisterCount == 2, "Existing connection state reset during a retry.");
for (int i = 0; i < 100; i++)
{
	PeerSession.Tick();
	inventory.Activate();
	machine.Activate();
}
Require(server.Scans == 2 && first.m_rpc.RegisterCount == 2, "Repeated calls caused a rescan or duplicate registrations.");
var terrain = new PeerChannel<int>("request", Receive, "reply", Receive, "commit", Receive, "owner", Receive);
first.m_rpc.FailNext = "commit";
terrain.Activate();
first.m_rpc.Send("request");
Require(received == 0 && !terrain.ContainsKey(first.m_rpc) && !first.m_rpc.Has("reply"),
	"Unfinished server registration accepted a request or installed a client handler.");
Time.unscaledTime += 2f;
PeerSession.Tick();
Require(terrain.ContainsKey(first.m_rpc) && first.m_rpc.Has("commit"), "A partial registration was never retried.");
Settings.Ready = false;
first.m_rpc.Send("inventory");
Require(received == 0, "A gameplay command ran before the rules arrived.");
Settings.Ready = true;
first.m_rpc.Send("inventory");
Require(received == 1, "A host dispatched a remote command multiple times.");
first.Ready = false;
first.m_rpc.Send("inventory");
Require(received == 1, "An unready peer dispatched a command between scans.");
first.Ready = true;
var failedCleanup = new PeerChannel<int>("faulty", Receive, _ => throw new InvalidOperationException());
var nextCleanup = new PeerChannel<int>("remaining", Receive);
failedCleanup.Activate();
nextCleanup.Activate();
int warnings = AllInOnePlugin.Log.Warnings;
PeerSession.Disconnect(first.m_rpc);
Require(PeerSession.GetPeer(first.m_rpc) == null, "Character lookup succeeded after disconnect.");
Require(!nextCleanup.ContainsKey(first.m_rpc) && AllInOnePlugin.Log.Warnings == warnings + 1,
	"A faulty disconnect handler prevented cleanup of other channels or failed silently.");
server.Peers.Remove(first);
first.m_rpc.Send("inventory");
Require(!inventory.ContainsKey(first.m_rpc) && received == 1, "A disconnected peer could still operate.");
var rejoined = new ZNetPeer();
server.Peers.Add(rejoined);
Time.unscaledTime += .3f;
PeerSession.Tick();
Require(inventory[rejoined.m_rpc] == 0, "Reconnected client retained a prior session's sequence.");
Require(PeerSession.GetPeer(rejoined.m_rpc) == rejoined, "Reconnected peer retained a stale character.");
server.Peers.Remove(late);
Time.unscaledTime += .3f;
PeerSession.Tick();
Require(!machine.ContainsKey(late.m_rpc), "A missed disconnect hook left a peer registered.");
var client = ZNet.instance = new ZNet(false);
var host = new ZNetPeer { m_server = true };
var other = new ZNetPeer();
client.Peers.Add(host);
client.Peers.Add(other);
Require(PeerSession.GetPeer(rejoined.m_rpc) == null, "Character lookup accepted the previous world.");
rejoined.m_rpc.Send("inventory");
Require(received == 1, "Previous session callback accepted during world switch.");
PeerSession.Tick();
inventory.Activate();
terrain.Activate();
Require(inventory.ContainsKey(host.m_rpc) && !inventory.ContainsKey(other.m_rpc) && !inventory.ContainsKey(rejoined.m_rpc), "Client accepted non-server RPCs or stale peers.");
Require(host.m_rpc.Has("reply") && host.m_rpc.Has("owner") && !host.m_rpc.Has("request"),
	"Client installed the wrong set of handlers.");
Require(PeerSession.GetClient(host.m_rpc) == null && !PeerSession.IsAdmin(host), "Client executed server authority checks.");
var replacement = new ZNetPeer { m_server = true };
client.Peers.Insert(0, replacement);
host.m_rpc.Send("reply");
Require(received == 1 && PeerSession.GetPeer(host.m_rpc) == null,
	"An old server could issue replies before the next registration scan.");
client.Peers.Remove(replacement);
host.m_rpc.Send("reply");
Require(received == 2, "Current server could not respond.");
Require(!machine.ContainsKey(host.m_rpc), "Inactive channel was reactivated after reset.");
machine.Activate();
Require(machine.ContainsKey(host.m_rpc), "Channel activated late could not register.");
host.m_rpc.Connected = false;
Require(PeerSession.GetPeer(host.m_rpc) == null, "Character lookup retained a transport that is no longer connected.");
Time.unscaledTime += .3f;
PeerSession.Tick();
Require(!machine.ContainsKey(host.m_rpc), "Closed transport was not pruned.");
client.HaveStopped = true;
PeerSession.Tick();
PeerSession.Reset();
Require(!inventory.ContainsKey(host.m_rpc), "Stopped session leaked state.");
var load = ZNet.instance = new ZNet(true);
for (int i = 0; i < 10; ++i) load.Peers.Add(new ZNetPeer());
PeerSession.Tick();
var channels = new PeerChannel<int>[19];
for (int i = 0; i < channels.Length; ++i)
{
	channels[i] = new PeerChannel<int>("channel" + i, Receive);
	channels[i].Activate();
}
int scans = load.Scans;
long allocated = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++)
{
	Time.unscaledTime += .25f;
	PeerSession.Tick();
	foreach (var channel in channels) channel.Activate();
	foreach (var pair in channels[0].Entries)
		Require(PeerSession.GetPeer(pair.Key)?.m_rpc == pair.Key, "Wardrobe lookup lost a connection.");
}
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
Require(load.Scans - scans == 1000, "Registration scans scale with channel count.");
Require(load.LinearLookups == 0, "Wardrobe triggered a linear peer search for each character.");
foreach (var peer in load.Peers)
	Require(peer.m_rpc.RegisterCount == channels.Length, "Stable channels were registered repeatedly.");
Console.WriteLine($"Offline, 19 channels and 10 peers: {load.Scans - scans} scans in 1000 polling rounds, {allocated} B allocated in the loop.");
PeerSession.Reset();
Console.WriteLine("Peer session tests passed.");
VehicleTests.Run();
PortalTests.Run();
DomainTests.Run();
ShipyardTests.Run();
RowingSpeedTests.Run();
PositionTests.Run();
LatencyTests.Run();

internal sealed partial class ZNet(bool server)
{
	internal static ZNet instance;
	internal readonly List<ZNetPeer> Peers = new();
	internal List<ZNetPeer> m_peers => Peers;
	internal bool m_publicReferencePosition => true;
	internal ZDOID m_characterID => new(1);
	internal Vector3 GetReferencePosition() => default;
	internal int Scans;
	internal int LinearLookups;
	internal bool HaveStopped;
	internal bool IsServer() => server;
	internal ZNetPeer GetServerPeer() => Peers.Find(p => p.m_server);
	internal ZNetPeer GetPeer(ZRpc rpc) { LinearLookups++; return Peers.Find(p => p.m_rpc == rpc); }
	internal ZNetPeer GetPeer(long id) => Peers.Find(p => p.m_uid == id);
	internal bool IsAdmin(string host) => host == "admin";
	internal static long GetUID() => 1;
	internal List<ZNetPeer> GetPeers() { ++Scans; return Peers; }
	public static implicit operator bool(ZNet net) => net != null;
}

internal sealed class ZNetPeer
{
	internal readonly ZRpc m_rpc = new();
	internal object m_socket;
	internal long m_uid = 2;
	internal ZDOID m_characterID;
	internal bool Ready = true, m_server, m_publicRefPos;
	internal bool IsReady() => Ready;
}

internal sealed class ZRpc
{
	private readonly Dictionary<string, Delegate> handlers = new();
	internal bool Connected = true;
	internal int RegisterCount;
	internal string FailNext;
	internal string Host = "user";
	internal ZRpc GetSocket() => this;
	internal string GetHostName() => Host;
	internal bool IsConnected() => Connected;
	internal bool Has(string name) => handlers.ContainsKey(name);
	internal void Register<T>(string name, Action<ZRpc, T> handler)
	{
		if (name == FailNext) { FailNext = null; throw new InvalidOperationException(); }
		handlers[name] = handler;
		RegisterCount++;
	}
	internal void Send(string name, ZPackage packet = null) => ((Action<ZRpc, ZPackage>)handlers[name])(this, packet ?? new ZPackage());
	internal int Sent;
	internal ZPackage Last;
	internal void Invoke(string name, ZPackage packet) { Sent++; packet.SetPos(0); Last = packet; }
}

internal static class AllInOnePlugin
{
	internal static class Log
	{
		internal static int Warnings;
		internal static void LogWarning(string message) => ++Warnings;
		internal static void LogDebug(object diagnostic) { }
	}
}

internal static class Loc { internal static string T(string key, params object[] args) => key == "hud.ping" ? args[0].ToString() : key; }
internal static class Settings { internal static bool Ready = true, Dedicated; }
namespace UnityEngine { internal static class Time { internal static float unscaledTime; } }
