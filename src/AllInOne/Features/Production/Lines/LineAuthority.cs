using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static partial class LineDispatch
{
    // Ownership handoff follows the warehouse protocol. No RPC contains an item,
    // quantity or destination. Replays can only ask to process the current outbox.
    private static readonly PeerChannel<(int Requests, float Until)> Channel = new(
        NetworkProtocol.LineDispatch, Request, NetworkProtocol.LinePrepare, ReceiveLease);
    private static readonly List<Job> Jobs = new();
    private static readonly HashSet<ZDOID> Busy = new();
    private static readonly Dictionary<ZDOID, float> Unavailable = new();
    private static long serial;
    internal static bool Reserved(ZDO record) => Busy.Contains(record.m_uid);

    private sealed class Lease(ZDO z)
    {
        internal readonly ZDO Record = z;
        internal readonly ZDOID Id = z.m_uid;
        internal readonly long Owner = z.GetOwner();
        internal readonly int Revision = z.OwnerRevision;
        internal readonly int Rules = StationState.Revision(z);

        internal bool Current(long stamp)
        {
            if (!Record.IsValid() || Record.m_uid != Id || StationState.Revision(Record) != Rules) return false;
            if (Record.OwnerRevision == Revision && Record.GetOwner() == Owner) return true;
            return Record.IsOwner() && Record.OwnerRevision == unchecked((ushort)(Revision + 1)) &&
                Record.GetLong(SaveKeys.StationLease) == stamp;
        }

        internal void Return(long stamp)
        {
            Busy.Remove(Id);
            if (!Record.IsValid() || Record.m_uid != Id || !Record.IsOwner()) return;
            if (Record.GetLong(SaveKeys.StationLease) == stamp)
            {
                Record.Set(SaveKeys.StationLease, 0L);
                if (Owner != ZNet.GetUID() && PeerSession.GetClient(Owner) != null)
                {
                    Record.SetOwner(Owner);
                    ZDOMan.instance.ForceSendZDO(Owner, Id);
                }
            }
            ZDOMan.instance.ForceSendZDO(Id);
        }
    }

    private sealed class Job(ZDO source, ZDO target, long stamp, LineCargo.Lot lot, int amount, int next)
    {
        internal readonly Lease Source = new(source);
        internal readonly Lease Target = target == null ? null : new(target);
        internal readonly long Stamp = stamp;
        internal readonly LineCargo.Lot Offered = lot;
        internal readonly int Version = LineGraph.Version;
        internal readonly int Amount = amount;
        internal readonly int Next = next;
        internal readonly float Deadline = Time.unscaledTime + 3f;
    }

    private static void ClearJobs()
    {
        Channel.Clear();
        Jobs.Clear();
        Busy.Clear();
        Unavailable.Clear();
        Groups.Clear();
        RouteIndex.Clear();
        nextIndex = 0;
    }

    // Cache connectivity only. A shared producer owns exactly one outbox and
    // serves each target at most once per dispatch, even across multiple lines.
    private sealed class Route
    {
        internal readonly List<ZDOID> Targets = new();
        internal LineMode Mode;
        internal int Next;
    }

    private static readonly Dictionary<ZDOID, Route> RouteIndex = new();
    private static int routeVersion;

    private static Route Routes(ZDOID source)
    {
        if (routeVersion != LineGraph.Version)
        {
            RouteIndex.Clear();
            routeVersion = LineGraph.Version;
        }
        if (RouteIndex.TryGetValue(source, out var route)) return route;
        route = new Route();
        var seen = new HashSet<ZDOID>();
        foreach (var plan in LineGraph.At(source))
        {
            if (plan.Paused) continue;
            foreach (var edge in plan.Links)
            {
                if (edge.From != source || LineGraph.IsBox(edge.To) || !seen.Add(edge.To)) continue;
                if (route.Targets.Count == 0) route.Mode = plan.Mode;
                route.Targets.Add(edge.To);
            }
        }
        RouteIndex.Add(source, route);
        return route;
    }

    private static void Request(ZRpc rpc, ZPackage packet)
    {
        var peer = PeerSession.GetClient(rpc);
        if (peer == null || ZDOMan.instance == null || packet?.Size() != 20 || !NetworkProtocol.TryReadHeader(packet)) return;
        var state = Channel[rpc];
        if (Time.unscaledTime >= state.Until) state = (0, Time.unscaledTime + 1);
        if (state.Requests >= 80) return;
        Channel[rpc] = (state.Requests + 1, state.Until);
        if (packet.GetPos() != sizeof(int) || !LineNetwork.TryReadNode(packet, out var id)) return;
        var z = ZDOMan.instance.GetZDO(id);
        if (z != null && z.IsValid() && z.GetOwner() == peer.m_uid && z.OwnerRevision == packet.ReadInt())
            StartJob(z);
    }

    // Index just the requested sector neighbourhood once per burst, including
    // zones simulated on other peers. Recheck names, ownership and access live.
    private static readonly Dictionary<string, List<ZDOID>> Groups = new(StringComparer.OrdinalIgnoreCase);
    private static Vector2s indexedSector;
    private static float nextIndex;
    private static int indexedExtent;

    private static List<ZDOID> Candidates(Vector3 origin, string name)
    {
        var sector = ZoneSystem.GetZone(origin);
        int extent = WorldSectors.Extent(LineSettings.Range.Value);
        if (nextIndex <= Time.unscaledTime || !indexedSector.Equals(sector) || extent != indexedExtent)
        {
            Groups.Clear();
            indexedSector = sector;
            indexedExtent = extent;
            nextIndex = Time.unscaledTime + .5f;
            foreach (var z in WorldSectors.Nearby(origin, LineSettings.Range.Value))
            {
                if (!z.IsValid()) continue;
                var label = z.GetString(SaveKeys.StationName);
                if (label.Length == 0) continue;
                if (!Groups.TryGetValue(label, out var ids)) Groups[label] = ids = new();
                ids.Add(z.m_uid);
            }
        }
        return Groups.TryGetValue(name, out var matches) ? matches : null;
    }

    internal static bool SameBase(ZDO a, ZDO b, BaseCoverage area) => a.m_uid != b.m_uid &&
        WorldAccess.Within(a.GetPosition(), b.GetPosition(), LineSettings.Range.Value) &&
        area.Contains(b.GetPosition());

    private static bool Permitted(ZDO source, ZDO target)
    {
        long sender = source.GetLong(ZDOVars.s_creator), receiver = target.GetLong(ZDOVars.s_creator);
        return sender != 0 && receiver != 0 && WorldAccess.CanChange(source, sender) && WorldAccess.CanChange(target, sender) &&
            (sender == receiver || WorldAccess.CanChange(target, receiver) && WorldAccess.CanChange(source, receiver));
    }

    private static bool Linked(ZDO a, ZDO b, LineCargo.Lot lot, BaseCoverage area) =>
        !StationState.Paused(b) && SameBase(a, b, area) &&
        (lot.Target == LineCargo.Graph ||
         string.Equals(lot.Target, b.GetString(SaveKeys.StationName), StringComparison.OrdinalIgnoreCase));

    private static void StartJob(ZDO source)
    {
        if (!LineSettings.Active || !LineNetwork.Ready || Jobs.Count >= 24 || Busy.Contains(source.m_uid) ||
            !ZNetScene.instance || !ObjectDB.instance || !ZoneSystem.instance || !ResourceTurn.CanAutomate(source) ||
            source.GetByteArray(Output) is not { Length: > 0 } bytes ||
            LineCargo.Read(bytes)?.Head is not { } lot || lot.Target.Length == 0 ||
            Destination(source) != lot.Target || StationState.Paused(source)) return;
        var station = LinePorts.Station(source);
        var prefab = ObjectDB.instance.GetItemPrefab(lot.Item);
        if (!station || !prefab || !prefab.TryGetComponent(out ItemDrop item)) return;
        ZDO best = null;
        int held = 0, capacity = 0;
        long sumHeld = 0, sumCapacity = 0;
        int next = 0;
        float distance = float.MaxValue;
        bool pending = false;
        var route = lot.Target == LineCargo.Graph ? Routes(source.m_uid) : null;
        bool balance = route == null ? LineSettings.Split.Value : route.Mode == LineMode.Balanced;
        if (LinePorts.Allowed(station, AutomationAction.Output) && LinePorts.CanProduce(station, source, item) &&
            (route?.Targets ?? Candidates(source.GetPosition(), lot.Target)) is { } candidates)
        {
            var area = BaseDetection.MembershipAt(source.GetPosition());
            for (int i = 0; i < candidates.Count; ++i)
            {
                int index = route?.Mode == LineMode.Ordered ? (route.Next + i) % candidates.Count : i;
                var id = candidates[index];
                var z = ZDOMan.instance.GetZDO(id);
                if (z == null || !z.IsValid() || !z.HasOwner() || !Linked(source, z, lot, area) ||
                    Unavailable.TryGetValue(id, out var until) && until > Time.unscaledTime) continue;
                if (Busy.Contains(id)) { pending = true; continue; }
                if (!ResourceTurn.CanAutomate(z)) continue;
                var target = LinePorts.Station(z);
                var port = LinePorts.Intake.Probe(target, z, item);
                float d = (source.GetPosition() - z.GetPosition()).sqrMagnitude;
                if (port.Held < 0 || port.Held >= port.Limit || !Permitted(source, z)) continue;
                if (z.IsOwner() && !SimulationReady(z)) continue;
                sumHeld += port.Held;
                sumCapacity += port.Limit;
                if (balance ? !LineCargo.Prefer(port.Held, port.Limit, d, held, capacity, distance) : d >= distance) continue;
                best = z;
                distance = d;
                held = port.Held;
                capacity = port.Limit;
                next = (index + 1) % candidates.Count;
                if (route != null && !balance) break;
            }
        }
        if (best == null && pending) return;
        serial = Math.Max(serial + 1, DateTime.UtcNow.Ticks);
        int amount = route != null && balance ? LineCargo.Share(lot.Amount, held, capacity, sumHeld, sumCapacity) : lot.Amount;
        var job = new Job(source, best, serial, lot, amount, next);
        if (!Available(job.Source) || job.Target != null && !Available(job.Target)) return;
        Jobs.Add(job);
        Acquire(job.Source, job.Stamp, false);
        if (job.Target != null) Acquire(job.Target, job.Stamp, true);
    }

    private static bool Available(Lease lease) => lease.Record.IsOwner() ||
        PeerSession.GetClient(lease.Owner)?.m_rpc is { } rpc && Channel.ContainsKey(rpc);

    private static void Acquire(Lease lease, long stamp, bool intake)
    {
        Busy.Add(lease.Id);
        if (lease.Record.IsOwner()) return;
        var packet = NetworkProtocol.CreatePacket();
        packet.Write(lease.Id);
        packet.Write(lease.Revision);
        packet.Write(stamp);
        packet.Write(intake);
        PeerSession.GetClient(lease.Owner)?.m_rpc.Invoke(NetworkProtocol.LinePrepare, packet);
    }

    private static bool SimulationReady(ZDO z)
    {
        var live = ZNetScene.instance.FindInstance(z.m_uid);
        if (!live || !live.TryGetComponent(out Piece piece) || !live.TryGetComponent(out ZNetView view) ||
            !view.IsValid() || view.GetZDO() != z) return false;
        var station = PreviewRules.Station(piece);
        return station && LinePorts.Ready(station, z);
    }

    private static void ReceiveLease(ZRpc rpc, ZPackage packet)
    {
        var server = ZNet.instance.GetServerPeer();
        if (!LineSettings.Active || !LineNetwork.Ready || ZNet.instance.IsServer() || server?.m_rpc != rpc || ZDOMan.instance == null ||
            !ZNetScene.instance || packet?.Size() != 29 || !NetworkProtocol.TryReadHeader(packet)) return;
        var z = ZDOMan.instance.GetZDO(packet.ReadZDOID());
        int revision = packet.ReadInt();
        long stamp = packet.ReadLong();
        bool intake = packet.ReadBool();
        if (stamp <= 0 || z == null || !z.IsValid() || !z.IsOwner() || z.OwnerRevision != revision ||
            !ResourceTurn.CanAutomate(z) || StationState.Paused(z) || !LinePorts.Station(z) ||
            (intake ? !SimulationReady(z) : z.GetByteArray(Output) is not { Length: > 0 })) return;
        z.Set(SaveKeys.StationLease, stamp);
        z.SetOwner(server.m_uid);
        ZDOMan.instance.ForceSendZDO(z.m_uid);
    }

    private static void FinishJobs(float now)
    {
        for (int i = Jobs.Count - 1; i >= 0; --i)
        {
            var job = Jobs[i];
            var a = job.Source;
            var b = job.Target;
            bool current = a.Current(job.Stamp) && (b == null || b.Current(job.Stamp));
            if (current && now < job.Deadline && (!a.Record.IsOwner() || b != null && !b.Record.IsOwner())) continue;
            Jobs.RemoveAt(i);
            try
            {
                if (current && now < job.Deadline) Commit(a.Record, b?.Record, job);
                else if (b != null && b.Record.IsValid() && b.Record.m_uid == b.Id && !b.Record.IsOwner() && now >= job.Deadline)
                {
                    if (Unavailable.Count >= 256) Unavailable.Clear();
                    Unavailable[b.Id] = now + 5f;
                }
            }
            catch (Exception e) { AllInOnePlugin.Log.LogError("Station transfer failed: " + e); }
            finally
            {
                a.Return(job.Stamp);
                b?.Return(job.Stamp);
            }
        }
    }

    // Both records are server-owned on the Unity thread. Never invoke an
    // inventory callback, send a spawn RPC or wait for a reply between writes.
    private static void Commit(ZDO source, ZDO target, Job job)
    {
        var offered = job.Offered;
        if (!LineSettings.Active || !LineNetwork.Ready || job.Version != LineGraph.Version ||
            !source.IsOwner() || !ResourceTurn.CanAutomate(source) ||
            LineCargo.Read(source.GetByteArray(Output)) is not { Head: { } lot } cargo || lot.Target.Length == 0 ||
            lot.Target != offered.Target || lot.Item != offered.Item || lot.Marked != offered.Marked ||
            Destination(source) != lot.Target || StationState.Paused(source)) return;
        if (target == null)
        {
            lot.Target = "";
            source.Set(Output, cargo.Pack());
            return;
        }
        if (!target.IsOwner() || !ResourceTurn.CanAutomate(target) ||
            lot.Target == LineCargo.Graph && !LineGraph.Connected(source.m_uid, target.m_uid) ||
            !Linked(source, target, lot, BaseDetection.MembershipAt(source.GetPosition())) || !Permitted(source, target)) return;
        var station = LinePorts.Station(source);
        var receiver = LinePorts.Station(target);
        var prefab = ObjectDB.instance.GetItemPrefab(lot.Item);
        if (!prefab || !prefab.TryGetComponent(out ItemDrop item) ||
            !LinePorts.Allowed(station, AutomationAction.Output) || !LinePorts.CanProduce(station, source, item)) return;
        if (ZNetScene.instance.FindInstance(target.m_uid) && !SimulationReady(target)) return;
        var port = LinePorts.Intake.Probe(receiver, target, item);
        int moved = port.Commit(receiver, target, item, Math.Min(lot.Amount, job.Amount), lot.Marked);
        if (moved <= 0) return;
        cargo.Debit(moved);
        if (lot.Target != LineCargo.Graph && !LineSettings.Split.Value && lot.Amount > 0) lot.Target = "";
        source.Set(Output, cargo.Pack());
        if (lot.Target == LineCargo.Graph) Routes(source.m_uid).Next = job.Next;
    }
}
