// In-memory Unity world for Blueprint.Capture. No networking is simulated.
using UnityEngine;
namespace HarmonyLib
{
    static class AccessTools
    {
        public delegate T FieldRef<T>();
        public static object Field(Type type, string name) => Piece.All;
        public static System.Reflection.MethodInfo Method(Type type, string name) => type.GetMethod(name);
        public static FieldRef<T> StaticFieldRefAccess<T>(object field) => () => (T)field;
    }
}
namespace UnityEngine
{
    record struct Vector3(float x, float y, float z)
    {
        public static float Distance(Vector3 a, Vector3 b) => MathF.Abs(a.x - b.x);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
    }
    record struct Vector2(float x, float y) { public float magnitude => MathF.Sqrt(x*x + y*y); }
    record struct Quaternion(float x, float y, float z, float w)
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion operator *(Quaternion a, Quaternion b) => b;
        public static Vector3 operator *(Quaternion a, Vector3 b) => b;
    }
    static class LayerMask { public static int NameToLayer(string name) => 1; }
    partial class GameObject : UnityObject {
        public bool activeSelf => true;
        public Transform transform = new();
        public void SetActive(bool active){}
        public T[] GetComponentsInChildren<T>() => [];
         public string name => "piece"; public int layer => 0; }
    class Transform { public Vector3 position; public Quaternion rotation => default; }
    class UnityObject { public static implicit operator bool(UnityObject o) => o != null; }
}
partial class Piece : UnityObject
{
    public static List<Piece> All = new();
    public Container Child;
    public readonly ZNetView View = new();
    public readonly GameObject gameObject = new();
    public readonly Transform transform = new();
    public int ContainerWalks;
    public T GetComponentInChildren<T>(bool inactive) where T:class { ContainerWalks++; return Child as T; }
    public T GetComponent<T>() where T:class => View as T;
    public void GetComponentsInChildren<T>(bool inactive, List<T> list)
    {
        ContainerWalks++;
        list.Clear();
        if (Child is T box) list.Add(box);
    }
}
class ZNetView : UnityObject
{
    public ZDO Record = new();
    public bool IsValid() => true;
    public bool IsOwner() => true;
    public ZDO GetZDO() => Record;
}
partial class ZDO
{
    public bool IsOwner() => true;
    public bool GetBool(string key) => false;
    public string GetString(string key) => "";
    public int GetInt(string key, int fallback = 0) => fallback;
    public void Set(string key, object value) { }
    public int Serializations;
    public long Creator;
    public bool IsValid() => true;
    public long GetLong(int key) => Creator;
    public void Serialize(ZPackage pkg) => Serializations++;
}
static class ZDOVars { public const int s_creator = 1; }
partial class ZPackage { public byte[] GetArray() => []; }
class Container : UnityObject
{
    public enum PrivacySetting { Public, Private }
    public PrivacySetting m_privacy;
    public ZNetView m_nview;
    public bool Open, Permitted = true;
    public bool CheckAccess(long id) => Permitted;
    public bool IsInUse() => Open;
}
partial class Player : Humanoid
{
    public static Player m_localPlayer = new();
    public long GetPlayerID() => 1;
}
static class PrivateArea
{
    public static bool Allowed = true;
    public static bool CheckAccess(Vector3 point, float radius, bool flash) => Allowed;
}
namespace AllInOne.MultiUser
{
    static class ChestRequests { public static bool Busy; public static bool Blocked(ZDO record) => Busy; }
}
static class DataPaths
{
    public static string Blueprints, LegacyBlueprints;
    public const string BlueprintExtension = ".aiobp";
}

class SwitchSetting { public bool Value = true; }
namespace PlanBuild
{
    static class Config
    {
        public static SwitchSetting AllowBlueprintRune = new(), AllowDirectBuildConfig = new(), AllowTerrainmodConfig = new();
    }
}
static class AllInOnePlugin
{
    public static SwitchSetting AutoRepair = new();
    public static SwitchSetting BlueprintEnabled = new(), BlueprintCopyTerrain = new();
}
