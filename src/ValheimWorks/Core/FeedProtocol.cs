using System;
using System.Collections;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace ValheimWorks;

// No RPC credits ingots. A short-lived permit lets a player feed their local
// inventory into a station they own, after any handoff has actually arrived.
[HarmonyPatch]
internal static class FeedProtocol
{
    private const string Ask = "VW_Feed_2", Reply = "VW_Permit_2", Pass = "VW_Handoff_2";
    private sealed class Client { public int Last; public float Next; }
    private static ConditionalWeakTable<ZRpc, Client> peers = new();
    private static WorkDevice pending;
    private static Player actor;
    private static bool option;
    private static string recipe;
    private static ItemDrop.ItemData preferred;
    private static int sequence, permitted = -1;
    private static float expires;

    [HarmonyPostfix, HarmonyPatch(typeof(ZNet), "OnNewConnection")]
    private static void ValheimWorks_Register(ZNet __instance, ZNetPeer peer)
    {
        if (__instance.IsServer()) peer.m_rpc.Register<ZPackage>(Ask, Receive);
        else
        {
            peer.m_rpc.Register<ZPackage>(Reply, Permit);
            peer.m_rpc.Register<ZPackage>(Pass, Handoff);
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "OnDestroy")]
    private static void ValheimWorks_Disconnect() => Reset();

    internal static void Reset()
    {
        pending = null;
        actor = null;
        preferred = null;
        permitted = -1;
        peers = new();
        WardRules.Reset();
        Assets.LeaveWorld();
        recipe = null;
        WorkshopStation.ResetSession();
    }

    internal static void Forget(WorkDevice target)
    {
        if (!ReferenceEquals(pending, target)) return;
        actor = null;
        preferred = null;
        pending = null;
        permitted = -1;
    }

    internal static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= 36f;

    internal static bool Request(Foundry target, bool isCopper, ItemDrop.ItemData item)
    {
        var player = Player.m_localPlayer;
        if (!player) return false;
        var drop = isCopper ? Assets.Copper : Assets.Tin;
        if (item != null && item.m_dropPrefab != drop.gameObject) return false;
        if (!player.GetInventory().HaveItem(drop.m_itemData.m_shared.m_name))
        {
            WorkDevice.Notify("$vw_missing");
            return false;
        }
        return Begin(target, isCopper, null);
    }

    internal static bool Begin(WorkDevice target, bool modifier, string id, ItemDrop.ItemData item = null)
    {
        if (!Plugin.Ready) { WorkDevice.Notify("$vw_sync"); return false; }
        var z = target.Record;
        var player = Player.m_localPlayer;
        if (!player || z == null || pending && Time.unscaledTime < expires ||
            !PrivateArea.CheckAccess(target.transform.position)) return false;
        int intent = id == null ? 0 : id.GetStableHashCode();
        preferred = item;
        recipe = id;
        actor = player;
        pending = target;
        option = modifier;
        permitted = -1;
        expires = Time.unscaledTime + 3f;
        int token = ++sequence;
        var net = ZNet.instance;
        if (net.IsServer())
        {
            permitted = Authorize(z, ZNet.GetUID(), player.GetPlayerID(), player.transform.position, intent);
            if (permitted < 0) { Cancel("$vw_denied"); return false; }
        }
        else
        {
            var rpc = net.GetServerPeer()?.m_rpc;
            if (rpc == null || !rpc.IsConnected()) { Cancel("$vw_sync"); return false; }
            var packet = new ZPackage();
            packet.Write(token);
            packet.Write(z.m_uid);
            packet.Write(intent);
            rpc.Invoke(Ask, packet);
        }
        target.StartCoroutine(Await(target, token));
        return true;
    }

    private static IEnumerator Await(WorkDevice target, int token)
    {
        while (pending == target && sequence == token && Time.unscaledTime < expires)
        {
            if (!Plugin.Ready || !actor || actor != Player.m_localPlayer || target.Record is not { } z) break;
            if (permitted >= 0 && z.IsOwner() && z.OwnerRevision == permitted)
            {
                pending = null;
                var player = actor;
                var item = preferred;
                actor = null;
                preferred = null;
                target.Commit(player, option, recipe, permitted, item);
                yield break;
            }
            yield return null;
        }
        if (pending == target && sequence == token) Cancel("$vw_busy");
    }

