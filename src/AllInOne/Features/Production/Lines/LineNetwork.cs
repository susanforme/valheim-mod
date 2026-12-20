using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne.Logistics;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// Each edit replaces one versioned plan, never an item or a station inventory.
// Only the server touches disk. Late joiners receive the current snapshot, then
// ordered deltas. A gap invalidates the graph until the next full snapshot.
internal static class LineNetwork
{
    internal const int MaxPlans = 1024;
    private const int MaxSnapshot = 768 * 1024;
    private enum Op : byte { Sync, Save, Delete, Denied, Failed }
    private sealed class Peer
    {
        internal float NextEdit, NextSync;
        internal long LastToken;
    }

    private static readonly PeerChannel<Peer> Channel = new(NetworkProtocol.LineEdit, Request,
        NetworkProtocol.LineState, Receive);
    private static readonly HashSet<ZDOID> Destroyed = new();
    private static ZNet net;
    private static ZDOMan objects;
    private static ZRpc server;
    private static long world, token;
    private static float refresh, warnAfter;
    private static bool warned;
    private static ZPackage snapshot;
    internal static long Revision { get; private set; }
    internal static bool Ready => Revision != 0 && PeerSession.Current && ReferenceEquals(net, ZNet.instance)
        && ReferenceEquals(objects, ZDOMan.instance) && (net.IsServer() || server != null &&
            ReferenceEquals(server, net.GetServerPeer()?.m_rpc) && Channel.ContainsKey(server));

    internal static void Reset()
    {
        if (objects != null) objects.m_onZDODestroyed -= Removed;
        Channel.Clear();
        Destroyed.Clear();
        snapshot = null;
        users = null;
        net = null;
        server = null;
        objects = null;
        world = Revision = token = 0;
        refresh = warnAfter = 0;
        warned = false;
        LineGraph.Replace(null);
    }

    internal static void Tick()
    {
        if (!ReferenceEquals(net, null) && (!PeerSession.Current || !ReferenceEquals(net, ZNet.instance) ||
            !ReferenceEquals(objects, ZDOMan.instance) ||
            !net.IsServer() && !ReferenceEquals(server, net.GetServerPeer()?.m_rpc))) Reset();
        if (!PeerSession.Current || !Settings.Ready || !ZNetScene.instance ||
            !ZoneSystem.instance || ZDOMan.instance == null || !ObjectDB.instance ||
            ZNet.instance.IsServer() && ZNet.instance.GetWorldName() == null) return;
        float now = Time.unscaledTime;
        if (!net)
        {
            net = ZNet.instance;
            objects = ZDOMan.instance;
            if (net.IsServer())
            {
                world = net.GetWorldUID();
                objects.m_onZDODestroyed += Removed;
            }
            else server = net.GetServerPeer()?.m_rpc;
            warnAfter = now + 6f;
        }
        Channel.Activate();
        if (net.IsServer())
        {
            if (Revision == 0 && now >= refresh)
            {
                refresh = now + 30;
                try
                {
                    var plans = LineStorage.Load(world);
                    snapshot = Snapshot(plans, 1);
                    LineGraph.Replace(plans);
                    Revision = 1;
                }
                catch (Exception error) { AllInOnePlugin.Log.LogError("Could not load production lines: " + error); }
            }
            if (Revision != 0 && Destroyed.Count != 0 && now >= refresh)
            {
                refresh = now + 1;
                Prune();
            }
        }
        else if (server != null && Channel.ContainsKey(server) && now >= refresh)
        {
            // The tiny revision probe also recovers replies lost while settings reload.
            refresh = now + (Ready ? 15 : 2);
            server.Invoke(NetworkProtocol.LineEdit, Packet(Op.Sync, Revision));
        }
        if (LineSettings.Active && !Ready && now > warnAfter && !warned && !Settings.Dedicated && Player.m_localPlayer)
        {
            warned = true;
            Notify("line.syncFailed");
        }
    }

    private static void Removed(ZDO z)
    {
        if (!LineGraph.References(z.m_uid)) return;
        Destroyed.Add(z.m_uid);
        refresh = 0;
    }

