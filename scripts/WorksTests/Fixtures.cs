// Only the transport and game objects are substituted. Run the actual request,
// server permit, owner handoff, deferred commit and disconnect logic.
using System.Collections;
using UnityEngine;

namespace HarmonyLib
{
    class HarmonyFinalizer : Attribute {}
    class HarmonyPatch : Attribute { public HarmonyPatch(Type t) {} public HarmonyPatch(string method) {} public HarmonyPatch() {} public HarmonyPatch(Type t, string method) {} }
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
    class HarmonyPriority : Attribute { public HarmonyPriority(int priority) {} }
    class HarmonyAfter : Attribute { public HarmonyAfter(string id) {} }
    static class Priority { public const int Last = 0, First = 800; }
    static class AccessTools
    {
        public delegate F FieldRef<T,F>(T value);
        public static FieldRef<T,F> FieldRefAccess<T,F>(string name) => value => (F)typeof(T).GetField(name).GetValue(value);
    }
}
namespace UnityEngine
{
    static class Time { public static int frameCount; public static float unscaledTime = 10, time; }
    record struct Vector3(float x, float y=0, float z=0)
    {
        public static Vector3 up => new(0,1,0);
        public static Vector3 zero => default;
        public float this[int axis] {
            get => axis == 0 ? x : axis == 1 ? y : z;
            set { if(axis==0)x=value; else if(axis==1)y=value; else z=value; }
        }
        public static Vector3 operator +(Vector3 a,Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 down => new(0,-1,0);
        public static Vector3 one => new(1,1,1);
        public float sqrMagnitude => x*x + y*y + z*z;
        public Vector3 normalized => sqrMagnitude > 0 ? this * (1/MathF.Sqrt(sqrMagnitude)) : default;
        public static float Distance(Vector3 a,Vector3 b) => MathF.Sqrt((a-b).sqrMagnitude);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 v,float n) => new(v.x*n,v.y*n,v.z*n);
    }
    class Object
    {
        public Object transform => this;
        public bool IsChildOf(Object root) => root == this;
        public Matrix worldToLocalMatrix => default;
        public Matrix localToWorldMatrix => default;
        public Vector3 up => new(0,1,0);
        public Quaternion rotation = default;
        public Vector3 lossyScale => Vector3.one;
        public Vector3 TransformPoint(Vector3 v) => position + rotation * v;
        public Vector3 position = default;
        public static implicit operator bool(Object x) => x != null;
    }
}
class ItemDrop
{
    public object gameObject = new();
    public ItemData m_itemData = new();
    public class ItemData
    {
        public object m_dropPrefab = new();
        public ItemData m_shared => this;
        public string m_name => "ingot";
    }
}
static class PrivateArea { public static bool CheckAccess(Vector3 point) => true; }
class Player : UnityEngine.Object
{
    public enum PlacementStatus { Valid, PrivateZone, Invalid }
    public static Player m_localPlayer = new();
    public ZDOID GetZDOID() => new(8);
    public long GetPlayerID() => 42;
    public Player GetInventory() => this;
    public bool HaveItem(string name) => true;
    public bool TryGetComponent<T>(out T result) where T:class => (result = this as T) != null;
}
record struct ZDOID(int Value) { public bool IsNone() => Value == 0; }
static class ZDOVars { public const int s_health = 1, s_playerID = 2, s_support = 3, s_rightItem = 4; }
class ZDO(int id, long owner)
{
    public readonly ZDOID m_uid = new(id);
    public ushort OwnerRevision;
    public bool IsValid() => true;
    public int GetPrefab() => id;
    public float? Support;
    public float GetFloat(int key,float fallback=0) => key == ZDOVars.s_support ? Support ?? fallback : 100;
    public long GetLong(int key) => 42;
    public string BoxName, StationName;
    public string GetString(string key) => key == AllInOne.SaveKeys.StationName ? StationName : "";
    public long MoveMarker;
    public int PositionWrites;
    public long GetLong(string key) => MoveMarker;
    public int GetInt(int key) => 42;
    public void Set(string key,long value) => MoveMarker = value;
    public void SetPosition(Vector3 value) { Position = value; PositionWrites++; }
    public void SetRotation(Quaternion value) => Rotation = value;
    public Quaternion Rotation;
    public Vector3 Position;
    public Vector3 GetPosition() => Position;
    public long GetOwner() => owner;
    public bool HasOwner() => owner != 0;
    public bool IsOwner() => owner == ZNet.GetUID();
    public void SetOwner(long value) { owner = value; OwnerRevision++; }
}
class ZDOMan
{
    public static ZDOMan instance = new();
    public ZDO Furnace = new(7,1), Character = new(8,2);
    public ZDO GetZDO(ZDOID id) => id == Furnace.m_uid ? Furnace : id == Character.m_uid ? Character : null;
    public void ForceSendZDO(ZDOID id) {}
}
class ZNetScene : UnityEngine.Object
{
    public static ZNetScene instance = new();
    private readonly GameObject character = new() { Actor = Player.m_localPlayer };
    public GameObject Live;
    public GameObject GetPrefab(int id) => id == 8 ? character : Live;
    public GameObject FindInstance(ZDOID id) => Live;
}
class ZPackage : BinaryWriter
{
    public ZPackage():base(new MemoryStream()) {}
    public void SetPos(int pos) => BaseStream.Position = pos;
    public int GetPos() => (int)BaseStream.Position;
    public bool ReadBool() => new BinaryReader(BaseStream).ReadBoolean();
    public Vector3 ReadVector3() { var r = new BinaryReader(BaseStream); return new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
    public Quaternion ReadQuaternion() => new(ReadInt());
    public void Write(Vector3 value) { Write(value.x); Write(value.y); Write(value.z); }
    public void Write(Quaternion value) => Write(value.Turns);
    public int Size() => (int)BaseStream.Length;
    public void Write(ZDOID id) { Write(1L); Write(id.Value); }
    public int ReadInt() => new BinaryReader(BaseStream).ReadInt32();
    public long ReadLong() => new BinaryReader(BaseStream).ReadInt64();
    public ZDOID ReadZDOID() { ReadLong(); return new(ReadInt()); }
}
class ZRpc
{
    private readonly Dictionary<string,Action<ZRpc,ZPackage>> calls = new();
    public (string Name,ZPackage Payload) Sent;
    public void Register<T>(string name, Action<ZRpc,T> fn) => calls[name] = (r,p) => fn(r,(T)(object)p);
    public void Invoke(string name,ZPackage p) => Sent = (name,p);
    public void Deliver((string Name,ZPackage Payload) msg)
    {
        msg.Payload.BaseStream.Position = 0;
        calls[msg.Name](this,msg.Payload);
    }
    public bool IsConnected() => true;
}
class ZNetPeer(long uid)
{
    public ZRpc m_rpc = new();
    public long m_uid = uid, m_playerID = 42;
    public ZDOID m_characterID = new(8);
    public bool IsReady() => true;
}
class ZNet : UnityEngine.Object
{
    public static ZNet instance = new();
    public static long Local = 1;
    public static long GetUID() => Local;
    public bool IsServer() => Local == 1;
    public List<ZNetPeer> Peers = [new(2),new(3)];
    public ZNetPeer Server = new(1);
    public List<ZNetPeer> GetPeers() => Peers;
    public DateTime GetTime() => DateTime.UnixEpoch.AddSeconds(Time.unscaledTime);
    public ZNetPeer GetPeer(ZRpc rpc) => Peers.FirstOrDefault(p => p.m_rpc == rpc);
    public ZNetPeer GetPeer(long uid) => Peers.FirstOrDefault(p => p.m_uid == uid);
    public ZNetPeer GetServerPeer() => Server;
}
namespace ValheimWorks
{
    static class Assets { public static ItemDrop Copper = new(), Tin = new(); public static void LeaveWorld() {} }
    static class Plugin { public const int Hash = 7; public static bool Ready = true, RepairEnabled = true; }
    class RepairBench : WorkDevice { public const int Hash = 14; }
    static class WardRules { public static bool Access = true; public static bool Allows(Vector3 v,long uid) => Access; public static void Reset() => Access = true; }
    static class WorkshopAssets { public static bool Supports(int hash) => hash == 9; }
    static class WorkshopStation
    {
        public static void ResetSession() {}
        public static bool Accepts(int hash,int intent) => hash == 7 && intent == 0 || hash == 9 && intent == 5;
        public static int GetStableHashCode(this string name) => name.Length;
    }
    class Foundry : WorkDevice {}
    class WorkDevice : UnityEngine.Object
    {
        public Vector2 Feet;
        public BoxCollider[] Volumes = [new()];
        public float UnsupportedSince = -1;
        public ushort SupportOwnerRevision;
        public ZDO Record => ZDOMan.instance.Furnace;
        public int Commits;
        public IEnumerator Pending;
        public void StartCoroutine(IEnumerator e) { Pending = e; e.MoveNext(); }
        public static void Notify(string token) {}
        public void Commit(Player p, bool copper, string recipe, int epoch, ItemDrop.ItemData preferred)
        {
            if (!Record.IsOwner() || epoch != Record.OwnerRevision || p != Player.m_localPlayer) throw new Exception("Invalid commit.");
            Commits++;
        }
    }
}
