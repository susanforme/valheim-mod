using AllInOne;
using AllInOne.Networking;
using System;
using UnityEngine;

static class RemoteChecks
{
    static void Check(bool valid, string note)
    {
        if (!valid) throw new Exception(note);
    }

    public static void Run()
    {
        var wire = new ZRpc();
        ZDOID local = new(1), target = new(2);
        var net = ZNet.instance = new ZNet { LocalPlayerCharacterID = local };
        var server = new ZNetPeer(target,wire) { m_server=true };
        var sender = new ZNetPeer(local,wire);
        net.Peers.Add(server);
        net.Players.Add(new(local));
        net.Players.Add(new(target));
        var world = ZNetScene.instance = new();
        var man = ZDOMan.instance = new();
        Player Spawn(ZDOID id, bool owned)
        {
            var data = man.Records[id] = new(id) { Owner=owned };
            var view = new ZNetView(data);
            world.AddInstance(data,view);
            return view.Actor = new Player { m_nview=view };
        }
        var me = Player.m_localPlayer = Spawn(local,true);
        var remote = Spawn(target,false);
        var z = man.GetZDO(target);
        var host = new Player { m_nview=new ZNetView(new ZDO(target) { Owner=true }) };
        void Step(int ticks)
        {
            while (ticks-- > 0) RemotePlayers.Tick(net,++Time.unscaledTime);
        }
        void DeliverToServer()
        {
            net.Server=true;net.LocalPlayerCharacterID=target;net.Peers[0]=sender;
            Player.m_localPlayer=host;
            wire.Queue.Dequeue()();
            Player.m_localPlayer=me;
            net.Server=false;net.LocalPlayerCharacterID=local;net.Peers[0]=server;
        }
        Step(4);
        Check(wire.Queue.Count==0,"healthy player requested");
        z.OutsideZones=true;
        Step(3);
        Check(wire.Queue.Count==0,"short transition");
        Step(1);
        Check(wire.Queue.Count==1,"missing sector request");
        DeliverToServer();
        var confirm=wire.Queue.Dequeue();
        confirm();confirm();
        Check(!z.OutsideZones && man.Moves==1 && !z.Owner && z.Created,"sector relink or duplicate");
        RemotePlayers.Reset();
        z.OutsideZones=true;
        Step(4); DeliverToServer();
        z.Position=new(2);
        wire.Queue.Dequeue()();
        Check(man.Moves==1,"stale coordinates accepted");
        z.OutsideZones=false;z.Position=default;
        RemotePlayers.Reset();
        remote.isActiveAndEnabled=false;
        Step(4); DeliverToServer();
        remote=world.m_instances[z].Actor=new Player { m_nview=new ZNetView(z) };
        world.m_instances[z]=remote.m_nview;
        remote.m_nview.Actor=remote;remote.isActiveAndEnabled=false;
        wire.Queue.Dequeue()();
        Check(world.Unloaded==0,"late response hit replacement");
        RemotePlayers.Reset();
        Step(4); DeliverToServer();
        confirm=wire.Queue.Dequeue();confirm();confirm();
        Check(world.Unloaded==1 && !z.Created,"inactive replica not retired once");
        RemotePlayers.Reset();
        z.Created=true;
        Player.Players.Add(remote);
        Step(4); DeliverToServer();wire.Queue.Dequeue()();
        Check(world.FindInstance(z)==remote.m_nview && z.Created,"duplicate orphan instance");
        Player.Players.Clear();
        world.m_instances.Remove(z);
        RemotePlayers.Reset();
        Step(4); DeliverToServer();wire.Queue.Dequeue()();
        Check(!z.Created,"orphan flag not cleared");
        RemotePlayers.Reset();
        net.Players[1]=new(target,true);
        man.Records.Remove(target);man.m_zdos.Add(target);
        Step(4);DeliverToServer();
        Check(!man.m_zdos.Contains(target) && wire.Queue.Count==0,"receipt not invalidated");
        man.Records[target]=z;z.Created=true;
        world.AddInstance(z,remote.m_nview);
        remote.isActiveAndEnabled=true;remote.position=new(25);
        RemotePlayers.Reset();
        me.Teleport=true;Step(5);me.Teleport=false;
        z.Dead=true;Step(5);z.Dead=false;
        z.Ghost=true;Step(5);z.Ghost=false;
        z.Attached=true;Step(5);z.Attached=false;
        z.Owner=true;Step(5);z.Owner=false;
        Check(wire.Queue.Count==0,"excluded states");
        Step(4);sender.Valid=false;DeliverToServer();sender.Valid=true;
        Check(wire.Queue.Count==0,"unchecked connection");
        RemotePlayers.Reset();
        Step(4);host.m_nview.GetZDO().Position=new(150);DeliverToServer();
        Check(wire.Queue.Count==0,"out of range recovery");
        host.m_nview.GetZDO().Position=default;
        RemotePlayers.Reset();
        Step(4);DeliverToServer();RemotePlayers.Disconnect(server);wire.Queue.Dequeue()();
        Check(world.Unloaded==1,"response after disconnect");
        RemotePlayers.Reset();
        // Two broken replicas become eligible on the same pass. The
        // second must get the next slot without waiting for the first retry.
        var other = Spawn(new(3),false);
        other.isActiveAndEnabled=false;
        net.Players.Add(new(new(3)));
        Step(4);
        Check(wire.Queue.Count==1,"burst request");
        Step(1);
        Check(wire.Queue.Count==2,"second repair starved");
        Step(5);
        Check(wire.Queue.Count==2,"retries too fast");
        DeliverToServer(); // first token is already expired
        wire.Queue.Dequeue(); // discard the second request
        wire.Queue.Dequeue()();
        Check(world.Unloaded==1,"expired response accepted");
        net.Players.RemoveAt(2);
        RemotePlayers.Reset();
        net.Server=true;server.m_server=false;
        Settings.Dedicated=true;Player.m_localPlayer=null;Step(5);
        Check(world.Unloaded==1,"headless scene touched");
        // Validate resend authorization from the connected peer on a server
        // without a local Player. Replays cannot keep evicting the receipt.
        var request = NetworkProtocol.CreatePacket();
        request.Write(target);
        request.Write(123);
        request.Write((byte)1);
        sender.m_rpc = new ZRpc();
        net.Peers.Add(sender);
        net.LocalPlayerCharacterID=default;
        Step(1);
        sender.m_rpc.Invoke(NetworkProtocol.PlayerRefresh,request);
        var resend = sender.m_rpc.Queue.Dequeue();
        man.m_zdos.Add(target);
        resend();
        Check(!man.m_zdos.Contains(target),"dedicated request not authorized");
        man.m_zdos.Add(target);
        resend();
        Check(man.m_zdos.Contains(target),"duplicate request not throttled");
        net.Peers.Remove(sender);
        net.LocalPlayerCharacterID=local;
        Settings.Dedicated=false;Player.m_localPlayer=me;
        Step(4);
        Check(world.Unloaded==2 && wire.Queue.Count==0,"host did not repair locally");
        Console.WriteLine("Remote player sector, orphan, visibility, drift, sender, cooldown, session and host checks passed.");
    }
}
