using System;
using System.Collections.Generic;
using System.IO;
using AllInOne.MultiUser;
using UnityEngine;

namespace AllInOne.Logistics;

// The UI never creates a network object to represent an unloaded chest.
// A real opened chest uses a direct handle, never a stale warehouse snapshot.
internal sealed class StockBox
{
	internal ZDOID Id;
	internal int OwnerRevision;
	internal Vector3 Position;
	internal Container Prefab;
	internal string Label;
	internal bool Idle, Materials, AreaTransfer;
	internal Inventory Items;
	internal bool Direct;
	internal Container Live => Direct ? Prefab : ContainerScanner.Resolve(Id);
	internal Inventory GetInventory() => Items;
	internal bool Current => Direct ? Prefab && Prefab.m_nview && Prefab.m_nview.IsValid() &&
		Prefab.m_nview.GetZDO().m_uid == Id : BaseStock.Current(this);
	public static implicit operator bool(StockBox box) => box != null && box.Current;

	internal static StockBox Open(Container box)
	{
		if (ReferenceEquals(box, null)) return null;
		var record = box && box.m_nview && box.m_nview.IsValid() ? box.m_nview.GetZDO() : null;
		return new StockBox { Direct = true, Prefab = box, Items = box ? box.GetInventory() : null,
			Id = record?.m_uid ?? ZDOID.None, OwnerRevision = record?.OwnerRevision ?? 0 };
	}
}

internal static class BaseStock
{
	private const int Chunk = 48000, ChunksPerTick = 3, RowsPerPage = 64, MaxBytes = 16 * 1024 * 1024;
	private static readonly PeerChannel<Viewer> Channel = new(NetworkProtocol.BaseStock, Receive);
	private static readonly LogisticsWorld.PollAreas Areas = new();
	private static readonly Viewer Host = new();
	private static ZNet session;
	private static ZRpc server;
	private static Player actor;
	private const float Heartbeat = 12f, SubscriptionLifetime = 32f;
	private static float next, expires, waiting, nextScan, nextWarning, retryAt;
	private static int expectedPage, stagedBytes;
	private static readonly Dictionary<Vector3, float> coverage = new();
	private static readonly HashSet<(Vector2s, int)> neighborhoods = new();
	private static readonly HashSet<ZDOID> collected = new();
	private static int incomingRevision;
	internal static int Generation { get; private set; }
	private static int sequence, revision, page, total;
	private static bool inside;
	private static byte[] incoming;
	private static readonly Dictionary<ZDOID, StockBox> boxes = new();
	private static readonly List<(ZDOID Id, StockBox Box)> patch = new();
	internal static bool HasViewers => Host.Subscription != 0 || Channel.Entries.Count != 0;

	// A stamp is only a delta key. It has no authorization value.
	private readonly struct Stamp(ZDO record, Vector3 position, Vector2i size, byte flags, Stamp? prior)
	{
		private readonly uint data = record.DataRevision;
		private readonly int owner = record.OwnerRevision, prefab = record.GetPrefab();
		private readonly Vector3 point = position;
		private readonly Vector2i dimensions = size;
		private readonly byte access = flags;
		private readonly bool unowned = !record.HasOwner();
		private readonly bool ownerChanged = prior is { } old && old.data == record.DataRevision &&
			old.prefab == record.GetPrefab() && old.point.Equals(position) && old.dimensions == size &&
			old.access == flags && (record.OwnerRevision == unchecked((ushort)(old.owner + 1)) ||
				record.OwnerRevision == old.owner && old.ownerChanged);
		internal bool Claimed(int expected) => unowned && owner == expected;
		internal bool SameStock(ZDO current, int expected) => data == current.DataRevision && prefab == current.GetPrefab() &&
			(owner == expected || ownerChanged && owner == current.OwnerRevision);
		internal bool Matches(Stamp other) => data == other.data && owner == other.owner && prefab == other.prefab &&
			point.Equals(other.point) && dimensions == other.dimensions && access == other.access;
	}

	// Only identifiers survive a yield. Resolve permissions and inventory from
	// live records as each page is written. A large individual chest can span
	// several transport ticks but its serialized inventory is indivisible.
	private sealed class Transfer
	{
		internal readonly List<ZDOID> Ids = new();
		internal int Row, Page, Offset, Bytes;
		internal bool Scan, Full, AwaitingAck;
		internal byte[] Data;

