using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UnityEngine
{
    readonly record struct Vector3(float x, float y = 0, float z = 0)
    {
        public static Vector3 zero => default;
    }
    static class Time { public static float unscaledTime; }
    class Object { public static implicit operator bool(Object value) => value != null; }
}

namespace AllInOne.CommunityPatch
{
    static class SectorChanges { public static void Changed() { } }
}

namespace AllInOne
{
    static class Settings { public static bool Dedicated; }
    static class AllInOnePlugin { public static class Log { public static void LogWarning(string message) => Console.WriteLine(message); } }
    static class DevcommandsCompat { public static bool HidePeer(ZDO data) => data.Ghost; }
    static class WorldAccess
    {
        public static bool Within(Vector3 a, Vector3 b, float distance) => Math.Abs(a.x - b.x) <= distance;
        public static bool RemotePlayer(ZNetPeer peer, out long id, out Vector3 origin, out ZDO data)
        {
            id = 1; data = ZDOMan.instance.GetZDO(peer.m_characterID);
            origin = data?.Position ?? default;
            return data != null && peer.Valid;
        }
    }
    static class PeerSession
    {
        public static bool Current => true;
        public static ZNetPeer GetClient(ZRpc rpc) => ZNet.instance.Server ? ZNet.instance.Peers.Find(p => p.m_rpc == rpc) : null;
    }
    class PeerChannel<T>(string request, Action<ZRpc,ZPackage> receive, string reply, Action<ZRpc,ZPackage> confirm) where T:new()
    {
        readonly Dictionary<ZRpc,T> map = new();
        public void Activate()
        {
            foreach(var peer in ZNet.instance.Peers)
            {
                peer.m_rpc.Receive[request] = receive;
                peer.m_rpc.Receive[reply] = confirm;
                map.TryAdd(peer.m_rpc,new T());
            }
        }
        public void Clear() => map.Clear();
        public bool ContainsKey(ZRpc rpc) => map.ContainsKey(rpc);
        public bool TryGetValue(ZRpc rpc,out T state) => map.TryGetValue(rpc,out state);
    }
}

