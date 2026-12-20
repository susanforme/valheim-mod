using System;
using System.Collections.Generic;
using AllInOne.Stations;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// A producer replaces its normal spawn with a durable outbox on its own
// record. Only the owner processes remainders or drops them on dismantling.
[HarmonyPatch(typeof(WearNTear))]
internal static partial class LineDispatch
{
    private static readonly int Output = SaveKeys.StationOutput.GetStableHashCode();
    internal static bool HasOutput(ZDO z) => z.GetByteArray(Output) is { Length: > 0 };
    internal sealed class Node(Component station, ZNetView view)
    {
        internal readonly Component Station = station;
        internal readonly ZNetView View = view;
        internal ZDO Record => Station && View && View.IsValid() ? View.GetZDO() : null;
        internal float Next, Since;
        internal int Index;
    }

    internal static readonly List<Node> Loaded = new();
    private static readonly Dictionary<WearNTear, Node> Nodes = new();
    private static readonly Dictionary<int, bool> Types = new();
    private static readonly HashSet<ZDOID> SupplyRequests = new();
    internal static void NeedStock(ZDOID id) => SupplyRequests.Add(id);
    private static int cursor;
    private static float nextScan;

    [HarmonyPostfix, HarmonyPatch("Start")]
    private static void AllInOne_RegisterStation(WearNTear __instance)
    {
        var view = __instance.m_nview;
        var piece = __instance.m_piece;
        if (!piece || !view || !view.IsValid() || view.m_ghost || Nodes.ContainsKey(__instance)) return;
        int hash = view.GetZDO().GetPrefab();
        if (Types.TryGetValue(hash, out bool device) && !device) return;
        var station = PreviewRules.Station(piece);
        Types[hash] = station;
        if (!station || piece.GetComponent<PlanBuild.Plans.PlanPiece>()) return;
        var node = new Node(station, view) { Index = Loaded.Count };
        Nodes.Add(__instance, node);
        Loaded.Add(node);
        __instance.m_onDestroyed += () => Release(node);
    }

    [HarmonyPrefix, HarmonyPatch("OnDestroy")]
    private static void AllInOne_RemoveStation(WearNTear __instance)
    {
        if (!Nodes.TryGetValue(__instance, out var node)) return;
        Nodes.Remove(__instance);
        if (node.Record is { } z) SupplyRequests.Remove(z.m_uid);
        var last = Loaded[Loaded.Count - 1];
        last.Index = node.Index;
        Loaded[node.Index] = last;
        Loaded.RemoveAt(Loaded.Count - 1);
    }

    internal static void Reset()
    {
        ClearJobs();
        SupplyRequests.Clear();
        Loaded.Clear();
        Nodes.Clear();
        Types.Clear();
        cursor = 0;
        nextScan = 0;
    }

    private static string Destination(ZDO z) => LineGraph.HasOutputs(z.m_uid)
        ? LineCargo.Graph : z.GetString(SaveKeys.StationTarget);

    internal static bool Enqueue(ZDO z, ItemDrop output, int count, bool marked)
    {
        if (!LineSettings.Active || !LineNetwork.Ready || !output || count <= 0 || !z.IsOwner()) return false;
        var name = Destination(z);
        if (name.Length == 0 || StationState.Paused(z) || !LinePorts.Allowed(LinePorts.Station(z), AutomationAction.Output)) return false;
        var cargo = LineCargo.Read(z.GetByteArray(Output));
        if (cargo == null || !cargo.Add(output.gameObject.name, count,
            ProductionContainers.OutputCheated(z, marked), name)) return false;
        z.Set(Output, cargo.Pack());
        return true;
    }

    internal static BaseCoverage ContainerArea(ZDO record, Vector3 position) =>
        LineSettings.Active && (LineGraph.At(record.m_uid).Count > 0 || record.GetString(SaveKeys.StationName).Length > 0 ||
            record.GetString(SaveKeys.StationTarget).Length > 0) ? BaseDetection.MembershipAt(position) : null;

    internal static void Tick()
    {
        if (!PeerSession.Current || !Settings.Ready || ServerSync.ConfigSync.ProcessingServerUpdate ||
            !ZNetScene.instance || ZDOMan.instance == null || !ObjectDB.instance) return;
        Channel.Activate();
        float now = Time.unscaledTime;
        if (ZNet.instance.IsServer()) FinishJobs(now);
        if (now < nextScan || Loaded.Count == 0) return;
        nextScan = now + .05f;
        // Bounded round robin; no scene searches, reflection or allocations for idle stations.
        int work = 0;
        for (int i = 0; i < Math.Min(64, Loaded.Count) && work < 4; i++)
        {
            if (cursor >= Loaded.Count) cursor = 0;
            var node = Loaded[cursor++];
            if (node.Next > now || node.Record is not { } z || !z.IsOwner() || Busy.Contains(z.m_uid)) continue;
            var bytes = z.GetByteArray(Output);
            bool produced = bytes is { Length: > 0 };
            if (!produced && !SupplyRequests.Remove(z.m_uid) || !ResourceTurn.CanAutomate(z)) continue;
            work++;
            node.Next = now + .5f;
            var cargo = produced ? LineCargo.Read(bytes) : null;
            // Keep already-produced goods in the durable outbox while paused or syncing.
            if (produced && cargo?.Head == null || !produced && !LineSettings.Active ||
                LineSettings.Active && (!LineNetwork.Ready || StationState.Paused(z))) continue;
            if (produced && (cargo.Head.Target.Length == 0 || !LineSettings.Active || Destination(z) != cargo.Head.Target ||
                cargo.Head.Target == LineCargo.Graph && Routes(z.m_uid).Targets.Count == 0 && !RemoteOutput(z.m_uid)))
                Fallback(node, z, cargo, now);
            else if (ZNet.instance.IsServer()) StartJob(z);
            else
            {
                var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
                if (rpc == null || !Channel.ContainsKey(rpc)) continue;
                ZDOMan.instance.ForceSendZDO(z.m_uid);
                var packet = NetworkProtocol.CreatePacket();
                packet.Write(z.m_uid);
                packet.Write((int)z.OwnerRevision);
                rpc.Invoke(NetworkProtocol.LineDispatch, packet);
            }
        }
    }

