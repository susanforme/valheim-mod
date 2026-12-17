// Only the transport and game objects are substituted. Run the actual request,
// server permit, owner handoff, deferred commit and disconnect logic.
using System.Collections;
using UnityEngine;

namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type t, string method) {} }
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
    static class AccessTools
    {
        public delegate F FieldRef<T,F>(T value);
        public static FieldRef<T,F> FieldRefAccess<T,F>(string name) => value => (F)typeof(T).GetField(name).GetValue(value);
    }
}
namespace UnityEngine
{
    static class Time { public static float unscaledTime = 10; }
    record struct Vector3(float x)
    {
        public float sqrMagnitude => x*x;
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x);
    }
    class Object
    {
        public Object transform => this;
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
    public static Player m_localPlayer = new();
    public long GetPlayerID() => 42;
    public Player GetInventory() => this;
    public bool HaveItem(string name) => true;
    public bool TryGetComponent<T>(out T result) where T:class => (result = this as T) != null;
}
record struct ZDOID(int Value) { public bool IsNone() => Value == 0; }
static class ZDOVars { public const int s_health = 1, s_playerID = 2; }
class ZDO(int id, long owner)
{
    public readonly ZDOID m_uid = new(id);
    public ushort OwnerRevision;
    public bool IsValid() => true;
    public int GetPrefab() => id;
    public float GetFloat(int key,float fallback=0) => 100;
    public long GetLong(int key) => 42;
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
class ZNetScene
{
    public static ZNetScene instance = new();
    public Player GetPrefab(int id) => id == 8 ? Player.m_localPlayer : null;
}
class ZPackage : BinaryWriter
{
    public ZPackage():base(new MemoryStream()) {}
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
class ZNet
{
    public static ZNet instance = new();
    public static long Local = 1;
    public static long GetUID() => Local;
    public bool IsServer() => Local == 1;
    public List<ZNetPeer> Peers = [new(2),new(3)];
    public ZNetPeer Server = new(1);
    public List<ZNetPeer> GetPeers() => Peers;
    public ZNetPeer GetPeer(long uid) => Peers.FirstOrDefault(p => p.m_uid == uid);
    public ZNetPeer GetServerPeer() => Server;
}
namespace ValheimWorks
{
    static class Assets { public static ItemDrop Copper = new(), Tin = new(); public static void LeaveWorld() {} }
    static class Plugin { public const int Hash = 7; public static bool Ready = true; }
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
