using TeleportCreatures;
using UnityEngine;
using AllInOne;

static class CreatureAuthorityTests
{
	internal static void Run()
	{
		TransportAuthority.Tick();
		var pet = new ZDOID(2);
		AllyTransport.PendingCreature[] party = [new(pet, false)];
		void Attempt(bool expected)
		{
			TransportAuthority.Request(party, TransportTransitionKind.Portal, null, false);
			if (TransportAuthority.Consume(pet) != expected)
				throw new Exception("Host did not enforce server creature policy.");
		}
		TransportModule.Allowed = false;
		Attempt(false);
		TransportModule.Allowed = true;
		Attempt(true);
		ZNet.instance.Server = false;
		TransportAuthority.Request(party, TransportTransitionKind.Portal, null, false);
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(ZRoutedRpc.instance.Token);
		reply.Write(1);
		reply.Write(pet);
		reply.Write(77); // invalid trailing bytes must not grant ownership
		ZRoutedRpc.instance.Receive(2, reply);
		if (TransportAuthority.Consume(pet)) throw new Exception("Malformed creature reply granted ownership.");
		var valid = NetworkProtocol.CreatePacket();
		valid.Write(ZRoutedRpc.instance.Token);
		valid.Write(1);
		valid.Write(pet);
		ZRoutedRpc.instance.Receive(2, valid);
		if (!TransportAuthority.Consume(pet) || TransportAuthority.Consume(pet))
			throw new Exception("Valid approval must be consumed once.");
		Console.WriteLine("Creature authority checks passed.");
	}
}

readonly record struct ZDOID(int Value)
{
	internal static ZDOID None => default;
	internal bool IsNone() => Value == 0;
}
class Entity
{
	public static implicit operator bool(Entity e) => e != null;
	public string name => "Boar";
	public float m_activationRange => 3;
	public T GetComponent<T>() where T : class => new Character() as T;
}
class Character : Entity;
class MonsterAI : Entity;
class ZNetView : Entity
{
	public bool IsValid() => true;
	public bool IsOwner() => true;
	public void ClaimOwnership() { }
}
class ZNetScene
{
	public static readonly ZNetScene instance = new();
	public Entity GetPrefab(int id) => new();
	public Entity FindInstance(ZDOID id) => null;
}
class ZNet
{
	internal static readonly ZNet instance = new();
	public bool Server = true;
	public bool IsServer() => Server;
	public static long GetUID() => 1;
	public ZNetPeer GetPeer(long id) => new();
}
class ZNetPeer
{
	public bool m_server => true;
	public bool IsReady() => true;
	public ZDOID m_characterID => new(1);
}
// The actor and connection checks are covered by AccessTests and SessionTests.
static class PeerSession
{
	public static ZNetPeer GetClient(long sender) => ZNet.instance.GetPeer(sender);
}
static class WorldAccess
{
	public static bool RemotePlayer(ZNetPeer peer, out long id, out Vector3 position, out ZDO player)
	{
		id = 1;
		position = default;
		player = ZDOMan.instance.GetZDO(peer.m_characterID);
		return peer.IsReady();
	}
}
class ZDOMan
{
	public static readonly ZDOMan instance = new();
	public ZDO GetZDO(ZDOID id) => new();
}
class ZDO
{
	public ZDOID m_uid = new(1);
	public int Revision, Reads;
	public int DataRevision { get { Reads++; return Revision; } }
	public bool IsValid() => true;
	public long GetOwner() => 1;
	public int GetPrefab() => 1;
	public Vector3 GetPosition() => default;
	public float GetFloat(int k, float d) => d;
	public string GetString(int k) => "";
	public bool GetBool(int k) => true;
	public long GetLong(int k) => 0;
}
static class ZDOVars
{
	public const int s_tamed=1,s_health=2,s_user=3,s_playerID=4,s_follow=5,s_playerName=6,s_alert=7,s_tag=8;
}
class ZPackage
{
	private readonly List<object> parts = new();
	private int i;
	public int GetPos() => i * 4;
	public int Size() => parts.Count * 4;
	public void Write(object obj) => parts.Add(obj);
	public int ReadInt() => (int)parts[i++];
	public ZDOID ReadZDOID() => (ZDOID)parts[i++];
	public bool ReadBool() => (bool)parts[i++];
}
class ZRoutedRpc
{
	public static readonly ZRoutedRpc instance = new();
	public Action<long,ZPackage> Receive;
	public int Token;
	public void Register<T>(string name, Action<long,T> handler)
	{
		if (name == NetworkProtocol.TransportReply) Receive = handler as Action<long,ZPackage>;
	}
	public void InvokeRoutedRPC(string key, ZPackage pkg) { pkg.ReadInt(); Token = pkg.ReadInt(); }
	public void InvokeRoutedRPC(long user, string key, ZPackage pkg) { }
}
enum TransportTransitionKind { Portal }
class PortalContext
{
	public PortalContext(string name, string tag) { }
	public ZDOID Source { get; set; }
}
static class PortalMapPolicy { public static float SourceRange(float range) => range; }
namespace AllInOne { static class Settings { public static bool Dedicated => false; } }
static class PortalMapNetwork { public static Entity Prefab(ZDO record) => new(); }
static class AllyTransport
{
	internal record PendingCreature(ZDOID Id, bool IsEnemy);
	internal static void CancelPendingTransports() { }
}
static class PlayerCreatureArrivalPatch { public static void Finish(Player player) { } }
static class TransportModule
{
	public static bool IsEnabled => true;
	public static bool DirectTravelAllowed => true;
	public static bool BasementsInstalled => false;
	public static bool Allowed;
	public static readonly Rules ServerLimits = new();
	public static TextWriter Diagnostics => null;
}
class Rules
{
	public Rules ServerPolicy => this;
	public Rules Enemies => this;
	public Rules Allies => this;
	public float MaximumSearchRadius => 4;
	public float MaximumSearchHeightRadius => 4;
	public bool IsMountTransportAllowed(params object[] args) => TransportModule.Allowed;
	public bool ShouldScanEnemiesFor(params object[] args) => false;
	public bool IsEnemyAllowed(params object[] args) => false;
	public bool IsTransitionEnabled(params object[] args) => TransportModule.Allowed;
	public bool IsAllowed(params object[] args) => TransportModule.Allowed;
}
