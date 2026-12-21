using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using UnityEngine;

// Run production delta encoding, order parsing, staged debits and credit
// settlement against in-memory world records. A lease completes on demand,
// so tests can change the second box after validation and before commit.
namespace AllInOne
{
	internal static partial class CraftFromContainers
	{
		private static readonly ZNet session = ZNet.instance;
		internal static bool Enabled => true;
		internal static bool AllowContainerType(Container box) => true;
		private static void OnReply(ZRpc rpc, ZPackage packet) => throw new Exception("Unexpected loopback");
		private static bool reserve;
		private static int GetPullAmount(Inventory inventory, string name, int amount, int quality, bool building)
		{
			int count = inventory.m_inventory.Sum(item => item.m_stack);
			return Math.Min(amount, MaterialBudget.Available(count, count, reserve));
		}

		internal static void CheckAuthority(Action<bool, string> require)
		{
			var a = new ZDO(1, -19, 1);
			var b = new ZDO(2, 19, 100);
			var c = new ZDO(3, 49, 5) { Owner = false };
			LogisticsWorld.Records.AddRange([a,b,c]);
			int Scan(int x)
			{
				WorldAccess.Point = new(x, 0, 0);
				Time.unscaledTime += 1;
				BaseStock.Demand();
				BaseStock.Tick();
				return BaseStock.Read().Sum(box => box.Items.m_inventory.Sum(i => i.m_stack));
			}
			for (int i = 0; i < 20; i++) require(Scan(i % 2 == 0 ? -18 : 18) == 101, "Same-base counts depended on player position");
			require(LogisticsWorld.Decoded == 2, "Unchanged boxes were deserialized again");
			var original = BaseStock.Find(b.m_uid);
			b.Count = 99;
			require(Scan(-18) == 100 && !original && LogisticsWorld.Decoded == 3, "Single-box delta was stale");
			b.Allowed = false;
			BaseStock.Invalidate();
			require(Scan(-18) == 1, "Lost access retained stock");
			b.Allowed = BaseDetection.Bridge = true;
			BaseStock.Invalidate();
			require(Scan(48) == 105 && Scan(-18) == 105, "Overlapping benches split the base");
			c.Owner = true;
			++c.OwnerRevision;
			require(BaseStock.ServerClaimed(null, c, 1) && !BaseStock.ServerClaimed(null, c, 0), "Wrong generation for batch after server claim");
			++c.OwnerRevision;
			require(!BaseStock.ServerClaimed(null, c, 1), "Accepted stale generation after handoff");
			require(Scan(51) == 0 && !BaseStock.Inside, "Outside base still had access");
			BaseDetection.Bridge = false;
			Scan(-18);

			var first = new ZRpc(1);
			var second = new ZRpc(2);
			Channel.Entries.Add(first, new());
			Channel.Entries.Add(second, new());
			(MaterialCredit credit, ZPackage packet) Request(ZRpc rpc, int serial, params (ZDO box, int count)[] wants)
			{
				var credit = new MaterialCredit(new Player(rpc.User));
				foreach (var want in wants)
					require(credit.Add(BaseStock.Find(want.box.m_uid), "DeerHide", 1, want.count), "Missing quoted stock");
				var packet = NetworkProtocol.CreatePacket();
				packet.Write(serial);
				packet.Write(7);
				packet.Write(1);
				packet.Write(1);
				packet.Write(false);
				require(credit.Write(packet), "Failed to write intent");
				return (credit,packet);
			}
			var (winner, request) = Request(first, 1, (a,1));
			OnIntent(first, request);
			OnIntent(second, Request(second, 1, (a,1)).packet);
			require(second.Results.SequenceEqual([false]) && first.Results.Count == 0, "Two simultaneous leases");
			LogisticsAuthority.Complete();
			request.SetPos(0);
			OnIntent(first, request);
			require(a.Count == 0 && first.Results.SequenceEqual([true]), "First request or replay handled incorrectly");
			winner.Reply(true);
			winner.Spend("DeerHide", 1, 1);
			winner.Close();
			require(ChestTransfers.Returned == 0 && ChestTransfers.Settled == 1, "Spent material delivered twice");
			var previousToken = a.GetString(SaveKeys.ChestReceipts);
			Time.unscaledTime++;
			OnIntent(second, Request(second, 2, (a,1)).packet);
			LogisticsAuthority.Complete();
			require(!second.Results.Last() && a.Count == 0, "Stale request got the same item");
			a.Count = 3;
			Scan(-18);
			OnIntent(first, Request(first, 2, (a,2), (b,2)).packet);
			b.Count = 98;
			LogisticsAuthority.Complete();
			require(!first.Results.Last() && a.Count == 3 && b.Count == 98, "Partial debit survived a stale second slot");
			Scan(-18);
			OnIntent(first, Request(first, 3, (a,2), (b,2)).packet);
			b.Allowed = false;
			LogisticsAuthority.Complete();
			require(!first.Results.Last() && a.Count == 3 && b.Count == 98, "Permission was not rechecked");
			b.Allowed = true;
			Time.unscaledTime++;
			OnIntent(first, Request(second, 4, (a,2)).packet);
			require(first.Results.Count == 4 && !first.Results.Last(), "Wrong peer token allowed");
			Time.unscaledTime++;
			reserve = true;
			OnIntent(first, Request(first, 5, (a,3)).packet);
			LogisticsAuthority.Complete();
			require(!first.Results.Last() && a.Count == 3, "Server reserve ignored");
			Time.unscaledTime++;
			BaseStock.Tick();
			var (partial, order) = Request(first, 6, (a,2), (b,2));
			OnIntent(first, order);
			LogisticsAuthority.Complete();
			require(first.Results.Last() && a.Count == 1 && b.Count == 96, "Valid cross-box debit failed");
			require(previousToken.Length == 48 && a.GetString(SaveKeys.ChestReceipts).StartsWith(previousToken), "Prior player receipt overwritten");
			partial.Reply(true);
			RecordPlantDebit(partial);
			Time.unscaledTime += .016f;
			BaseStock.Tick();
			require(PlantStockPending(), "A second planting request could hit the server rate limit");
			Time.unscaledTime += .017f;
			BaseStock.Tick();
			require(PlantStockPending(), "A 33 ms planting batch reused the pre-debit stack");
			Time.unscaledTime += .033f;
			BaseStock.Tick();
			require(!PlantStockPending() && BaseStock.Find(b.m_uid).Items.m_inventory.Single().m_stack == 96,
				"Planting did not resume with the confirmed stock delta");
			partial.Spend("DeerHide", 1, 1);
			partial.Close();
			partial.Close();
			require(ChestTransfers.Returned == 3 && ChestTransfers.Settled == 3, "Canceled order lost or duplicated leftovers");
			var (unknown, _) = Request(first, 7, (b,1));
			unknown.Close();
			require(ChestTransfers.Unresolved == 1 && ChestTransfers.Returned == 3, "Missing reply was treated as a grant");
			Time.unscaledTime += 19;
			require(!BaseStock.Ready && !BaseStock.Read().Any(), "Expired stock remained usable");
			BaseStock.Reset();
			require(!BaseStock.Ready && !BaseStock.Inside, "Session leaked");
			Console.WriteLine("Server base stock 20 A/B scans, delta reuse, rights, contention, replay, atomic debit, cancellation and expiry passed.");

			// Simulate both ends of the stock RPC, interleaving their ticks.
			// A response is deliberately larger than two transport chunks.
			Array.Resize(ref b.Data, 102400);
			var remote = ZNet.instance.Remote.m_rpc;
			void ClientTick()
			{
				ZNet.instance.Server = Settings.Dedicated = false;
				BaseStock.Demand();
				BaseStock.Tick();
				require(remote.Packets.Count == 1, "Missing inventory request");
			}
			void ServerTick()
			{
				ZNet.instance.Server = Settings.Dedicated = true;
				ZRpc.Stock(remote, remote.Packets.Dequeue());
				BaseStock.Tick();
			}
			void Deliver()
			{
				ZNet.instance.Server = Settings.Dedicated = false;
				ZRpc.Stock(remote, remote.Packets.Dequeue());
			}
			ClientTick();
			ServerTick();
			require(remote.Packets.Count == 3, "Inventory did not split at transport limit");
			Deliver();
			Deliver();
			require(!BaseStock.Ready, "Partial inventory was published");
			Deliver();
			require(BaseStock.Ready && BaseStock.Find(b.m_uid).Items.m_inventory.Single().m_stack == 96, "Remote inventory mismatch");
			void Flush(float elapsed = .1f)
			{
				Time.unscaledTime += elapsed;
				ZNet.instance.Server = Settings.Dedicated = true;
				BaseStock.Tick();
			}
			// A joining player sends a material request just before the new
			// owner revision reaches their warehouse. The contents did not move.
			Channel.Entries.Add(remote, new());
			reserve = false;
			var delayed = Request(remote, 1, (a,1)).packet;
			int quoted = a.OwnerRevision;
			++a.OwnerRevision;
			require(BaseStock.WithdrawalOwner(remote, a, quoted, remote.User) &&
				!BaseStock.WithdrawalOwner(remote, a, quoted, first.User) &&
				!BaseStock.WithdrawalOwner(first, a, quoted, first.User), "Wrong viewer accepted before an owner push");
			Flush();
			OnIntent(remote, delayed);
			require(remote.Results.Count == 0, "Ownership-only push rejected the joiner's in-flight material order");
			LogisticsAuthority.Complete();
			delayed.SetPos(0);
			OnIntent(remote, delayed);
			require(remote.Results.SequenceEqual([true]) && a.Count == 0, "Handoff lost or duplicated the debit");
			require(!BaseStock.WithdrawalOwner(remote, a, quoted, remote.User), "Stale handoff accepted changed contents");
			Deliver();
			a.Count = 1;
			Flush();
			Deliver();
			require(!BaseStock.WithdrawalOwner(remote, a, quoted, remote.User), "Replenishment revived an old ownership quote");
			Console.WriteLine("Joiner withdrawal across owner changes, replay, stale inventory and viewer checks passed.");
			ZNet.instance.Server = Settings.Dedicated = true;
			foreach (var subscriber in new[] { ZRpc.Neighbor, ZRpc.Outside })
			{
				var subscribe = NetworkProtocol.CreatePacket();
				subscribe.Write(1);
				subscribe.Write(0);
				ZRpc.Stock(subscriber, subscribe);
			}
			Flush();
			require(ZRpc.Neighbor.Packets.Count == 3 && ZRpc.Outside.Packets.Count == 1, "Wrong initial coverage");
			ZRpc.Neighbor.Packets.Clear();
			ZRpc.Outside.Packets.Clear();
			int scans = LogisticsWorld.Scans;
			for (int i = 0; i < 50; ++i)
			{
				Flush();
				ZNet.instance.Server = Settings.Dedicated = false;
				_ = BaseStock.Read().Count();
				BaseStock.Tick();
			}
			require(remote.Packets.Count == 0 && LogisticsWorld.Scans == scans, "Idle reads caused polling");
			for (int i = 0; i < 1000; ++i) a.Count = i + 1;
			Flush();
			require(remote.Packets.Count == 1 && remote.Packets.Peek().Size() < 128 && ZRpc.Neighbor.Packets.Count == 1 &&
				ZRpc.Outside.Packets.Count == 0 && LogisticsWorld.Scans == scans, "Event was duplicated, misrouted or rescanned all boxes");
			var replay = new ZPackage(remote.Packets.Peek().GetArray());
			Deliver();
			int generation = BaseStock.Generation;
			ZRpc.Stock(remote,replay);
			require(BaseStock.Generation == generation && BaseStock.Find(a.m_uid).Items.m_inventory.Single().m_stack == 1000,
				"Missed last change or accepted duplicate packet");
			BaseStock.Mark(a.m_uid);
			Flush();
			require(remote.Packets.Count == 0, "Unchanged event sent a packet");
			ZRpc.Neighbor.Packets.Clear();
			a.DeniedUser = ZRpc.Neighbor.User;
			BaseStock.Invalidate();
			Flush();
			require(ZRpc.Neighbor.Packets.Count == 1 && ZRpc.Neighbor.Packets.Peek().Size() < 80 &&
				remote.Packets.Count == 0, "Access revocation did not target the affected viewer");
			ZRpc.Neighbor.Packets.Clear();
			LogisticsModule.Locked = a;
			a.Count = 10;
			Flush();
			require(remote.Packets.Count == 0, "In-flight partial transaction leaked");
			LogisticsModule.Locked = null;
			BaseStock.Mark(a.m_uid);
			Flush();
			Deliver();
			require(BaseStock.Find(a.m_uid).Items.m_inventory.Single().m_stack == 10, "Commit was not pushed");
			require(ZRpc.Neighbor.Packets.Count == 0, "Restricted user received new contents after losing access");
			a.Count = 9;
			Flush();
			remote.Packets.Clear(); // simulate one lost delta
			a.Count = 8;
			Flush();
			Deliver();
			require(!BaseStock.Ready, "Missed delta was silently applied");
			ClientTick();
			Time.unscaledTime += .3f;
			ServerTick();
			require(remote.Packets.Count == 3, "Gap did not request complete repair");
			Deliver(); Deliver(); Deliver();
			require(BaseStock.Find(a.m_uid).Items.m_inventory.Single().m_stack == 8, "Repair did not restore current data");
			a.Allowed = false;
			BaseStock.Invalidate();
			Flush();
			Deliver();
			require(!BaseStock.Find(a.m_uid) && BaseStock.Find(b.m_uid), "Unauthorized box survived remote delta");
			a.Allowed = true; // deliberately miss the permission event
			Time.unscaledTime += 12;
			ClientTick();
			ServerTick();
			Deliver();
			require(BaseStock.Find(a.m_uid), "Low-frequency reconciliation missed a permission change");
			LogisticsWorld.Records.Remove(a);
			BaseStock.Mark(a.m_uid);
			Flush();
			Deliver();
			require(!BaseStock.Find(a.m_uid), "Removed chest retained");
			WorldAccess.Point = new(75,0,0);
			Flush(.3f);
			Deliver();
			require(!BaseStock.Inside && !BaseStock.Read().Any(), "Leaving base did not revoke stock");
			WorldAccess.Point = new(-15,0,0);
			Flush(.3f);
			Deliver(); Deliver(); Deliver();
			require(BaseStock.Inside && BaseStock.Find(b.m_uid), "Re-entry did not restore stock without a heartbeat");
			ZRpc.Neighbor.Packets.Clear();
			b.Count = 123;
			Flush(33);
			require(ZRpc.Neighbor.Packets.Count == 0 && remote.Packets.Count == 0, "Expired subscription received stock");
			BaseStock.Reset();
			Console.WriteLine("Stock push: 1000 writes coalesced per subscriber, no steady polling, no cross-base leak, gap repair, expiry and revocation passed.");

			// More than 4 MiB of stock. No transport tick emits the whole
			// snapshot, no logical page publishes an incomplete inventory.
			LogisticsWorld.Records.Clear();
			for (int i = 0; i < 256; i++)
			{
				var chest = new ZDO(100 + i, i % 15, i + 1);
				Array.Resize(ref chest.Data, 17000);
				LogisticsWorld.Records.Add(chest);
			}
			BaseStock.Reset();
			ClientTick();
			ServerTick();
			int pages = 0;
			while (!BaseStock.Ready)
			{
				int sent = remote.Packets.Count;
				require(sent is > 0 and <= 3 && ++pages <= 64, "Unbounded stock send or stalled transfer");
				int before = LogisticsWorld.Decoded;
				for (int i = 0; i < sent; i++) Deliver();
				require(LogisticsWorld.Decoded - before is > 0 and <= 8, "Inventory decoding did not yield");
				if (BaseStock.Ready) break;
				require(!BaseStock.Read().Any() && remote.Packets.Count == 1, "Exposed partial stock or missed page ACK");
				Flush();
				require(remote.Packets.Count == 1, "Queued another page before the first was decoded");
				ServerTick();
				Flush();
			}
			require(pages == 32 && BaseStock.Read().Count() == 256, "Lost a page or published before completion");
			int originalScans = LogisticsWorld.Scans;
			BaseStock.Invalidate(new(9999,0,0), 100);
			Flush();
			require(originalScans == LogisticsWorld.Scans, "Unrelated ward triggered a full inventory scan");
			// Restart after a decoded page while its acknowledgement is still in flight.
			// The replacement page 0 itself needs several fragments.
			BaseStock.Reset();
			ClientTick();
			ServerTick();
			Deliver(); Deliver(); Deliver();
			var abandoned = remote.Packets.Dequeue();
			BaseStock.Invalidate();
			Flush();
			Deliver(); Deliver(); Deliver();
			require(remote.Packets.Count == 1 && !BaseStock.Ready, "Interrupted snapshot blocked a fragmented replacement page");
			ZNet.instance.Server = Settings.Dedicated = true;
			ZRpc.Stock(remote, abandoned);
			Flush();
			require(remote.Packets.Count == 1, "Obsolete acknowledgement advanced the replacement snapshot");
			ServerTick();
			Flush();
			require(remote.Packets.Count == 3, "Replacement snapshot did not continue");
			remote.Packets.Clear();
			BaseStock.Reset();
			ClientTick();
			ServerTick();
			Deliver(); Deliver(); Deliver();
			require(!BaseStock.Ready, "Early page published before disconnect");
			var stale = remote.Packets.Dequeue();
			BaseStock.Reset();
			LogisticsWorld.Records.Clear();
			LogisticsWorld.Records.Add(a);
			ClientTick();
			ServerTick();
			ZRpc.Stock(remote, stale);
			Deliver();
			require(BaseStock.Read().Single().Id == a.m_uid, "Reconnected viewer reused a stale page");
			BaseStock.Reset();

			// A large individual chest may span several transport ticks.
			// Revoke access after its first fragments and abandon the old serial.
			Array.Resize(ref a.Data, 400000);
			ClientTick();
			ServerTick();
			require(remote.Packets.Count == 3, "Large chest saturated the transport queue");
			Deliver(); Deliver(); Deliver();
			require(!BaseStock.Ready, "Incomplete chest published");
			a.Allowed = false;
			BaseStock.Mark(a.m_uid);
			Flush();
			Deliver();
			require(BaseStock.Ready && !BaseStock.Read().Any(), "Revoked in-flight chest leaked or blocked recovery");
			a.Allowed = true;
			a.Count = 1;
			BaseStock.Reset();

			// A chain of benches must not turn into a giant square query.
			BaseDetection.ExtraBenches = 40;
			LogisticsWorld.MaxRadius = 0;
			ZNet.instance.Server = true;
			Settings.Dedicated = false;
			Scan(-18);
			require(LogisticsWorld.MaxRadius == 28 && BaseStock.Read().Single().Id == a.m_uid,
				"Long bases must query the union of small bench neighborhoods");
			BaseDetection.ExtraBenches = 0;
			BaseStock.Reset();

			Array.Resize(ref a.Data, 16 * 1024 * 1024);
			NearbyStorageWindow.ExpectFailure = true;
			Scan(-18);
			int attempts = LogisticsWorld.Scans;
			for (int i = 0; i < 40; ++i)
			{
				Time.unscaledTime += .01f;
				BaseStock.Demand();
				BaseStock.Tick();
			}
			require(!BaseStock.Ready && LogisticsWorld.Scans == attempts && NearbyStorageWindow.Warnings == 1,
				"Continuous demand bypassed failed snapshot backoff");
			NearbyStorageWindow.ExpectFailure = false;
			a.Count = 7;
			require(Scan(-18) == 7, "Host did not recover after failed stock snapshot");
			BaseStock.Reset();
			Console.WriteLine("4.15 MiB across 32 acknowledged pages, atomic publish, reconnect, local coverage, long bases and backoff passed.");
		}
	}
}