		internal void Clear()
		{
			Ids.Clear();
			Row = Page = Offset = Bytes = 0;
			Scan = Full = AwaitingAck = false;
			Data = null;
		}
	}

	private sealed class Viewer
	{
		internal long User;
		internal float Next, Until, NextMovement, NextRequest;
		internal int Revision, Subscription, Baseline;
		internal bool Confirm, Reconcile, Sending;
		internal readonly Transfer Work = new();
		internal Vector3 Point;
		internal BaseCoverage Area;
		internal readonly HashSet<ZDOID> Dirty = new();
		internal Dictionary<ZDOID, Stamp> Known = new(), Seen = new();
		internal void Clear()
		{
			Known.Clear();
			Seen.Clear();
			Dirty.Clear();
			Area = null;
			Work.Clear();
			Sending = Confirm = Reconcile = false;
			Next = Until = NextMovement = NextRequest = 0;
			User = Revision = Subscription = Baseline = 0;
		}
	}

	private static bool Fresh => actor && actor == Player.m_localPlayer && !actor.IsDead() && !actor.IsTeleporting() &&
		session && session == ZNet.instance && !session.HaveStopped && Settings.Ready && Time.unscaledTime < expires;
	internal static bool Inside => Fresh && inside;
	internal static bool Ready => Fresh;

	// The first stack in a batch may have claimed an unowned remote box.
	// Accept further stacks from that snapshot only for this one transition.
	internal static bool ServerClaimed(ZRpc rpc, ZDO record, int expected)
	{
		if (!record.IsOwner() || record.OwnerRevision != unchecked((ushort)(expected + 1))) return false;
		var view = Host;
		return (rpc == null || Channel.TryGetValue(rpc, out view)) && view.Until > Time.unscaledTime &&
			view.Known.TryGetValue(record.m_uid, out var stamp) && stamp.Claimed(expected);
	}

	// An exact withdrawal can cross one ownership-only update in either
	// direction on the wire. The server still checks access and the current
	// owner must match every requested slot before committing.
	internal static bool WithdrawalOwner(ZRpc rpc, ZDO record, int expected, long user)
	{
		if (record.OwnerRevision == expected) return true;
		var view = Host;
		if ((rpc != null && !Channel.TryGetValue(rpc, out view)) || view.User != user ||
			view.Until <= Time.unscaledTime || !view.Known.TryGetValue(record.m_uid, out var stamp)) return false;
		Mark(record.m_uid);
		return expected is >= 0 and <= ushort.MaxValue && record.OwnerRevision == unchecked((ushort)(expected + 1)) &&
			stamp.SameStock(record, expected);
	}

	internal static StockBox Find(ZDOID id) => Fresh && boxes.TryGetValue(id, out var row) ? row : null;
	internal static bool Current(StockBox box) => Fresh && boxes.TryGetValue(box.Id, out var row) && row == box;
	internal static IEnumerable<StockBox> Read()
	{
		Demand();
		if (!Inside) yield break;
		foreach (var box in boxes.Values) yield return box;
	}

	internal static void Demand()
	{
		if (!Fresh && waiting == 0 && Time.unscaledTime >= retryAt) next = 0;
	}

	private static readonly HashSet<ZDOID> changes = new();
	private static readonly List<(ZRpc Rpc, Viewer View)> ready = new();
	private static int cursor;
	private static bool refresh;

	internal static void Mark(ZDOID id)
	{
		if (refresh) return;
		if (changes.Count >= 512) refresh = true;
		else changes.Add(id);
	}

	internal static void Invalidate() => refresh = true;

	// A change at an unrelated base does not require reconciling this one.
	// The radius includes the full possible reach of a newly added bench.
	internal static void Invalidate(Vector3 point, float radius)
	{
		if (refresh) return;
		if (coverage.Count >= 128) refresh = true;
		else if (!coverage.TryGetValue(point, out float old) || radius > old) coverage[point] = radius;
	}