class ZPackage
{
    readonly MemoryStream stream = new();
    public int Size() => (int)stream.Length;
    public int GetPos() => (int)stream.Position;
    public void Rewind() => stream.Position=0;
    public void Write(int value) => new BinaryWriter(stream).Write(value);
    public void Write(byte value) => stream.WriteByte(value);
    public void Write(ZDOID id) { Write(id.Id); Write(0); Write(0); }
    public void Write(Vector3 p) { var w=new BinaryWriter(stream); w.Write(p.x); w.Write(p.y); w.Write(p.z); }
    public int ReadInt() => new BinaryReader(stream).ReadInt32();
    public byte ReadByte() => new BinaryReader(stream).ReadByte();
    public ZDOID ReadZDOID() { int id=ReadInt(); ReadInt(); ReadInt(); return new(id); }
    public Vector3 ReadVector3() { var r=new BinaryReader(stream);return new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()); }
}
class ZRpc
{
    public readonly Dictionary<string,Action<ZRpc,ZPackage>> Receive = new();
    public readonly Queue<Action> Queue = new();
    public void Invoke(string name,ZPackage packet) => Queue.Enqueue(()=>{packet.Rewind();Receive[name](this,packet);});
}
readonly record struct ZDOID(int Id) { public bool IsNone()=>Id==0; }
class ZNetPeer(ZDOID id,ZRpc rpc)
{
    public ZDOID m_characterID=id;
    public bool m_server, Valid=true;
    public ZRpc m_rpc=rpc;
}
class ZNet : UnityEngine.Object
{
    public static ZNet instance;
    public bool Server;
    public ZDOID LocalPlayerCharacterID;
    public readonly List<ZNetPeer> Peers=new();
    public readonly List<PlayerInfo> Players=new();
    public record struct PlayerInfo(ZDOID m_characterID, bool m_publicPosition=false,Vector3 m_position=default);
    public bool IsServer()=>Server;
    public ZNetPeer GetServerPeer()=>Peers[0];
    public List<ZNetPeer> GetPeers()=>Peers;
    public List<PlayerInfo> GetPlayerList()=>Players;
}
class ZoneSystem : UnityEngine.Object
{
    public static readonly ZoneSystem instance=new();
    public record struct SectorIndex(int Sector);
    public static SectorIndex SectorZero => default;
}
static class ZDOVars { public const int s_health=1, s_dead=2, s_inBed=3; }
class ZDOExtraData { public enum ConnectionType { SyncTransform } }
class ZDO(ZDOID id)
{
    public readonly ZDOID m_uid=id;
    public bool Created=true, OutsideZones, Ghost, Owner, Dead, Attached;
    public bool Persistent => false;
    public bool IsValid()=>true;
    public bool HasOwner()=>true;
    public bool IsOwner()=>Owner;
    public bool GetBool(int key)=>key==ZDOVars.s_dead && Dead;
    public float GetFloat(int key,float fallback)=>fallback;
    public Vector3 Position;
    public Vector3 GetPosition()=>Position;
    public ZDOID GetConnectionZDOID(ZDOExtraData.ConnectionType type)=>Attached?new(5):default;
    public ZoneSystem.SectorIndex GetSectorIndex()=>new(123);
}
class ZDOMan
{
    public static ZDOMan instance;
    public readonly Dictionary<ZDOID,ZDO> Records=new();
    public readonly HashSet<ZDOID> m_zdos=new();
    public int Moves;
    public ZDOMan FindPeer(ZNetPeer sender)=>this;
    public ZDO GetZDO(ZDOID id)=>Records.GetValueOrDefault(id);
    public void RemoveFromSector(ZDO data,ZoneSystem.SectorIndex idx)
    {
        if(!data.OutsideZones || idx.Sector!=0) throw new Exception("wrong old sector");
    }
    public void AddToSector(ZDO data,ZoneSystem.SectorIndex idx)
    {
        if(data.OutsideZones || idx!=data.GetSectorIndex()) throw new Exception("wrong new sector");
        Moves++;
    }
}
class ZNetScene : UnityEngine.Object
{
    public static ZNetScene instance;
    public readonly Dictionary<ZDO,ZNetView> m_instances=new();
    public int Unloaded;
    public static bool InActiveArea(Vector3 a,Vector3 b)=>Math.Abs(a.x-b.x)<64;
    public ZNetView FindInstance(ZDO z)=>m_instances.GetValueOrDefault(z);
    public void AddInstance(ZDO data,ZNetView view)=>m_instances[data]=view;
    public void Destroy(ZNetView view)
    {
        var data=view.GetZDO();
        if(data.Owner || !m_instances.Remove(data)) throw new Exception("invalid unload");
        data.Created=false;Unloaded++;
    }
}
class ZNetView(ZDO data) : UnityEngine.Object
{
    public Player Actor;
    public ZDO GetZDO()=>data;
    public bool IsOwner()=>data.Owner;
    public bool IsValid()=>true;
    public ZNetView gameObject=>this;
    public bool TryGetComponent<T>(out T value) where T:class { value=Actor as T;return value!=null; }
}
class Player : UnityEngine.Object
{
    public static Player m_localPlayer;
    public static readonly List<Player> Players=new();
    public static List<Player> GetAllPlayers()=>Players;
    public bool m_isLoading=>false;
    public bool isActiveAndEnabled=true, Teleport;
    public bool m_animator=>true;
    public Player transform=>this;
    public Vector3 position;
    public bool activeSelf=>true;
    public string name=>"Visual";
    public ZNetView m_nview;
    public Player GetVisual()=>this;
    public bool IsDead()=>m_nview.GetZDO().Dead;
    public bool IsAttached()=>m_nview.GetZDO().Attached;
    public bool IsTeleporting()=>Teleport;
    public bool InIntro()=>false;
    public bool InGhostMode()=>m_nview.GetZDO().Ghost;
    public bool GetStandingOnShip()=>false;
}
