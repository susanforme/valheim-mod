// Minimal game objects for the production actor and ward checks.
using System.Reflection;
using UnityEngine;

namespace HarmonyLib
{
    static class AccessTools
    {
        public delegate ref T FieldRef<O,T>(O obj);
        public static FieldRef<O,T> FieldRefAccess<O,T>(string name)
        {
            static ref long Read(ZNetPeer peer) => ref peer.m_playerID;
            return (FieldRef<O,T>)(object)(FieldRef<ZNetPeer,long>)Read;
        }
        public static MethodInfo Method(Type type, string name, Type[] args = null) =>
            args == null ? type.GetMethod(name) : type.GetMethod(name, args);
        public static T MethodDelegate<T>(MethodInfo method) where T:Delegate => method.CreateDelegate<T>();
    }
}

namespace UnityEngine
{
    class Object { public static implicit operator bool(Object value) => value != null; }
    class Component : Object
    {
        public GameObject gameObject = new();
        public ZNetView View;
        public bool TryGetComponent<T>(out T value) where T:class => (value = View as T) != null;
    }
    class Behaviour : Component { public bool isActiveAndEnabled = true; }
    class GameObject : Object
    {
        public string name = "piece";
        public PrivateArea Ward;
        public Player Avatar;
        public CraftingStation Bench;
        public StationExtension Extension;
        public bool TryGetComponent<T>(out T value) where T:class =>
            (value = GetComponent<T>()) != null;
        public T GetComponent<T>() where T:class => Ward as T ?? Avatar as T ?? Bench as T ?? Extension as T;
        public bool activeInHierarchy = true;
    }
    record struct Vector3(float x, float y, float z)
    {
        public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt((a.x-b.x)*(a.x-b.x) + (a.y-b.y)*(a.y-b.y) + (a.z-b.z)*(a.z-b.z));
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
    }
    static class Mathf
    {
        public static float Max(float a, float b) => MathF.Max(a,b);
        public static int CeilToInt(float n) => (int)MathF.Ceiling(n);
    }
}
static class Settings { public static bool Ready = true, Dedicated = true, StationRules = true; }
static class Extensions { public static int GetStableHashCode(this string s) => s.GetHashCode(); }
record struct ZDOID(int Value) { public bool IsNone()=>Value==0; }
record struct Vector2s(int x,int y);
enum GlobalKeys { NoWorkbench }
class ZoneSystem : UnityEngine.Object
{
    public static ZoneSystem instance = new();
    public bool FreeBuild;
    public bool GetGlobalKey(GlobalKeys key) => FreeBuild;
    public record struct SectorIndex(int Index);
    public static Vector2s GetZone(Vector3 p) => new((int)MathF.Floor((p.x+32)/64), (int)MathF.Floor((p.z+32)/64));
}
class Piece : UnityEngine.Object
{
    public long GetCreator()=>42;
    public string m_name = "upgrade";
    public CraftingStation m_craftingStation;
    public StationExtension Extension;
    public T GetComponent<T>() where T:class => Extension as T;
}
class StationExtension : UnityEngine.Object
{
    public CraftingStation m_craftingStation;
    public float m_maxStationDistance = 5;
    public bool m_stack;
    public Piece Piece = new();
    public T GetComponent<T>() where T:class => Piece as T;
}
class CraftingStation : UnityEngine.Object
{
    public static List<CraftingStation> m_allStations = new();
    public string m_name = "bench";
    public float m_rangeBuild = 20, m_extraRangePerLevel = 5, m_updateExtensionTimer;
    public CraftingStation transform => this;
    public Vector3 position;
    public ZNetView m_nview = new();
    public float GetStationBuildRange() => m_rangeBuild;
    public static bool HaveBuildStationInRange(string name, Vector3 target) => false;
}
static class Time { public static int frameCount; public static float unscaledTime; }
class PrivateArea : UnityEngine.Object
{
    public static List<PrivateArea> m_allAreas = new();
    public float m_radius = 10;
    public Piece m_piece = new();
    public bool m_enabledByDefault = true;
    public bool IsInside(Vector3 p,float padding) => true;
    public bool IsEnabled() => true;
    public bool IsPermitted(long id) => id == 77;
}
class Player : UnityEngine.Object
{
    public static Player m_localPlayer;
    public Player transform => this;
    public Vector3 position = default;
    public long Id = 42;
    public long GetPlayerID()=>Id;
    public bool IsDead()=>false;
    public float Health = 100;
    public float GetHealth()=>Health;
}
class UserInfo
{
    public static UserInfo GetLocalUser()=>new();
    public long UserId => 1;
    public long m_id => 2;
}
class ZNetPeer
{
    public ZDOID m_characterID = new(1);
    public long m_playerID = 42;
    public long m_uid = 9;
    public ZRpc m_rpc = new();
    public UserInfo m_userInfo = new();
    public bool IsReady()=>true;
}
class ZRpc { public bool Connected=true; public bool IsConnected()=>Connected; }
class ZNet : UnityEngine.Object
{
    public static ZNet instance = new();
    public bool HaveStopped = false;
    public bool Server = true;
    public bool IsServer() => Server;
    public ZNetPeer Peer = new();
    public static long GetUID()=>100;
    public ZNetPeer GetPeer(long uid) => uid==Peer.m_uid ? Peer : null;
    public ZNetPeer GetServerPeer() => Server ? null : Peer;
    public int ListReads;
    public List<ZNetPeer> GetPlayerList() { ListReads++; return [Peer]; }
}
class ZNetScene : UnityEngine.Object
{
    public static ZNetScene instance = new();
    public Dictionary<int,GameObject> m_namedPrefabs = new();
    public List<GameObject> m_prefabs = [new() { name="Player", Avatar=new Player() }];
    public Dictionary<ZDOID,GameObject> Live = new();
    public GameObject FindInstance(ZDOID id)=>Live.GetValueOrDefault(id);
    public GameObject GetPrefab(int hash) => m_prefabs.Find(p=>p.name.GetStableHashCode()==hash);
}
static class ZDOVars { public const string s_health="health", s_playerID="id", s_creator="creator", s_enabled="enabled", s_permitted="permitted"; }
class ZDO
{
    public ZDOID m_uid = new(1);
    public Vector3 Position = default;
    public long Owner = 9, Id = 42;
    public int OwnerRevision = 1;
    public uint DataRevision;
    public float Health = 10;
    public string Prefab = "Player";
    public bool IsValid()=>true;
    public Vector3 GetPosition()=>Position;
    public long GetLong(string key) => key == "id" ? Id : key == "creator" ? 808 : 0;
    public int GetInt(string key)=>0;
    private readonly Dictionary<int, int> fields = new();
    public int GetInt(int key) => fields.GetValueOrDefault(key);
    public void Set(int key, int value) => fields[key] = value;
    public string Input;
    public string GetString(string key) => Input ?? "";
    public void Set(string key, string value) => Input = value;
    public bool IsOwner() => Owner == 9;
    public float GetFloat(string key,float fallback)=>Health;
    public int GetPrefab()=>Prefab.GetStableHashCode();
    public bool GetBool(string key,bool fallback)=>fallback;
    public long GetOwner()=>Owner;
}
class ZDOMan
{
    public static ZDOMan instance = new();
    public ZDO Character = new();
    public List<ZDO> Objects = new();
    public int SectorReads;
    public ZDO GetZDO(ZDOID id)=>Character;
    public void FindObjects(Vector2s sector,List<ZDO> objects,HashSet<ZoneSystem.SectorIndex> seen)
    {
        SectorReads++;
        foreach (var z in Objects) if (ZoneSystem.GetZone(z.Position) == sector) objects.Add(z);
    }
}

class ZNetView : UnityEngine.Object
{
    public ZDO State = new();
    public bool IsValid() => true;
    public bool IsOwner() => State.Owner == 9;
    public ZDO GetZDO() => State;
}
class Smelter : Behaviour {}
static class SmelterHold { public static void Release(Smelter station) => throw new InvalidOperationException(); }
partial class Container : Behaviour { public ZNetView m_nview => View; }
static class VehicleAccess { public static bool Busy(ZDOID id) => false; }
static class PlacementRules { internal static bool Enabled = true; }
namespace AllInOne.Logistics { static partial class LogisticsModule { public static bool Reserved(ZDO state) => false; } }
static class Loc { public static string T(string key, Exception e) => e.Message; }
static class AllInOnePlugin
{
    public class Entry<T> { public T Value; }
    public static Entry<bool> StationRangeEnabled = new();
    public static Entry<float> StationBuildRange = new();
    public static class Log { public static void LogWarning(string msg)=>throw new Exception(msg); }
}
static class ResourceRules { public static float CraftRange = 25; }