    private static void Cancel(string message)
    {
        pending = null;
        actor = null;
        preferred = null;
        WorkDevice.Notify(message);
    }

    private static readonly AccessTools.FieldRef<ZNetPeer, long> PeerId =
        AccessTools.FieldRefAccess<ZNetPeer, long>("m_playerID");

    private static void Receive(ZRpc rpc, ZPackage packet)
    {
        var net = ZNet.instance;
        if (!Plugin.Ready || !net.IsServer() || packet?.Size() != 20) return;
        ZNetPeer peer = null;
        foreach (var candidate in net.GetPeers())
            if (candidate.m_rpc == rpc) { peer = candidate; break; }
        if (peer == null || net.GetPeer(peer.m_uid) != peer || !peer.IsReady() || !rpc.IsConnected() || peer.m_characterID.IsNone()) return;
        var limit = peers.GetOrCreateValue(rpc);
        int token = packet.ReadInt();
        if (token <= limit.Last) return;
        limit.Last = token;
        var id = packet.ReadZDOID();
        int intent = packet.ReadInt();
        var player = ZDOMan.instance.GetZDO(peer.m_characterID);
        int epoch = -1;
        if (Time.unscaledTime >= limit.Next && player != null && player.IsValid() &&
            player.GetOwner() == peer.m_uid && player.GetFloat(ZDOVars.s_health, 1f) > 0 &&
            ZNetScene.instance.GetPrefab(player.GetPrefab()) is { } prefab && prefab && prefab.TryGetComponent<Player>(out _))
        {
            limit.Next = Time.unscaledTime + .15f;
            long uid = player.GetLong(ZDOVars.s_playerID);
            if (PeerId(peer) == 0 || PeerId(peer) == uid)
                epoch = Authorize(ZDOMan.instance.GetZDO(id), peer.m_uid, uid, player.GetPosition(), intent);
        }
        var answer = new ZPackage();
        answer.Write(token);
        answer.Write(id);
        answer.Write(epoch);
        rpc.Invoke(Reply, answer);
    }

    private static int Authorize(ZDO z, long sender, long uid, Vector3 position, int intent)
    {
        if (sender == 0 || uid == 0 || z == null || !z.IsValid() ||
            !(z.GetFloat(ZDOVars.s_health, 1) > 0) || !Near(position, z.GetPosition()) ||
            !WorkshopStation.Accepts(z.GetPrefab(), intent) || !WardRules.Allows(z.GetPosition(), uid)) return -1;
        if (z.GetOwner() == sender) return z.OwnerRevision;
        if (!z.HasOwner() || z.IsOwner())
        {
            Give(z, sender);
            return z.OwnerRevision;
        }
        var owner = ZNet.instance.GetPeer(z.GetOwner());
        if (owner == null || !owner.IsReady() || !owner.m_rpc.IsConnected()) return -1;
        int epoch = z.OwnerRevision;
        var packet = new ZPackage();
        packet.Write(z.m_uid);
        packet.Write(epoch);
        packet.Write(sender);
        owner.m_rpc.Invoke(Pass, packet);
        return (ushort)(epoch + 1);
    }

    private static bool Server(ZRpc rpc) => Plugin.Ready && !ZNet.instance.IsServer() &&
        ZNet.instance.GetServerPeer()?.m_rpc == rpc;

    private static void Handoff(ZRpc rpc, ZPackage packet)
    {
        if (!Server(rpc) || packet?.Size() != 24) return;
        var z = ZDOMan.instance.GetZDO(packet.ReadZDOID());
        if (z == null || !z.IsValid() || !z.IsOwner() ||
            (z.GetPrefab() != Plugin.Hash && !WorkshopAssets.Supports(z.GetPrefab())) ||
            z.OwnerRevision != packet.ReadInt()) return;
        Give(z, packet.ReadLong());
    }

    private static void Give(ZDO z, long to)
    {
        z.SetOwner(to);
        ZDOMan.instance.ForceSendZDO(z.m_uid);
    }

    private static void Permit(ZRpc rpc, ZPackage packet)
    {
        if (!Server(rpc) || !pending || packet?.Size() != 20 || packet.ReadInt() != sequence ||
            pending.Record is not { } z || packet.ReadZDOID() != z.m_uid) return;
        permitted = packet.ReadInt();
        if (permitted < 0) Cancel("$vw_denied");
    }
}
