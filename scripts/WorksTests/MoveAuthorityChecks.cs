using AllInOne;
using AllInOne.Furniture;
using UnityEngine;

// Exercise the real lease and owner commit paths with in-memory peers.
static class MoveAuthorityChecks
{
    public static void Run()
    {
        static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
        var net = ZNet.instance;
        var z = ZDOMan.instance.Furnace;
        var id = z.m_uid;
        var live = ZNetScene.instance.Live = new GameObject();
        var box = new Container();
        live.Piece.Scripts = [box];
        var dest = new Vector3(2,0,0);
        ZDOMan.instance.Character.SetOwner(1);
        int token = 0;
        void Pick()
        {
            Time.unscaledTime++;
            var before = (z.Position, z.Rotation, z.MoveMarker, z.PositionWrites, z.GetOwner(), LineNetwork.Moves);
            MoveModule.Accepted = false;
            MoveAuthority.Pick(++token,id,z.Position,z.MoveMarker);
            Check(MoveModule.Accepted, "Pick denied");
            MoveAuthority.Tick();
            Check(before == (z.Position, z.Rotation, z.MoveMarker, z.PositionWrites, z.GetOwner(), LineNetwork.Moves),
                "Picking up a piece changed persistent state or ownership");
        }
        void Place() => MoveAuthority.Place(token,id,dest,new Quaternion(1));
        MoveAuthority.Tick();
        Pick();
        MoveAuthority.Release(token,id);
        Place();
        Pick();
        box.Busy = true;
        Place();
        box.Busy = false;
        Pick();
        WorldAccess.Access = false;
        Place();
        WorldAccess.Access = true;
        Pick();
        Physics.Missing = -1;
        Place();
        Physics.Missing = 0;
        Check(z.PositionWrites == 0 && z.MoveMarker == 0 && LineNetwork.Moves == 0, "Cancelled, occupied or invalid move wrote the object");
        Pick();
        Place();
        Place();
        Check(z.PositionWrites == 1 && z.Position == dest && z.Rotation.Turns == 1 && z.MoveMarker == 1, "Host duplicate");
        Check(LineNetwork.Moves == 0, "Line saved before server confirmation");
        Time.unscaledTime++;
        MoveAuthority.Tick();
        Check(LineNetwork.Moves == 1, "Confirmed move missing from server storage");

        z.SetOwner(3);
        dest = new(3,0,0);
        var owner = net.GetPeer(3).m_rpc;
        Pick();
        Place();
        var obsolete = owner.Sent;
        z.SetOwner(2);
        z.SetOwner(3);
        ZNet.Local = 3;
        net.Server.m_rpc.Deliver(obsolete);
        ZNet.Local = 1;
        Time.unscaledTime += 8;
        MoveAuthority.Tick();
        Pick();
        Place();
        ZNet.Local = 3;
        Physics.Clipped = true;
        net.Server.m_rpc.Deliver(owner.Sent);
        Physics.Clipped = false;
        Check(z.PositionWrites == 1, "Stale owner or obstruction passed");
        ZNet.Local = 1;
        Time.unscaledTime += 8;
        MoveAuthority.Tick();
        Pick();
        Place();
        ZNet.Local = 3;
        net.Server.m_rpc.Deliver(owner.Sent);
        net.Server.m_rpc.Deliver(owner.Sent);
        Check(z.PositionWrites == 2 && z.Position == dest && z.MoveMarker == 2, "Remote owner did not commit exactly once");
        ZNet.Local = 1;
        Time.unscaledTime++;
        MoveAuthority.Tick();
        Check(LineNetwork.Moves == 2, "Line addresses must follow each confirmed move exactly once");
        MoveAuthority.Clear();
        ZNetScene.instance.Live = null;
        ZDOMan.instance.Furnace = new(7,1);
        ZDOMan.instance.Character = new(8,2);
        Console.WriteLine("Offline move lease, cancellation, access, occupied chest, lost floor, replay and owner handoff passed.");
    }
}

namespace AllInOne
{
    static class LineNetwork { internal static int Moves; internal static void Moved(ZDO record) => Moves++; }
    static class NetworkProtocol
    {
        internal const string MoveFurniture = "move";
        internal static ZPackage CreatePacket() => new();
        internal static bool TryReadHeader(ZPackage packet) => true;
    }
    static class SaveKeys { internal const string MovedFurniture = "marker", StationName = "station"; }
    class PeerChannel<T>(string name,Action<ZRpc,ZPackage> receive) : Dictionary<ZRpc,T> where T : new()
    {
        internal void Activate()
        {
            foreach (var peer in ZNet.instance.Peers.Append(ZNet.instance.Server))
            {
                peer.m_rpc.Register<ZPackage>(name,receive);
                TryAdd(peer.m_rpc,new());
            }
        }
    }
    static class PeerSession { internal static ZNetPeer GetClient(ZRpc rpc) => ZNet.instance.GetPeer(rpc); }
    static class WorldAccess
    {
        internal static bool Access = true;
        internal static bool CanChange(ZDO z,long uid) => Access;
        internal static bool PlayerFor(long sender,out long uid,out Vector3 position)
        { uid = 42; position = default; return true; }
    }
    static class PlacementRules { internal static bool CanChange(Vector3 p,long uid) => WorldAccess.Access; }
    static class StationCoverage { internal static bool CanPlace(Piece piece,Vector3 target,ZDOID moving) => true; }
    static class WardAccess { internal static bool Allows(Vector3 p,long uid) => WorldAccess.Access; }
    static class ContainerAccess { internal static bool AllowsLive(Container c,long uid) => true; }
    static class Location { internal static bool IsInsideNoBuildLocation(Vector3 p) => false; }
    static class SyncMovedPiece { internal static void Refresh(ZDO record) => StationGround.Moved(ZNetScene.instance.Live.Piece); }
}