	private static bool Affected(Viewer view)
	{
		if (refresh) return true;
		foreach (var change in coverage)
		{
			if (BaseCoverage.Covers(change.Key, view.Point, change.Value)) return true;
			if (view.Area == null) continue;
			for (int i = 0; i < view.Area.Count; ++i)
			{
				var bench = view.Area[i];
				if (BaseCoverage.Covers(change.Key, bench.Center, bench.Range + change.Value)) return true;
			}
		}
		return false;
	}

	// Keep only the last state of a chest, including while its lease is
	// outstanding. Finish will mark it again when it becomes transferable.
	private static void Route(Viewer view, ZDOID id, LogisticsWorld.Box box)
	{
		if (view.Subscription == 0 || view.Reconcile ||
			!view.Known.ContainsKey(id) && !(view.Sending && view.Seen.ContainsKey(id)) &&
			(box == null || view.Area?.Contains(box.Position) != true)) return;
		if (view.Sending && view.Seen.ContainsKey(id) &&
			(box == null || !view.Area.Contains(box.Position) || !box.CanAccess(view.User) || !box.AllowsTransfer))
			view.Reconcile = true;
		else if (view.Dirty.Count < 128) view.Dirty.Add(id);
		else view.Reconcile = true;
	}

	private static void Schedule(ZRpc rpc, Viewer view, long sender, float now)
	{
		if (view.Subscription == 0) return;
		if (now >= view.Until) { view.Clear(); return; }
		if (Affected(view)) view.Reconcile = true;
		// Movement is a local membership check, not an inventory query.
		if (!view.Reconcile && now >= view.NextMovement)
		{
			view.NextMovement = now + .25f;
			bool valid = WorldAccess.PlayerFor(sender, out var user, out var point);
			if (!valid || user != view.User) view.Reconcile = view.User != 0 || valid;
			else if (view.Area?.Inside == true) view.Reconcile = !view.Area.Contains(point);
			else if (point.x != view.Point.x || point.z != view.Point.z)
			{
				view.Point = point;
				view.Reconcile = BaseDetection.MembershipAt(point).Inside;
			}
		}
		bool pending = view.Sending ? !view.Work.AwaitingAck : view.Dirty.Count != 0;
		if ((view.Reconcile || pending) && now >= view.Next &&
			(!view.Confirm || now >= view.NextRequest)) ready.Add((rpc, view));
	}

	private static void Flush(float now)
	{
		nextScan = now + .05f;
		ready.Clear();
		bool local = !Settings.Dedicated && actor && actor == Player.m_localPlayer && !actor.IsDead() && !actor.IsTeleporting();
		if (!refresh)
		{
			foreach (var id in changes)
			{
				var record = ZDOMan.instance.GetZDO(id);
				if (LogisticsModule.Reserved(record)) continue;
				var box = LogisticsWorld.FindBox(record);
				if (local) Route(Host, id, box);
				foreach (var view in Channel.Entries.Values) Route(view, id, box);
			}
		}
		changes.Clear();
		if (local) Schedule(null, Host, ZNet.GetUID(), now);
		foreach (var entry in Channel.Entries)
		{
			if (entry.Value.Subscription == 0) continue;
			var peer = PeerSession.GetClient(entry.Key);
			if (peer != null) Schedule(entry.Key, entry.Value, peer.m_uid, now);
		}
		refresh = false;
		coverage.Clear();
		if (ready.Count == 0) return;
		try
		{
			// Rotate the first viewer so a busy group cannot starve another base.
			int count = Math.Min(ready.Count, 4);
			for (int i = 0; i < count; ++i)
			{
				var (rpc, view) = ready[(cursor + i) % ready.Count];
				if (rpc == null) Send(null, ZNet.GetUID(), view);
				else if (PeerSession.GetClient(rpc) is { } peer) Send(rpc, peer.m_uid, view);
			}
			cursor = (cursor + count) % ready.Count;
		}
		finally { Areas.Clear(); ready.Clear(); }
	}

	private static void Subscribe(Viewer view, int serial, int baseline)
	{
		if (serial <= view.Subscription) return;
		view.Subscription = serial;
		view.Baseline = baseline;
		view.Confirm = view.Reconcile = true;
		view.Until = Time.unscaledTime + SubscriptionLifetime;
	}