readonly record struct ZDOID(int Value) { public static ZDOID None => default; }
partial class ZDO
{
	public ZDO() { }
	public ZDO(int id, int x, int count) { m_uid = new(id); Position = new(x,0,0); Count = count; }
	public ZDOID m_uid;
	public Vector3 Position;
	public bool Allowed = true;
	public long DeniedUser;
	public bool HasOwner() => Owner;
	public int OwnerRevision { get; set; } = 1;
	public int GetPrefab() => 1;
	public bool GetBool(int key) => false;
	public bool IsValid() => true;
	public byte[] Data;
	public int Count { get => BitConverter.ToInt32(Data); set => Set(0, BitConverter.GetBytes(value)); }
	public void Set(int key, byte[] data) { Data = data; ++DataRevision; BaseStock.Mark(m_uid); }
}
partial class Inventory { public void Save(ZPackage p) => p.Write(m_inventory.Sum(i => i.m_stack)); }
partial class ZPackage
{
	public ZPackage() {}
	public ZPackage(byte[] data) { bytes.Write(data); }
	public void SetPos(int pos) => read = pos;
	public byte[] GetArray() => bytes.ToArray();
	public void Write(string value) => Writer.Write(value);
	public void Write(Vector3 pos) { Write(pos.x); Write(pos.y); Write(pos.z); }
	public void Write(ZDOID id) => Write(id.Value);
	public void Write(byte[] data) { Write(data.Length); Writer.Write(data); }
	public string ReadString() { var value = Reader.ReadString(); read = (int)bytes.Position; return value; }
	public Vector3 ReadVector3() => new(ReadSingle(),ReadSingle(),ReadSingle());
	public ZDOID ReadZDOID() => new(ReadInt());
	public byte[] ReadByteArray() { var size = ReadInt(); var data = Reader.ReadBytes(size); read += size; return data; }
}
class UnityObject { public static implicit operator bool(UnityObject obj) => obj != null; }
namespace UnityEngine
{
	partial class GameObject
	{
		public T GetComponentInChildren<T>(bool inactive) where T:class => new Container() as T;
		public bool TryGetComponent<T>(out T component) { component = default; return false; }
	}
	static class Time { public static float unscaledTime; }
	static class Mathf { public static float Max(float a,float b) => Math.Max(a,b); }
}
static class Utils { public static float DistanceXZ(Vector3 a, Vector3 b) => Math.Abs(a.x-b.x); }
class Player(long id): UnityObject
{
	public static Player m_localPlayer = new(1);
	public bool IsTeleporting() => false;
	public bool IsDead() => false;
	public long GetPlayerID() => id;
}
class ZNet:UnityObject
{
	public static readonly ZNet instance = new();
	public bool HaveStopped => false;
	public bool Server = true;
	public bool IsServer() => Server;
	public ZNetPeer Remote = new(2,new(2));
	public static long GetUID() => 1;
	public ZNetPeer GetServerPeer() => Remote;
}
class ZRpc(long user)
{
	public long User => user;
	public List<bool> Results = new();
	public bool IsConnected() => true;
	public static Action<ZRpc,ZPackage> Stock;
	public static readonly ZRpc Neighbor = new(3), Outside = new(4);
	public Queue<ZPackage> Packets = new();
	public void Invoke(string name, ZPackage packet)
	{
		if (name == NetworkProtocol.BaseStock) { Packets.Enqueue(packet); return; }
		packet.SetPos(8);
		Results.Add(packet.ReadBool());
	}
}
record ZNetPeer(long m_uid, ZRpc m_rpc);
class PeerChannel<T>(string name, Action<ZRpc,ZPackage> read, string reply=null, Action<ZRpc,ZPackage> answer=null):Dictionary<ZRpc,T>
{
	public Dictionary<ZRpc,T> Entries => this;
	public void Activate()
	{
		_ = (reply, answer);
		if (name != NetworkProtocol.BaseStock) return;
		ZRpc.Stock = read;
		TryAdd(ZNet.instance.Remote.m_rpc, Activator.CreateInstance<T>());
		TryAdd(ZRpc.Neighbor, Activator.CreateInstance<T>());
		TryAdd(ZRpc.Outside, Activator.CreateInstance<T>());
	}
}
static class PeerSession { public static ZNetPeer GetClient(ZRpc rpc) => rpc == null ? null : new(rpc.User,rpc); }
static class Settings { public static bool Dedicated; public static bool Ready => true; }
static class AllInOnePlugin
{
	public static class Log
	{
		public static void LogDebug(string s) => throw new Exception(s);
		public static void LogWarning(string s)
		{
			if (!NearbyStorageWindow.ExpectFailure || !s.Contains("exceeds sync limit")) throw new Exception(s);
		}
	}
}
class ZNetScene:UnityObject
{
	public static readonly ZNetScene instance = new();
	public GameObject GetPrefab(int hash) => GameObject.Instance;
}
readonly record struct Vector2s(int x, int y);
static class WorldSectors { public static int Extent(float radius) => Math.Max(1, (int)Math.Ceiling(radius / 64)); }
static class ZoneSystem
{
	public static UnityObject instance = new();
	public static Vector2s GetZone(Vector3 point) => new((int)Math.Round(point.x / 64f), (int)Math.Round(point.z / 64f));
}
class ZDOMan
{
	public static ZDOMan instance = new();
	public ZDO GetZDO(ZDOID id) => LogisticsWorld.Records.Find(record => record.m_uid == id);
}
partial class ObjectDB : UnityObject { public Recipe[] m_recipes = [new()]; }
class Recipe : UnityObject
{
	public bool m_enabled => true;
	public bool m_requireOnlyOneIngredient => false;
	public string name => "recipe";
	public Piece.Requirement[] m_resources => [new()];
}
class Piece
{
	public Requirement[] m_resources => [];
	public class Requirement { public ItemDrop m_resItem = new(); public int GetAmount(int level) => 10; }
}
static class Game { public static int m_worldLevel => 0; }
static class ZDOVars { public const int s_attachJointHash=1,s_items=2; }
static class VehicleAccess { public static bool Busy(ZDOID id) => false; }
static class ContainerScanner { public static Container Resolve(ZDOID id) => null; }
static class Loc { public static string T(string key) => key; }
static class NearbyStorageWindow
{
	public static bool ExpectFailure;
	public static int Warnings;
	public static void Notify(string text) { if (!ExpectFailure) throw new Exception(text); ++Warnings; }
}
static class ContainerContents { public static bool TryRead(ZDO zdo, out byte[] bytes) { bytes=zdo.Data; return true; } }
static class ChestAuthority { public static bool AreaBox(LogisticsWorld.Box box) => true; }
static class BaseDetection
{
	public static bool Bridge;
	public static int ExtraBenches;
	public static BaseCoverage MembershipAt(Vector3 origin) => At(origin);
	public static BaseCoverage At(Vector3 origin)
	{
		var area = new BaseCoverage(origin);
		area.Add(default,20);
		if (Bridge) area.Add(new(30,0,0),20);
		for (int i = 1; i <= ExtraBenches; ++i) area.Add(new(i * 30,0,0),20);
		area.Connect();
		return area;
	}
}
static class WorldAccess
{
	public static Vector3 Point;
	public class WardBatch { public WardBatch(long user) {} }
	public static bool PlayerFor(long sender, out long user, out Vector3 point) { user = sender; point = sender == 4 ? new(100,0,0) : Point; return true; }
}
static class LogisticsModule
{
	public static ZDO Locked;
	public static bool Reserved(ZDO record) => record != null && record == Locked;
	public static bool Enabled => true; public static string Label(ZDO record) => "chest"; }