    private static void Fallback(Node node, ZDO z, LineCargo cargo, float now)
    {
        var id = z.m_uid;
        int graph = LineGraph.Version, owner = z.OwnerRevision, revision = StationState.Revision(z);
        // A container handoff may trigger loading or inventory listeners. Never
        // continue with a stale remainder after a re-entrant ownership change.
        bool Current() => z.IsValid() && z.m_uid == id && z.IsOwner() && z.OwnerRevision == owner &&
            StationState.Revision(z) == revision && graph == LineGraph.Version;
        var lot = cargo.Head;
        var prefab = ObjectDB.instance.GetItemPrefab(lot.Item);
        if (!prefab || !prefab.TryGetComponent(out ItemDrop output)) return;
        var station = node.Station;
        if (!StationState.Paused(z) && LinePorts.Allowed(station, AutomationAction.Output))
        {
            var area = BaseDetection.MembershipAt(z.GetPosition());
            float radius = PreviewRules.Radius(station, out _);
            var boxes = station is Smelter s && CoalAutomation.IsKiln(s) ? ProductionContainers.ForKiln(s, radius, true) :
                ProductionContainers.Nearby(station.gameObject, radius, true, includeOpen: true);
            var item = Item(output, lot);
            bool waiting = false;
            int first = DeviceRules._mustHave.Value == Toggle.On ? 1 : 0;
            for (int pass = first; pass >= 0; pass--)
            foreach (var box in boxes.Boxes)
            {
                if (!box || !ProductionContainers.PlayerBuilt(box) || !area.Contains(box.transform.position) || !boxes.CanStore(box) ||
                    first == 1 && box.GetInventory().HaveItem(item.m_shared.m_name) != (pass == 1)) continue;
                if (ContainerScanner.IsOpen(box)) { waiting = true; continue; }
                if (!boxes.Store(box, item, lot.Amount, n =>
                {
                    cargo.Debit(n);
                    z.Set(Output, cargo.Pack());
                })) continue;
                if (!Current()) return;
                if (lot.Amount == 0) { node.Since = 0; return; }
            }
            if (waiting || boxes.Waiting)
            {
                if (node.Since == 0) node.Since = now;
                if (now - node.Since < 10) return;
            }
        }
        if (!Current()) return;
        node.Since = 0;
        Drop(node, z, cargo, output);
    }

    private static ItemDrop.ItemData Item(ItemDrop prefab, LineCargo.Lot lot)
    {
        var item = prefab.m_itemData.Clone();
        item.m_dropPrefab = prefab.gameObject;
        item.m_worldLevel = (byte)Game.m_worldLevel;
        item.m_cheated |= lot.Marked;
        return item;
    }

    private static void Release(Node node)
    {
        if (node.Record is not { } z || !z.IsOwner() || z.GetByteArray(Output) is not { Length: > 0 } bytes) return;
        var cargo = LineCargo.Read(bytes);
        while (cargo?.Head != null)
        {
            var prefab = ObjectDB.instance.GetItemPrefab(cargo.Head.Item);
            if (!prefab || !prefab.TryGetComponent(out ItemDrop output) || !Drop(node, z, cargo, output)) break;
        }
    }

    private static bool Drop(Node node, ZDO z, LineCargo cargo, ItemDrop output)
    {
        var point = node.Station switch
        {
            Smelter s when s.m_outputPoint => s.m_outputPoint.position,
            Fermenter f when f.m_outputPoint => f.m_outputPoint.position,
            Beehive h when h.m_spawnPoint => h.m_spawnPoint.position,
            SapCollector sap when sap.m_spawnPoint => sap.m_spawnPoint.position,
            _ => node.Station.transform.position - node.Station.transform.forward
        };
        var lot = cargo.Head;
        var item = Item(output, lot);
        while (lot.Amount > 0)
        {
            if (!z.IsValid() || !z.IsOwner()) return false;
            int n = Math.Min(lot.Amount, Math.Max(1, item.m_shared.m_maxStackSize));
            if (!ItemDrop.DropItem(item, n, point + Vector3.up * .5f, Quaternion.identity)) return false;
            cargo.Debit(n);
            z.Set(Output, cargo.Pack());
        }
        return true;
    }
}