	internal static void Reset()
	{
		Channel.Clear();
		Host.Clear();
		Areas.Clear();
		session = null;
		nextScan = nextWarning = 0;
		coverage.Clear();
		changes.Clear();
		refresh = false;
		ready.Clear();
		cursor = 0;
		ClearView();
	}

	private static void ClearView()
	{
		actor = null;
		server = null;
		boxes.Clear();
		patch.Clear();
		Generation++;
		incoming = null;
		inside = false;
		next = expires = waiting = retryAt = 0;
		expectedPage = stagedBytes = 0;
		revision = page = total = 0;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(net, session)) { Reset(); session = net; }
		if (!net || net.HaveStopped || !Settings.Ready || !ZNetScene.instance || !ObjectDB.instance ||
			!ZoneSystem.instance || ZDOMan.instance == null || !LogisticsModule.Enabled && !CraftFromContainers.Enabled)
		{
			if (HasViewers || !ReferenceEquals(actor, null)) Reset();
			return;
		}
		Channel.Activate();
		float now = Time.unscaledTime;
		if (net.IsServer() && now >= nextScan) Flush(now);
		if (Settings.Dedicated) return;
		var player = Player.m_localPlayer;
		var rpc = net.IsServer() ? null : net.GetServerPeer()?.m_rpc;
		if (player != actor || rpc != server || !player || player.IsDead() || player.IsTeleporting() ||
			!net.IsServer() && (rpc == null || !rpc.IsConnected() || !Channel.ContainsKey(rpc)))
		{
			if (!ReferenceEquals(actor, null)) { Host.Clear(); ClearView(); }
			if (!player || player.IsDead() || player.IsTeleporting() ||
				!net.IsServer() && (rpc == null || !rpc.IsConnected() || !Channel.ContainsKey(rpc))) return;
			actor = player;
			server = rpc;
		}
		if (waiting > 0)
		{
			if (now < waiting) return;
			Warn();
			patch.Clear();
			expectedPage = stagedBytes = 0;
			revision = 0;
			incoming = null;
			expires = 0;
		}
		else if (now < next || now < retryAt) return;
		next = now + Heartbeat;
		waiting = now + 4f;
		if (++sequence <= 0) sequence = 1;
		if (net.IsServer())
		{
			Subscribe(Host, sequence, revision);
			try { Send(null, ZNet.GetUID(), Host); }
			finally { Areas.Clear(); }
			return;
		}
		var request = NetworkProtocol.CreatePacket();
		request.Write(sequence);
		request.Write(revision);
		rpc.Invoke(NetworkProtocol.BaseStock, request);
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		if (!session || session != ZNet.instance || packet == null || packet.Size() > Chunk + 64 ||
			!NetworkProtocol.TryReadHeader(packet) || !Channel.TryGetValue(rpc, out var view)) return;
		if (session.IsServer())
		{
			if (packet.Size() is not (12 or 16) || PeerSession.GetClient(rpc) == null) return;
			int request = packet.ReadInt();
			if (packet.Size() == 16)
			{
				if (request == view.Subscription && view.Sending && view.Work.AwaitingAck &&
					packet.ReadInt() == view.Revision + 1 && packet.ReadInt() == view.Work.Page)
				{
					view.Work.AwaitingAck = false;
					view.Until = Time.unscaledTime + SubscriptionLifetime;
				}
				return;
			}
			Subscribe(view, request, packet.ReadInt());
			return;
		}
		if (server != rpc || session.GetServerPeer()?.m_rpc != rpc || !actor || actor != Player.m_localPlayer ||
			revision == 0 && waiting == 0 || packet.Size() < 28 || packet.ReadInt() != sequence) return;
		try
		{
			int serial = packet.ReadInt(), part = packet.ReadInt(), offset = packet.ReadInt(), length = packet.ReadInt();
			int index = part < 0 ? ~part : part;
			if (index != 0 && (index != expectedPage || serial != incomingRevision)) return;
			if (index == 0 && expectedPage > 0 && serial <= incomingRevision) return;
			if (serial <= 0 || serial <= revision && (waiting == 0 || incoming != null && serial != incomingRevision)) return;
			if (incoming != null && (serial < incomingRevision ||
				serial == incomingRevision && offset >= 0 && offset < page)) return;
			if (length < 1 || length > MaxBytes || offset < 0 || offset >= length) throw new InvalidDataException();
			if (offset == 0)
			{
				// A permission or coverage change can replace a paged transfer.
				// Retire its staged pages before accepting the new first fragment,
				// otherwise later fragments of this same page look like replays.
				if (index == 0 && expectedPage > 0)
				{
					patch.Clear();
					expectedPage = stagedBytes = 0;
				}
				incomingRevision = serial;
				page = 0;
				incoming = new byte[total = length];
				waiting = Time.unscaledTime + 4f;
			}
			if (incoming == null || serial != incomingRevision || offset != page || total != length) throw new InvalidDataException();
			var bytes = packet.ReadByteArray();
			if (bytes.Length != Math.Min(Chunk, total - page) || packet.GetPos() != packet.Size()) throw new InvalidDataException();
			Buffer.BlockCopy(bytes, 0, incoming, page, bytes.Length);
			page += bytes.Length;
			waiting = Time.unscaledTime + 4f;
			if (page == total) Apply(incoming, serial, index, part < 0, rpc);
		}
		catch (Exception error) { Fail(error); }
	}

	private static void Warn()
	{
		if (Time.unscaledTime < nextWarning) return;
		nextWarning = Time.unscaledTime + 10;
		if (actor) NearbyStorageWindow.Notify(Loc.T("ChestTransfers.Chest_connection_not_ready_Try_again_shortly"));
	}

	private static void Fail(Exception error)
	{
		AllInOnePlugin.Log.LogWarning("Base inventory sync failed: " + error.Message);
		Warn();
		incoming = null;
		waiting = expires = 0;
		patch.Clear();
		expectedPage = stagedBytes = 0;
		next = retryAt = Time.unscaledTime + 1f;
		revision = 0;
	}

	private static void Inspect(Viewer view, ZPackage delta, bool full, BaseCoverage area, long user,
		WorldAccess.WardBatch wards, ZDO record)
	{
		if (record == null || !record.IsValid() || view.Seen.ContainsKey(record.m_uid)) return;
		var box = LogisticsWorld.FindBox(record);
		if (box == null || !area.Contains(box.Position) || !box.CanAccess(user, wards) ||
			!LogisticsWorld.Size(box, out var size)) return;
		var id = record.m_uid;
		bool known = view.Known.TryGetValue(id, out var old);
		if (LogisticsModule.Reserved(record))
		{
			// A pending lease must not make every reader lose the entire box.
			if (known && !full) view.Seen.Add(id, old);
			return;
		}
		bool materials = CraftFromContainers.Enabled && box.Available && CraftFromContainers.AllowContainerType(box.Prefab);
		if (!LogisticsModule.Enabled && !materials || !box.AllowsTransfer) return;
		byte flags = (byte)((box.Idle ? 1 : 0) | (materials ? 2 : 0) | (ChestAuthority.AreaBox(box) ? 4 : 0));
		var stamp = new Stamp(record, box.Position, size, flags, known ? old : null);
		if (full || !known || !old.Matches(stamp))
		{
			if (!ContainerContents.TryRead(record, out var contents)) return;
			if (contents?.Length > MaxBytes - view.Work.Bytes - delta.Size())
				throw new InvalidDataException("Base inventory exceeds sync limit");
			delta.Write(id);
			delta.Write(true);
			delta.Write(record.GetPrefab());
			delta.Write((int)record.OwnerRevision);
			delta.Write(box.Position);
			delta.Write(size);
			delta.Write(flags);
			delta.Write(LogisticsModule.Label(record));
			delta.Write(contents ?? Array.Empty<byte>());
			if (delta.Size() > MaxBytes) throw new InvalidDataException("Base inventory exceeds sync limit");
		}
		view.Seen.Add(id, stamp);
	}

	// Visit workbench neighborhoods instead of the bounding square of a
	// long chain. Retain no ZDO or Unity references between pages.
	private static void Collect(Viewer view, bool inBase)
	{
		var work = view.Work;
		if (!work.Scan) { work.Ids.AddRange(view.Dirty); return; }
		try
		{
			if (inBase)
			{
				for (int i = 0; i < view.Area.Count; i++)
				{
					var bench = view.Area[i];
					float radius = bench.Range + 8f;
					if (!neighborhoods.Add((ZoneSystem.GetZone(bench.Center), WorldSectors.Extent(radius)))) continue;
					foreach (var record in Areas.Read(bench.Center, radius, storageOnly: true))
						if (collected.Add(record.m_uid)) work.Ids.Add(record.m_uid);
				}
			}
			if (!work.Full)
				foreach (var id in view.Known.Keys)
					if (collected.Add(id)) work.Ids.Add(id);
		}
		finally { collected.Clear(); neighborhoods.Clear(); }
	}

	private static void Send(ZRpc rpc, long sender, Viewer view)
	{
		try
		{
			float now = Time.unscaledTime;
			view.Next = now + .05f;
			if (rpc == null) view.Until = now + SubscriptionLifetime;
			if (view.Confirm) view.NextRequest = now + .25f;
			bool valid = WorldAccess.PlayerFor(sender, out var user, out var point);
			var work = view.Work;
			bool restart = view.Reconcile || view.User != user || view.Area?.Inside == true && !view.Area.Contains(point);
			if (!view.Sending || restart)
			{
				var area = valid ? BaseDetection.MembershipAt(point) : null;
				bool moved = (area?.Inside == true) != (view.Area?.Inside == true) ||
					area?.Inside == true && !view.Area.Contains(point);
				// An interrupted page may still be in flight. Retire its serial so
				// neither a late fragment nor an ACK can attach to the new snapshot.
				if (view.Sending) view.Revision = checked(view.Revision + 1);
				work.Clear();
				work.Full = view.Sending || view.User != user || view.Revision == 0 || view.Confirm && view.Baseline != view.Revision;
				work.Scan = work.Full || moved || view.Reconcile;
				view.Seen.Clear();
				view.User = user;
				view.Area = area;
				view.Point = point;
				Collect(view, area?.Inside == true);
				view.Dirty.Clear();
				view.Reconcile = false;
				view.Sending = true;
				view.Confirm |= moved;
			}

			int serial = checked(view.Revision + 1);
			if (work.Data == null)
			{
				bool inBase = view.Area?.Inside == true;
				var delta = new ZPackage();
				delta.Write(work.Full ? 0 : view.Revision);
				delta.Write(inBase);
				var wards = inBase ? new WorldAccess.WardBatch(user) : null;
				int end = Math.Min(work.Ids.Count, work.Row + RowsPerPage);
				while (work.Row < end && delta.Size() < 128 * 1024)
				{
					var id = work.Ids[work.Row++];
					if (inBase) Inspect(view, delta, work.Full, view.Area, user, wards, ZDOMan.instance.GetZDO(id));
					if (!work.Full && !view.Seen.ContainsKey(id) && view.Known.ContainsKey(id))
					{
						delta.Write(id);
						delta.Write(false);
					}
				}
				if (work.Full || view.Confirm || work.Page != 0 || work.Row < work.Ids.Count || delta.Size() > sizeof(int) + 1)
				{
					work.Bytes += delta.Size();
					if (work.Bytes > MaxBytes) throw new InvalidDataException("Base inventory exceeds sync limit");
					work.Data = delta.GetArray();
				}
				view.Confirm = false;
			}
			if (work.Data != null)
			{
				bool more = work.Row < work.Ids.Count;
				if (rpc == null) Apply(work.Data, serial, work.Page, more, null);
				else
				{
					for (int i = 0; i < ChunksPerTick && work.Offset < work.Data.Length; ++i)
					{
						var chunk = new byte[Math.Min(Chunk, work.Data.Length - work.Offset)];
						Buffer.BlockCopy(work.Data, work.Offset, chunk, 0, chunk.Length);
						var part = NetworkProtocol.CreatePacket();
						part.Write(view.Subscription);
						part.Write(serial);
						part.Write(more ? ~work.Page : work.Page);
						part.Write(work.Offset);
						part.Write(work.Data.Length);
						part.Write(chunk);
						rpc.Invoke(NetworkProtocol.BaseStock, part);
						work.Offset += chunk.Length;
					}
					if (work.Offset < work.Data.Length) return;
				}
				if (more)
				{
					work.Data = null;
					work.Offset = 0;
					++work.Page;
					work.AwaitingAck = rpc != null;
					return;
				}
				view.Revision = serial;
			}
			if (work.Scan) (view.Seen, view.Known) = (view.Known, view.Seen);
			else foreach (var id in work.Ids)
			{
				if (view.Seen.TryGetValue(id, out var stamp)) view.Known[id] = stamp;
				else view.Known.Remove(id);
			}
			work.Clear();
			view.Sending = false;
		}
		catch (Exception error)
		{
			view.Clear();
			if (rpc == null) Fail(error);
			else AllInOnePlugin.Log.LogWarning("Could not send base inventory: " + error.Message);
		}
	}

	private static void Apply(byte[] data, int serial, int index, bool more, ZRpc rpc)
	{
		incoming = null;
		if (index == 0)
		{
			patch.Clear();
			expectedPage = stagedBytes = 0;
		}
		stagedBytes += data.Length;
		if (index != expectedPage || stagedBytes > MaxBytes) throw new InvalidDataException();
		var delta = new ZPackage(data);
		int baseline = delta.ReadInt();
		if (baseline != 0 && (baseline != revision || serial != baseline + 1))
		{
			// Never apply a later patch over missing state. The next tick
			// renews this subscription with a zero baseline for a full repair.
			incoming = null;
			waiting = next = expires = 0;
			patch.Clear();
			expectedPage = stagedBytes = 0;
			revision = 0;
			return;
		}
		bool full = baseline == 0, inBase = delta.ReadBool();
		// Stage changes before publishing. A small patch must not allocate
		// and copy the whole base's dictionary on every write.
		while (delta.GetPos() < delta.Size())
		{
			var id = delta.ReadZDOID();
			if (!delta.ReadBool()) { patch.Add((id, null)); continue; }
			var prefab = ZNetScene.instance.GetPrefab(delta.ReadInt());
			var box = new StockBox { Id = id, Prefab = prefab ? prefab.GetComponentInChildren<Container>(true) : null,
				OwnerRevision = delta.ReadInt(), Position = delta.ReadVector3() };
			var size = delta.ReadVector2i();
			byte flags = delta.ReadByte();
			box.Idle = (flags & 1) != 0;
			box.Materials = (flags & 2) != 0;
			box.AreaTransfer = (flags & 4) != 0;
			box.Label = delta.ReadString();
			var bytes = delta.ReadByteArray();
			try
			{
				if (!box.Prefab || size.x < 1 || size.y < 1 || size.x > 128 || size.y > 128) throw new InvalidDataException();
				box.Items = LogisticsWorld.Decode(bytes, box.Prefab.m_name, size.x, size.y);
				if (box.Items == null) throw new InvalidDataException("Unknown item in storage snapshot");
				patch.Add((id, box));
			}
			catch (Exception error)
			{
				patch.Add((id, null));
				AllInOnePlugin.Log.LogWarning($"Skipped unreadable chest {id}: {error.Message}");
				Warn();
			}
		}
		if (more)
		{
			// Decode one page before allowing the sender to queue another.
			// This also bounds backlog when a client stalls for several frames.
			++expectedPage;
			waiting = Time.unscaledTime + 4f;
			if (rpc != null)
			{
				var ack = NetworkProtocol.CreatePacket();
				ack.Write(sequence);
				ack.Write(serial);
				ack.Write(expectedPage);
				rpc.Invoke(NetworkProtocol.BaseStock, ack);
			}
			return;
		}
		if (full || patch.Count != 0 || inside != inBase) Generation++;
		if (full) boxes.Clear();
		foreach (var change in patch)
		{
			if (change.Box == null) boxes.Remove(change.Id);
			else boxes[change.Id] = change.Box;
		}
		patch.Clear();
		inside = inBase;
		if (index != 0 && next < Time.unscaledTime) next = Time.unscaledTime + Heartbeat;
		expectedPage = stagedBytes = 0;
		revision = serial;
		waiting = 0;
		incoming = null;
		expires = Time.unscaledTime + Heartbeat + 6f;
	}
}