static class LogisticsWorld
{
	public static List<ZDO> Records = new();
	public static int Decoded, Scans;
	public static float MaxRadius;
	public class PollAreas
	{
		public void Clear() {}
		public IEnumerable<ZDO> Read(Vector3 center, float radius, bool storageOnly) { ++Scans; MaxRadius = Math.Max(MaxRadius, radius); return Records; }
	}
	public class Box(ZDO record)
	{
		public Container Prefab = new();
		public ZDO Record => record;
		public Vector3 Position => record.Position;
		public bool Cargo => false;
		public bool Idle => true;
		public bool Available => true;
		public bool AllowsTransfer => true;
		public bool CanAccess(long user, WorldAccess.WardBatch wards = null) => record.Allowed && record.DeniedUser != user;
	}
	public static Box FindBox(ZDO record) => record == null ? null : new(record);
	public static Box FindBox(ZDOID id) => new(Records.Single(r=>r.m_uid==id));
	public static bool Size(Box box, out Vector2i size) { size = new(1,1); return true; }
	public static Inventory ReadInventory(Box box, out Vector2i size, bool material)
	{
		size = new(1,1);
		return Decode(box.Record.Data,"",1,1);
	}
	public static Inventory Decode(byte[] bytes, string name, int w, int h)
	{
		Decoded++;
		var inventory = new Inventory(name,null,w,h);
		if (BitConverter.ToInt32(bytes)>0) inventory.m_inventory.Add(new() { m_stack = BitConverter.ToInt32(bytes) });
		return inventory;
	}
	public static void UpdateLive(Box box, Inventory copy) {}
	public static void NotifyInventory(Box box) {}
}
static class LogisticsAuthority
{
	private static Action pending;
	public static bool ScheduleMaterials(long sender, LogisticsWorld.Box[] targets, Func<bool> commit, Action<bool> reply)
	{
		if (pending != null) return false;
		pending = () => reply(commit());
		return true;
	}
	public static void Complete() { var job = pending; pending = null; job(); }
}
namespace AllInOne.MultiUser.Client
{
	static class ChestTransfers
	{
		public static int Settled, Returned, Unresolved;
		public static bool Busy => false;
		public static bool Journal(Player player,ZDOID id,string token,ChestOrder order) => true;
		public static void Settle(Player player,ZDOID id,string token,ChestOrder order,bool? accepted)
		{
			if (accepted == null) Unresolved++;
			else if (accepted.Value) { Settled++; Returned += order.Amount; }
		}
	}
}
static class HashExtensions { internal static int GetStableHashCode(this string name) => 7; }
namespace Planting
{
	static class ModUtils { internal static bool IsPlantOrPickable(GameObject prefab) => false; }
	static class ModContext { internal static class config { internal static bool ModActive => false; } }
}
namespace SkillFeatures
{
	static class PerkConfig { internal static class EnableFarmingMultiPlant { internal static bool Value => false; } }
}
