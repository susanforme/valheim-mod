using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AllInOne.MultiUser;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static class LogisticsAuthority
{
	internal enum Operation : byte { Move, Sort, SortAll, Unload, Ground, Prepare, Result, Gather, Tidy, Rename, MoveSelection, Materials }
	private static readonly PeerChannel<RequestSequence> Connections = new(NetworkProtocol.Logistics, Receive);
	private static readonly Dictionary<ZDOID, Job> Reservations = new();
	private static readonly PendingRequests<ZDOID, (long Stamp, float Until)> ClientLocks = new(
		static (id, lease, now) =>
		{
			var zdo = ZDOMan.instance.GetZDO(id);
			if (zdo != null && zdo.IsValid() && zdo.GetLong(SaveKeys.LogisticsLease) == lease.Stamp && lease.Until > now) return false;
			ClearStamp(zdo, lease.Stamp);
			return true;
		});
	private static readonly List<Job> Jobs = new();
	private static ZNet session;
	private static readonly RequestSequence Requests = new();
	private static int groundIndex;
	private static float nextPoll, nextGround, nextRequest, nextNotice, waitingUntil;
	internal static bool AwaitingResult => Time.unscaledTime < waitingUntil;
	internal static bool CoolingDown => Time.unscaledTime < nextRequest;
	private static long lastStamp;

	private sealed class Job
	{
		internal Operation Operation;
		internal Func<bool> Debit;
		internal Action<bool> Complete;
		internal ZRpc Requester;
		internal long Sender, User, Stamp;
		internal float Deadline;
		internal LogisticsWorld.Box Source;
		internal ZDO Drop;
		internal Item Expected;
		internal Vector2i Slot;
		internal Vector2i? Destination;
		internal Item Other;
		internal Pick[] Selection;
		internal int Amount;
		internal string Before, After;
		internal LogisticsWorld.Box[] Targets = Array.Empty<LogisticsWorld.Box>();
		internal readonly List<LogisticsLease> Leases = new();
	}

	internal static void Reset()
	{
		foreach (var entry in ClientLocks.Entries)
		{
			var zdo = ZDOMan.instance?.GetZDO(entry.Key);
			ClearStamp(zdo, entry.Value.Stamp);
		}
		foreach (var job in Jobs)
			foreach (var lease in job.Leases)
				if (lease.SameObject) ClearStamp(lease.Zdo, job.Stamp);
		StoragePreferences.Reset();
		Connections.Clear();
		Reservations.Clear();
		ClientLocks.Entries.Clear();
		Jobs.Clear();
		ground = null;
		session = null;
		Requests.Reset();
		groundIndex = 0;
		nextPoll = nextGround = nextRequest = nextNotice = waitingUntil = 0;
		lastStamp = 0;
	}

	private static void ClearStamp(ZDO zdo, long stamp)
	{
		if (zdo != null && zdo.IsValid() && zdo.IsOwner() && zdo.GetLong(SaveKeys.LogisticsLease) == stamp)
			zdo.Set(SaveKeys.LogisticsLease, 0L);
	}

	internal static bool Reserved(ZDO zdo)
	{
		if (zdo == null) return false;
		return Sailing.BoatDismantle.Pending(zdo.m_uid) || Reservations.ContainsKey(zdo.m_uid) ||
			ClientLocks.Entries.TryGetValue(zdo.m_uid, out var lease) && lease.Until > Time.unscaledTime &&
			zdo.GetLong(SaveKeys.LogisticsLease) == lease.Stamp;
	}

	internal static bool ReservedDropNear(Vector3 position)
	{
		if (Reservations.Count == 0 && ClientLocks.Entries.Count == 0) return false;
		foreach (var id in Reservations.Keys.Concat(ClientLocks.Entries.Keys))
		{
			var record = ZDOMan.instance?.GetZDO(id);
			if (record != null && record.GetByteArray(ZDOVars.s_itemData) != null &&
				Reserved(record) && WorldAccess.Within(position, record.GetPosition(), 4f)) return true;
		}
		return false;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(session, net))
		{
			Reset();
			session = net;
		}
		if (!net || ZDOMan.instance == null || !ZNetScene.instance) return;
		float now = Time.unscaledTime;
		if (now >= nextPoll)
		{
			nextPoll = now + .25f;
			Connections.Activate();
			ClientLocks.Sweep(now);
		}
		if (!net.IsServer()) return;
		for (int i = Jobs.Count - 1; i >= 0; --i)
		{
			var job = Jobs[i];
			bool valid = now < job.Deadline, ready = true;
			foreach (var lease in job.Leases)
			{
				if (!lease.Current(job.Stamp)) { valid = false; break; }
				if (lease.NeedsHandoff) ready = false;
			}
			if (!valid)
				Finish(i, -1);
			else if (ready)
			{
				int moved = -1;
				try
				{
					if (job.Debit != null || Authorized(job))
					{
						foreach (var lease in job.Leases)
							if (!lease.Zdo.IsOwner()) lease.Zdo.SetOwner(ZNet.GetUID());
						if (job.Leases.All(lease => lease.Zdo.IsOwner()))
						{
							if (job.Debit != null) moved = job.Debit() ? 1 : -1;
							else if (job.Operation == Operation.Rename)
							{
								job.Source.Record.Set(ZDOVars.s_text, job.After);
								if (job.Source.Record.GetString(SaveKeys.LegacyStorageLabel).Length > 0)
									job.Source.Record.Set(SaveKeys.LegacyStorageLabel, "");
								moved = 1;
							}
							else moved = LogisticsInventory.Commit(job.Operation, job.Source, job.Drop, job.Targets,
								job.Slot, job.Expected, job.Amount, job.Destination, job.Other, job.Selection);
						}
					}
				}
				catch (Exception error)
				{
					AllInOnePlugin.Log.LogWarning(string.Format("Storage operation failed: {0}", error.Message));
				}
				Finish(i, moved);
			}
		}
	}

	// Let requests arriving during the normal update reserve their targets first.
	// A lease acquired in an earlier turn is still completed by Tick, never stolen.
	internal static void LateTick()
	{
		if (!session || session.HaveStopped || !ReferenceEquals(session, ZNet.instance) ||
			!session.IsServer() || !ZNetScene.instance || ZDOMan.instance == null || !Settings.Ready) return;
		float now = Time.unscaledTime;
		if (LogisticsModule.GroundEnabled && GroundStorage.Ready && now >= nextGround)
		{
			nextGround = now + GroundStorage.Interval;
			CollectGround();
		}
	}

	// For a selection the primary lease is the receiving box. Each other
	// lease is a unique source, even when several stacks share it.
	internal readonly struct Pick(int source, Vector2i slot, Item expected)
	{
		internal readonly int Source = source;
		internal readonly Vector2i Slot = slot;
		internal readonly Item Expected = expected;
	}

	internal static bool RequestSelection(StockBox destination, List<Storage.SelectedStack> stacks, Vector2i start)
	{
		var player = Player.m_localPlayer;
		if (!LogisticsModule.Enabled || !LogisticsModule.Access(destination, player) || !LogisticsModule.Idle(destination) ||
			stacks.Count is < 1 or > StoragePage.Size) return false;
		foreach (var entry in stacks)
			if (!LogisticsModule.Access(entry.Box, player) || !LogisticsModule.Idle(entry.Box) || entry.Box == destination) return false;
		return Request(Operation.MoveSelection, destination, null, start, 0, selection: stacks);
	}

	private static bool ReadSelection(Job request, ZPackage packet)
	{
		int count = packet.ReadInt();
		if (count is < 1 or > StoragePage.Size || request.Source == null) return false;
		request.Slot = packet.ReadVector2i();
		request.Selection = new Pick[count];
		var seen = new HashSet<(ZDOID, Vector2i)>();
		var boxes = new List<LogisticsWorld.Box>();
		for (int i = 0; i < count; i++)
		{
			var id = packet.ReadZDOID();
			var slot = packet.ReadVector2i();
			if (id == request.Source.Record.m_uid || !seen.Add((id, slot))) return false;
			int index = boxes.FindIndex(box => box.Record.m_uid == id);
			if (index < 0)
			{
				var box = LogisticsWorld.FindBox(id);
				if (box == null) return false;
				index = boxes.Count;
				boxes.Add(box);
			}
			var item = ChestOrder.ReadItem(packet);
			if (item == null || item.m_shared.m_questItem) return false;
			request.Selection[i] = new Pick(index, slot, item);
		}
		request.Targets = boxes.ToArray();
		return true;
	}

	internal static bool Request(Operation operation, StockBox source, StockBox target, Vector2i slot, int amount,
		Vector2i? destination = null, string before = null, string after = null, List<Storage.SelectedStack> selection = null)
	{
		var net = ZNet.instance;
		if (!net || ZDOMan.instance == null || AwaitingResult || CoolingDown || operation is not (Operation.SortAll or Operation.Tidy) &&
			(!source || source.Direct && (operation != Operation.Unload || !LogisticsModule.IsStorage(source.Live)))) return false;
		var packet = Packet(operation);
		if (!Requests.TryIssue(out int requestId)) return false;
		packet.Write(requestId);
		packet.Write(source ? source.Id : ZDOID.None);
		if (operation == Operation.MoveSelection)
		{
			packet.Write(selection.Count);
			packet.Write(slot);
			try
			{
				foreach (var entry in selection)
				{
					packet.Write(entry.Box.Id);
					packet.Write(entry.Slot);
					ChestOrder.WriteItem(packet, entry.Item);
				}
			}
			catch (System.IO.InvalidDataException) { return false; }
		}
		if (operation is Operation.Move or Operation.Gather)
		{
			var item = ChestOrder.At(source.GetInventory(), slot);
			if (item == null || item.m_shared.m_questItem || item.m_equipped ||
				operation == Operation.Move && (amount < 1 || amount > item.m_stack || target == source) ||
				!target || target.Direct) return false;
			packet.Write(target.Id);
			packet.Write(slot);
			if (operation == Operation.Move) packet.Write(amount);
			try
			{
				ChestOrder.WriteItem(packet, item);
				// An ordinary Move still lets the server choose where the stack fits.
				// A drop pins both the destination cell and its expected contents.
				if (operation == Operation.Move && destination is Vector2i to)
				{
					if (!ChestOrder.Valid(target.GetInventory(), to)) return false;
					packet.Write(to);
					ChestOrder.WriteItem(packet, ChestOrder.At(target.GetInventory(), to));
				}
			}
			catch (System.IO.InvalidDataException) { return false; }
		}
		if (operation == Operation.Rename)
		{
			packet.Write(before);
			packet.Write(after);
		}
		if (Batch(operation) && !StoragePreferences.Write(packet, operation == Operation.Unload ? source.Live : null)) return false;
		if (packet.Size() > 16000) return false;
		var rpc = net.IsServer() ? null : net.GetServerPeer()?.m_rpc;
		if (!net.IsServer() && (rpc == null || !Connections.ContainsKey(rpc) || !rpc.IsConnected())) return false;
		nextRequest = Time.unscaledTime + .4f;
		// During the lease our own reserved chests temporarily fail Access.
		// Keep their page stable until the result, without retrying the write.
		waitingUntil = Time.unscaledTime + 4f;
		if (net.IsServer())
		{
			packet.SetPos(0);
			Receive(null, packet);
			return true;
		}
		rpc.Invoke(NetworkProtocol.Logistics, packet);
		return true;
	}

	private static bool Batch(Operation operation) =>
		operation is Operation.SortAll or Operation.Tidy or Operation.Gather or Operation.Unload;

	private static ZPackage Packet(Operation operation)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)operation);
		return packet;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !Settings.Ready || ZDOMan.instance == null || !ZNetScene.instance || packet == null ||
			packet.Size() > 16000 || rpc != null && !Connections.ContainsKey(rpc)) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			var operation = (Operation)packet.ReadByte();
			if (!net.IsServer())
			{
				if (rpc == null || net.GetServerPeer()?.m_rpc != rpc) return;
				if (operation == Operation.Result)
				{
					int moved = packet.ReadInt();
					bool renamed = packet.ReadBool();
					int count = packet.ReadInt();
					if (count < 0 || count > 12 || count > 0 && (moved <= 0 || renamed)) return;
					var ids = new ZDOID[count];
					for (int i = 0; i < count; ++i) ids[i] = packet.ReadZDOID();
					if (packet.GetPos() == packet.Size()) Notify(moved, renamed, ids);
				}
				else if (operation == Operation.Prepare) Prepare(packet);
				return;
			}
			if (operation is not (Operation.Move or Operation.Sort or Operation.SortAll or Operation.Unload or
				Operation.Gather or Operation.Tidy or Operation.Rename or Operation.MoveSelection)) return;
			var peer = PeerSession.GetClient(rpc);
			if (rpc != null && peer == null) return;
			int id = packet.ReadInt();
			if (id < 1 || rpc != null && !Connections[rpc].TryAccept(id)) return;
			long sender = rpc == null ? ZNet.GetUID() : peer.m_uid;
			if (Jobs.Any(job => job.Sender == sender && sender != 0)) { Reply(rpc, -1); return; }
			var sourceId = packet.ReadZDOID();
			if (sourceId.IsNone() != (operation is Operation.SortAll or Operation.Tidy)) { Reply(rpc, -1); return; }
			var source = sourceId.IsNone() ? null : LogisticsWorld.FindBox(sourceId);
			var request = new Job { Operation = operation, Sender = sender, Requester = rpc, Source = source };
			if (operation == Operation.MoveSelection && !ReadSelection(request, packet)) { Reply(rpc, -1); return; }
			if (operation is Operation.Move or Operation.Gather)
			{
				request.Targets = new[] { LogisticsWorld.FindBox(packet.ReadZDOID()) };
				request.Slot = packet.ReadVector2i();
				if (operation == Operation.Move) request.Amount = packet.ReadInt();
				request.Expected = ChestOrder.ReadItem(packet);
				if (operation == Operation.Move && packet.GetPos() < packet.Size())
				{
					request.Destination = packet.ReadVector2i();
					request.Other = ChestOrder.ReadItem(packet);
					if (request.Other?.m_shared.m_questItem == true) { Reply(rpc, -1); return; }
				}
				if (request.Expected == null || request.Expected.m_shared.m_questItem ||
					operation == Operation.Move && (request.Amount <= 0 || request.Amount > request.Expected.m_stack ||
					request.Targets[0]?.Record == source?.Record)) { Reply(rpc, -1); return; }
			}
			if (operation == Operation.Rename)
			{
				request.Before = packet.ReadString();
				request.After = packet.ReadString();
			}
			var skipped = new HashSet<ZDOID>();
			if (Batch(operation) && !StoragePreferences.Read(packet, skipped)) { Reply(rpc, -1); return; }
			if (packet.GetPos() != packet.Size() || !Authorized(request) ||
				operation == Operation.Gather && (skipped.Contains(sourceId) || skipped.Contains(request.Targets[0].Record.m_uid))) { Reply(rpc, -1); return; }
			if (operation == Operation.Unload)
				request.Targets = NearbyTargets(source.Position, LogisticsModule.CargoRange, request.User, source, 12, skipped);
			if (operation is Operation.SortAll or Operation.Tidy or Operation.Gather)
			{
				if (!WorldAccess.PlayerFor(sender, out _, out var position)) { Reply(rpc, -1); return; }
				var area = BaseDetection.At(position);
				var nearby = NearbyTargets(position, area.Reach, request.User, null, LogisticsModule.MaxWarehouse, skipped, area);
				// Pin the selected destination and source even if they are farther
				// away than the default cut-off. Each box must be leased only once.
				request.Targets = operation == Operation.Gather
					? request.Targets.Append(source).Concat(nearby).GroupBy(box => box.Record.m_uid)
						.Select(group => group.First()).Take(LogisticsModule.MaxWarehouse).ToArray()
					: nearby;
			}
			if (operation is Operation.Unload or Operation.SortAll or Operation.Tidy && request.Targets.Length == 0) Reply(rpc, 0);
			else if (!Start(request)) Reply(rpc, -1);
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(string.Format("Storage operation failed: {0}", error.Message));
		}
	}

	private static bool Authorized(Job job)
	{
		if (job.Operation == Operation.Ground)
		{
			var box = job.Targets[0];
			var item = LogisticsWorld.GroundItem(job.Drop);
			return LogisticsModule.GroundEnabled && item != null && LogisticsModule.AllowGround(item) &&
				box.CanAccess(job.User) && box.Idle &&
				GroundStorage.CanCollect(box, item, job.Drop.GetPosition()) &&
				WorldAccess.CanChange(job.Drop.GetPosition(), job.User);
		}

		if (!WorldAccess.PlayerFor(job.Sender, out job.User, out var position)) return false;
		if (job.Operation is not (Operation.SortAll or Operation.Tidy) &&
			(job.Source == null || !job.Source.CanAccess(job.User) || !job.Source.Idle))
			return false;
		if (job.Operation == Operation.Rename && (job.Source.Cargo ||
			!LogisticsModule.ValidRename(job.Source.Record, job.Before, job.After))) return false;
		if (job.Operation == Operation.Gather && (job.Source.Cargo || job.Targets.Any(box => box == null || box.Cargo)))
			return false;
		BaseCoverage area = null;
		if (job.Operation == Operation.Unload)
		{
			if (!LogisticsModule.CargoEnabled || !job.Source.Cargo ||
				job.Source.Record.GetLong(ZDOVars.s_user) != 0 ||
				!WorldAccess.Within(position, job.Source.Position, LogisticsModule.InteractionRange(job.Source.Prefab))) return false;
			position = job.Source.Position;
		}
		else
		{
			if (!LogisticsModule.Enabled) return false;
			area = BaseDetection.At(position);
			if (!area.Inside || job.Source != null && !area.Contains(job.Source.Position)) return false;
		}
		foreach (var target in job.Targets)
			if (target == null || !target.CanAccess(job.User) || !target.Idle ||
				job.Operation == Operation.Unload && target.Cargo && !ShipToCart(job.Source, target) ||
				!(area?.Contains(target.Position) ?? WorldAccess.Within(position, target.Position, LogisticsModule.CargoRange))) return false;
		return true;
	}

	private static bool ShipToCart(LogisticsWorld.Box source, LogisticsWorld.Box target) =>
		source != null && source.Prefab.GetComponentInParent<Ship>() &&
		(target.Prefab.m_wagon || target.Prefab.GetComponentInParent<Vagon>()) &&
		target.Record.GetLong(ZDOVars.s_user) == 0 && !target.Record.GetBool(ZDOVars.s_attachJointHash) &&
		!VehicleAccess.Busy(target.Record.m_uid);

	private static LogisticsWorld.Box[] NearbyTargets(Vector3 position, float radius, long user,
		LogisticsWorld.Box source, int limit, HashSet<ZDOID> skipped, BaseCoverage area = null)
	{
		return WorldSectors.Nearby(position, radius).Where(zdo => zdo != source?.Record && !skipped.Contains(zdo.m_uid) &&
			!Reserved(zdo) && (area != null || WorldAccess.Within(position, zdo.GetPosition(), radius + 6f)))
			.Select(LogisticsWorld.FindBox).Where(box => box != null && box.Idle && CanLease(box.Record) &&
				(!box.Cargo || ShipToCart(source, box)) && (area?.Contains(box.Position) ??
				WorldAccess.Within(position, box.Position, radius)) && box.CanAccess(user))
			.OrderByDescending(box => box.Cargo).ThenBy(box => (position - box.Position).sqrMagnitude).Take(limit).ToArray();
	}

	// A remote owner may still be applying a shared transfer before the
	// receipt reaches the server. Skip such candidates before taking the
	// batch limit. Explicit sources and destinations must still pass Start.
	private static bool CanLease(ZDO zdo, bool abandoned = false)
	{
		if (ChestRequests.Blocked(zdo) || ChestAuthority.InFlight(zdo.m_uid)) return false;
		if (zdo.IsOwner() || !zdo.HasOwner() || abandoned) return true;
		var rpc = ZNet.instance.GetPeer(zdo.GetOwner())?.m_rpc;
		return rpc != null && rpc.IsConnected() && Connections.ContainsKey(rpc);
	}

	internal static bool ScheduleMaterials(long sender, LogisticsWorld.Box[] targets, Func<bool> debit, Action<bool> complete)
	{
		if (targets.Length == 0 || Jobs.Any(job => job.Sender == sender)) return false;
		return Start(new Job { Sender = sender, Operation = Operation.Materials, Targets = targets,
			Debit = debit, Complete = complete });
	}

	// The line owns the station lease. Reuse the low-priority idle chest
	// handoff used for ground collection, without a player or a drop.
	internal static bool ScheduleAutomation(LogisticsWorld.Box box, Func<bool> commit, Action<bool> complete)
	{
		if (!session || !session.IsServer() || session != ZNet.instance || !box.Idle || Jobs.Count >= 12) return false;
		return Start(new Job { Operation = Operation.Ground, Targets = new[] { box },
			Debit = commit, Complete = complete });
	}

	private static bool Start(Job job)
	{
		if (Jobs.Count >= 24) return false;
		job.Stamp = lastStamp = Math.Max(lastStamp + 1, DateTime.UtcNow.Ticks);
		job.Deadline = Time.unscaledTime + 3f;
		var records = job.Targets.Select(box => box.Record).ToList();
		var source = job.Drop ?? job.Source?.Record;
		if (source != null && job.Operation != Operation.Gather) records.Insert(0, source);
		foreach (var zdo in records)
		{
			bool abandoned = job.Operation == Operation.Materials && ChestRequests.OwnerGone(zdo);
			if (!CanLease(zdo, abandoned) || job.Leases.Any(entry => entry.Zdo == zdo) ||
				job.Operation == Operation.Ground && !ResourceTurn.CanAutomate(zdo)) return false;
			job.Leases.Add(new LogisticsLease(zdo, abandoned));
		}

		foreach (var lease in job.Leases)
		{
			if (job.Operation != Operation.Ground) ResourceTurn.Manual(lease.Zdo);
			Reservations.Add(lease.Id, job);
			if (!lease.NeedsHandoff) continue;
			var packet = Packet(Operation.Prepare);
			packet.Write(job.Stamp);
			packet.Write(lease.Id);
			packet.Write(lease.Revision);
			packet.Write(job.Operation == Operation.Ground);
			packet.Write(job.Operation == Operation.Materials);
			ZNet.instance.GetPeer(lease.Owner)?.m_rpc?.Invoke(NetworkProtocol.Logistics, packet);
		}
		Jobs.Add(job);
		return true;
	}

	private static void Prepare(ZPackage packet)
	{
		long stamp = packet.ReadLong();
		var id = packet.ReadZDOID();
		int revision = packet.ReadInt();
		bool ground = packet.ReadBool();
		bool materials = packet.ReadBool();
		if (stamp <= 0 || packet.GetPos() != packet.Size()) return;
		var server = ZNet.instance.GetServerPeer();
		if (server == null || !server.IsReady() || server.m_uid == 0) return;
		var zdo = ZDOMan.instance.GetZDO(id);
		if (ChestRequests.Blocked(zdo) || !zdo.IsOwner() || zdo.OwnerRevision != revision) return;
		var box = LogisticsWorld.FindBox(zdo);
		if (materials)
		{
			if (ground || !CraftFromContainers.Enabled || box == null || !box.Available) return;
		}
		else if (box != null ? !box.Idle : !LogisticsModule.GroundEnabled || LogisticsWorld.GroundItem(zdo) == null) return;
		if (ground && !ResourceTurn.CanAutomate(zdo)) return;
		if (!ground) ResourceTurn.Manual(zdo);
		ClientLocks.Entries[id] = (stamp, Time.unscaledTime + 6);
		// Yield ownership in the same replicated update as the stamp. After
		// this point the former owner cannot emit newer native position or
		// inventory revisions over the server's incoming transaction.
		zdo.Set(SaveKeys.LogisticsLease, stamp);
		zdo.SetOwner(server.m_uid);
		ZDOMan.instance.ForceSendZDO(id);
	}

	private static void Finish(int index, int moved)
	{
		var job = Jobs[index];
		Jobs.RemoveAt(index);
		foreach (var lease in job.Leases)
		{
			Reservations.Remove(lease.Id);
			if (lease.Zdo != job.Drop) BaseStock.Mark(lease.Id);
			if (!lease.SameObject || !lease.Zdo.IsOwner()) continue;
			bool handedOver = lease.HandedOver(job.Stamp);
			ClearStamp(lease.Zdo, job.Stamp);
			if (lease.Zdo == job.Drop && LogisticsWorld.GroundItem(job.Drop) == null) continue;
			// Hand the fresh result back to the previous legitimate simulation
			// peer. An off-zone dedicated server would otherwise own an object
			// it cannot instantiate to answer vanilla interaction RPCs.
			if (handedOver && lease.Owner != 0 && lease.Owner != ZNet.GetUID() &&
				ZNet.instance.GetPeer(lease.Owner) is ZNetPeer owner && owner.IsReady())
			{
				lease.Zdo.SetOwner(lease.Owner);
				ZDOMan.instance.ForceSendZDO(lease.Owner, lease.Id);
			}
			ZDOMan.instance.ForceSendZDO(lease.Id);
		}
		if (job.Complete != null) job.Complete(moved > 0);
		else if (job.Operation != Operation.Ground) Reply(job.Requester, moved, job);
	}

	private static void Reply(ZRpc rpc, int moved, Job job = null)
	{
		bool renamed = moved > 0 && job?.Operation == Operation.Rename;
		var ids = moved > 0 && job?.Operation == Operation.Unload
			? job.Targets.Where(box => box.Changed).Select(box => box.Record.m_uid).ToArray() : Array.Empty<ZDOID>();
		if (rpc == null) { Notify(moved, renamed, ids); return; }
		if (!rpc.IsConnected()) return;
		var packet = Packet(Operation.Result);
		packet.Write(moved);
		packet.Write(renamed);
		packet.Write(ids.Length);
		foreach (var id in ids) packet.Write(id);
		rpc.Invoke(NetworkProtocol.Logistics, packet);
	}

	private static void Notify(int moved, bool renamed, ZDOID[] ids)
	{
		waitingUntil = 0;
		if (!Player.m_localPlayer) return;
		foreach (var id in ids) CargoExtras.Highlight(id);
		if (!NearbyStorageWindow.IsOpen && Time.unscaledTime < nextNotice) return;
		nextNotice = Time.unscaledTime + .5f;
		NearbyStorageWindow.Notify(moved < 0 ? Loc.T("logistics.rejected") :
			renamed ? Loc.T("logistics.renamed") : moved == 0 ? Loc.T("logistics.no_move") : Loc.T("logistics.changed", moved));
	}

	private sealed class GroundScan
	{
		internal readonly LogisticsWorld.PollAreas Areas = new();
		internal readonly Dictionary<ZDOID, ZDO> Records = new();
		internal readonly List<ZDO> Drops = new();
		internal readonly List<(LogisticsWorld.Box Box, float Distance, int Order)> Targets = new();
	}

	private static GroundScan ground;
	private static bool collecting;

	private static void CollectGround()
	{
		if (Jobs.Count >= 16 || collecting) return;
		using var sample = PerformanceMetrics.Measure(WorkKind.Ground);
		var scan = ground ??= new GroundScan();
		collecting = true;
		try { CollectGround(scan); }
		finally
		{
			if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Ground, 0, pending: Jobs.Count);
			scan.Areas.Clear();
			scan.Records.Clear();
			scan.Drops.Clear();
			scan.Targets.Clear();
			collecting = false;
		}
	}

	private static void CollectGround(GroundScan batch)
	{
		var peers = ZNet.instance.GetPeers();
		float scan = Math.Max(40f, GroundStorage.SearchRange);
		var records = batch.Records;
		if (ItemDrop.s_instances != null)
			foreach (var drop in ItemDrop.s_instances)
				if (drop && drop.m_nview && drop.m_nview.IsValid())
					records[drop.m_nview.GetZDO().m_uid] = drop.m_nview.GetZDO();
		foreach (var peer in peers)
		{
			if (!peer.IsReady() || !WorldAccess.PlayerFor(peer.m_uid, out _, out var position)) continue;
			foreach (var obj in batch.Areas.Read(position, scan))
				if (WorldAccess.Within(position, obj.GetPosition(), scan) &&
					obj.GetByteArray(ZDOVars.s_itemData) is { Length: > 2 }) records[obj.m_uid] = obj;
		}
		var drops = batch.Drops;
		foreach (var record in records.Values) drops.Add(record);
		if (drops.Count == 0) return;
		int count = Math.Min(32, drops.Count);
		if (groundIndex >= drops.Count) groundIndex = 0;
		for (int i = 0; i < count && Jobs.Count < 16; ++i)
		{
			var drop = drops[groundIndex];
			groundIndex = (groundIndex + 1) % drops.Count;
			if (!drop.IsValid() || Reserved(drop) || LogisticsWorld.GroundItem(drop) is not Item item || !LogisticsModule.AllowGround(item)) continue;
			var point = drop.GetPosition();
			var targets = batch.Targets;
			targets.Clear();
			float radius = GroundStorage.SearchRange;
			foreach (var record in batch.Areas.Read(point, radius, storageOnly: true))
			{
				if (!record.IsValid() || record.GetLong(ZDOVars.s_creator) == 0 || Reserved(record) ||
					!WorldAccess.Within(point, record.GetPosition(), radius + 6f)) continue;
				var box = LogisticsWorld.FindBox(record);
				if (box == null || box.Cargo || !box.Idle || !GroundStorage.CanCollect(box, item, point)) continue;
				targets.Add((box, (box.Position - point).sqrMagnitude, targets.Count));
			}
			targets.Sort(static (a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
			foreach (var candidate in targets)
			{
				var target = candidate.Box;
				// A full or restricted chest must not keep winning the lease on every poll.
				if (!LogisticsInventory.CanCollect(target, item)) continue;
				var job = new Job { Operation = Operation.Ground, User = target.Record.GetLong(ZDOVars.s_creator),
					Drop = drop, Targets = new[] { target } };
				if (Authorized(job) && Start(job)) break;
			}
		}
	}
}