    // MoveAuthority calls this only after the server observes the owner's
    // completed move. Runtime edges keep using the same ZDOID.
    internal static void Moved(ZDO record)
    {
        if (!Ready || !net.IsServer() || Destroyed.Count > 0 || !LineGraph.References(record.m_uid)) return;
        try { LineStorage.Save(world, LineGraph.Plans); }
        catch (Exception error) { AllInOnePlugin.Log.LogError("Could not persist moved production line member: " + error); }
    }

    private static void Prune()
    {
        var plans = new List<LinePlan>(LineGraph.Plans.Count);
        foreach (var plan in LineGraph.Plans)
        {
            if (plan.Empty && Destroyed.Contains(plan.Anchor)) continue;
            if (!plan.Nodes.Exists(Destroyed.Contains)) { plans.Add(plan); continue; }
            var copy = plan.Copy();
            LineStorage.RemoveMissing(copy, Destroyed.Contains);
            copy.Revision++;
            if (copy.Nodes.Count != 0) plans.Add(copy);
        }
        if (Publish(plans, null)) Destroyed.Clear();
    }

    private static ZPackage Packet(Op op, long revision)
    {
        var packet = NetworkProtocol.CreatePacket();
        packet.Write((byte)op);
        packet.Write(revision);
        return packet;
    }

    private static ZPackage Snapshot(IReadOnlyList<LinePlan> plans, long revision)
    {
        var packet = Packet(Op.Sync, revision);
        packet.Write(plans.Count);
        foreach (var plan in plans) plan.Write(packet);
        if (packet.Size() > MaxSnapshot) throw new InvalidDataException("Production line snapshot limit exceeded");
        return packet;
    }

    internal static bool Submit(LinePlan plan, bool delete, out bool oversized)
    {
        oversized = false;
        if (!Ready || !LineSettings.Active || plan == null || !plan.Valid()) return false;
        var packet = Packet(delete ? Op.Delete : Op.Save, Revision);
        packet.Write(++token);
        plan.WriteEdit(packet, delete);
        if (packet.Size() > LinePlan.MaxEdit)
        {
            oversized = true;
            return false;
        }
        if (net.IsServer()) return Apply(ZNet.GetUID(), plan, delete);
        server.Invoke(NetworkProtocol.LineEdit, packet);
        return true;
    }

    private static void Request(ZRpc rpc, ZPackage packet)
    {
        var peer = PeerSession.GetClient(rpc);
        if (peer == null || packet == null || packet.Size() is < 13 or > LinePlan.MaxEdit ||
            !NetworkProtocol.TryReadHeader(packet)) return;
        var state = Channel[rpc];
        var op = (Op)packet.ReadByte();
        long seen = packet.ReadLong();
        float now = Time.unscaledTime;
        if (op == Op.Sync)
        {
            if (now < state.NextSync || packet.Size() != 13) return;
            state.NextSync = now + 1;
            if (!Ready || seen != Revision)
                rpc.Invoke(NetworkProtocol.LineState, Ready ? snapshot : Packet(Op.Failed, 0));
            return;
        }
        if (op is not (Op.Save or Op.Delete) || packet.Size() < 21) return;
        long sequence = packet.ReadLong();
        if (sequence <= state.LastToken) return;
        state.LastToken = sequence;
        if (now >= state.NextEdit && Ready && seen == Revision && LineSettings.Active)
        {
            state.NextEdit = now + .12f;
            try
            {
                var plan = LinePlan.Read(packet, KnownNode);
                if (plan != null && packet.GetPos() == packet.Size() && Apply(peer.m_uid, plan, op == Op.Delete)) return;
            }
            catch (Exception e) when (Malformed(e)) { }
        }
        rpc.Invoke(NetworkProtocol.LineState, Packet(Op.Denied, Revision));
    }

    // ZPackage.ReadZDOID normally interns *any* supplied 64-bit user ID into
    // the world's 16-bit key table. An existing node can only use a known key.
    private static List<long> users;
    internal static bool TryReadNode(ZPackage packet, out ZDOID id)
    {
        id = default;
        if (packet == null || packet.Size() - packet.GetPos() < 12) return false;
        try { id = KnownNode(packet); return id != default; }
        catch (Exception e) when (Malformed(e)) { return false; }
    }

    private static ZDOID KnownNode(ZPackage data)
    {
        long user = data.ReadLong();
        users ??= AccessTools.Field(typeof(ZDOID), "m_userIDs")?.GetValue(null) as List<long>;
        if (users == null || !users.Contains(user)) throw new InvalidDataException("Unknown ZDO user");
        return new ZDOID(user, data.ReadUInt());
    }

    private static bool Malformed(Exception e) =>
        e is IOException or InvalidDataException or FormatException or ArgumentException or OverflowException;

    private static bool Apply(long sender, LinePlan plan, bool delete)
    {
        if (Destroyed.Count != 0 || !LineSettings.Active || !WorldAccess.PlayerFor(sender, out var user, out var position))
            return false;
        var plans = new List<LinePlan>(LineGraph.Plans);
        int index = plans.FindIndex(p => p.Id == plan.Id);
        var old = index >= 0 ? plans[index] : null;
        if (old == null && (delete || plans.Count >= MaxPlans) || plan.Revision != (old?.Revision ?? 0) ||
            !CanEdit(user, position, old, delete ? null : plan)) return false;
        if (delete) plans.RemoveAt(index);
        else
        {
            plan = plan.Copy();
            ++plan.Revision;
            if (index < 0) plans.Add(plan);
            else plans[index] = plan;
        }
        var packet = Packet(delete ? Op.Delete : Op.Save, Revision + 1);
        if (delete) packet.Write(plan.Id);
        else plan.Write(packet);
        return Publish(plans, packet);
    }

    private static bool CanEdit(long user, Vector3 position, LinePlan old, LinePlan next)
    {
        var area = BaseDetection.MembershipAt(position);
        if (!area.Inside) return false;
        bool Bench(ZDOID id)
        {
            var z = objects.GetZDO(id);
            return BaseDetection.IsBench(z) && z.GetLong(ZDOVars.s_creator) != 0 &&
                area.Contains(z.GetPosition()) && WorldAccess.CanChange(z, user);
        }
        if (old is { Empty: true } && !Bench(old.Anchor) ||
            next is { Empty: true } && !Bench(next.Anchor)) return false;
        var devices = new Dictionary<ZDOID, Component>();
        // Validate removed members too. Otherwise an attacker could delete an
        // inaccessible line simply by replacing it with a single local object.
        bool Member(ZDOID id)
        {
            if (devices.ContainsKey(id)) return true;
            var z = objects.GetZDO(id);
            if (z == null || !z.IsValid() || z.GetLong(ZDOVars.s_creator) == 0 ||
                !area.Contains(z.GetPosition()) || !WorldAccess.CanChange(z, user)) return false;
            var station = LinePorts.Station(z);
            if (!station)
            {
                var box = LogisticsWorld.FindBox(z);
                if (box == null || box.Cargo || !box.CanAccess(user)) return false;
            }
            devices[id] = station;
            return true;
        }
        if (old != null && !old.Nodes.TrueForAll(Member))
            return next != null && DetachLocal(old, next, area, Member);
        if (next == null) return true;
        foreach (var id in next.Nodes)
        {
            if (!Member(id)) return false;
            var rule = next.Box(id);
            if ((rule == null) != (bool)devices[id]) return false;
            if (rule != null)
            {
                foreach (var item in rule.Items)
                    if (!ObjectDB.instance.GetItemPrefab(item)) return false;
            }
            else if (old?.Nodes.Contains(id) != true && !PreviewRules.Supported(devices[id])) return false;
        }
        var existing = old == null ? null : new HashSet<LineLink>(old.Links);
        foreach (var edge in next.Links)
        {
            if (existing?.Contains(edge) == true) continue;
            var a = objects.GetZDO(edge.From);
            var b = objects.GetZDO(edge.To);
            if (!LineDispatch.SameBase(a, b, area)) return false;
            var source = devices[edge.From];
            var target = devices[edge.To];
            if (!target ? !LinePorts.Allowed(source, AutomationAction.Output) :
                !source ? !LinePorts.Allowed(target, AutomationAction.Input) && !LinePorts.Allowed(target, AutomationAction.Fuel) :
                !LinePorts.Compatible(source, a, target, b)) return false;
        }
        return true;
    }

    // Removing the connecting workbench can split a base. Permit a local owner
    // to detach one accessible member, without editing the remote fragment.
    private static bool DetachLocal(LinePlan old, LinePlan next, BaseCoverage area, Predicate<ZDOID> member)
    {
        if (next.Nodes.Count != old.Nodes.Count - 1 || next.Name != old.Name || next.Paused != old.Paused ||
            next.Mode != old.Mode) return false;
        var removed = old.Nodes.Find(id => !next.Nodes.Contains(id));
        if (removed == default || !member(removed)) return false;
        bool split = false;
        foreach (var id in old.Nodes)
        {
            var z = objects.GetZDO(id);
            if (z == null || !z.IsValid()) return false;
            if (!area.Contains(z.GetPosition())) split = true;
            else if (!member(id)) return false;
        }
        if (!split) return false;
        var expected = old.Copy();
        LineStorage.RemoveMissing(expected, id => id == removed);
        if (expected.Anchor != next.Anchor || !expected.Nodes.SequenceEqual(next.Nodes) ||
            !expected.Links.SequenceEqual(next.Links) || expected.Boxes.Count != next.Boxes.Count) return false;
        foreach (var box in expected.Boxes)
        {
            var changed = next.Box(box.Id);
            if (changed == null || box.Input != changed.Input || box.Output != changed.Output ||
                box.Reserve != changed.Reserve || box.Item != changed.Item) return false;
        }
        return true;
    }

    private static bool Publish(List<LinePlan> plans, ZPackage delta)
    {
        try
        {
            var next = Snapshot(plans, Revision + 1);
            LineStorage.Save(world, plans);
            snapshot = next;
        }
        catch (Exception error)
        {
            AllInOnePlugin.Log.LogError("Could not save production lines: " + error);
            return false;
        }
        LineGraph.Replace(plans);
        ++Revision;
        foreach (var rpc in Channel.Entries.Keys)
        {
            if (PeerSession.GetClient(rpc) == null) continue;
            try { rpc.Invoke(NetworkProtocol.LineState, delta ?? snapshot); }
            catch (Exception error) { AllInOnePlugin.Log.LogWarning("Could not send production lines: " + error.Message); }
        }
        return true;
    }

    private static void Receive(ZRpc rpc, ZPackage packet)
    {
        if (!net || net.IsServer() || rpc != server || net.GetServerPeer()?.m_rpc != rpc || packet == null ||
            packet.Size() is < 13 or > MaxSnapshot || !NetworkProtocol.TryReadHeader(packet)) return;
        var op = (Op)packet.ReadByte();
        long revision = packet.ReadLong();
        if (op == Op.Denied)
        {
            Notify("line.denied");
            if (revision == Revision) return;
        }
        if (revision > 0 && revision >= Revision)
        {
            try
            {
                var plans = ReadUpdate(packet, op, revision);
                if (plans != null && packet.GetPos() == packet.Size())
                {
                    LineGraph.Replace(plans);
                    Revision = revision;
                    refresh = Time.unscaledTime + 15;
                    warned = false;
                    return;
                }
            }
            catch (Exception e) when (Malformed(e)) { }
        }
        if (Revision > 0)
        {
            Revision = 0;
            refresh = 0;
            warnAfter = Time.unscaledTime + 6;
        }
    }

    private static List<LinePlan> ReadUpdate(ZPackage packet, Op op, long revision)
    {
        if (op == Op.Sync)
        {
            int count = packet.ReadInt();
            if (count is < 0 or > MaxPlans) return null;
            var all = new List<LinePlan>(count);
            var ids = new HashSet<long>();
            for (int i = 0; i < count; ++i)
            {
                var plan = LinePlan.Read(packet);
                if (plan == null || plan.Revision < 1 || !ids.Add(plan.Id)) return null;
                all.Add(plan);
            }
            return all;
        }
        if (!Ready || revision != Revision + 1 || op is not (Op.Save or Op.Delete)) return null;
        var plans = new List<LinePlan>(LineGraph.Plans);
        if (op == Op.Delete)
        {
            long id = packet.ReadLong();
            if (plans.RemoveAll(p => p.Id == id) != 1) return null;
        }
        else
        {
            var plan = LinePlan.Read(packet);
            if (plan == null) return null;
            int index = plans.FindIndex(p => p.Id == plan.Id);
            if (plan.Revision != (index < 0 ? 1 : plans[index].Revision + 1)) return null;
            if (index < 0) plans.Add(plan);
            else plans[index] = plan;
        }
        return plans;
    }

    private static void Notify(string key)
    {
        if (!Settings.Dedicated && Player.m_localPlayer)
            Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T(key));
    }
}
