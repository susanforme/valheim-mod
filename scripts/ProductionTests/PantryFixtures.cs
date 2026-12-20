using BepInEx.Configuration;
using UnityEngine;

record struct ZDOID(int Id);
class ZNetScene : UnityEngine.Object
{
    public static ZNetScene instance = new();
    public GameObject Prefab;
    public GameObject GetPrefab(int id) => Prefab;
    public void Shutdown() {}
}
class ZDOMan
{
    public static ZDOMan instance = new();
    public ZDO Station;
    public ZDO GetZDO(ZDOID id) => Station?.m_uid == id ? Station : null;
    public void ForceSendZDO(ZDOID id) {}
}
class Character { public bool IsDead() => false; }
class Tameable : GameObject
{
    public readonly MonsterAI Ai = new();
    public bool IsHungry() => true;
    public new bool TryGetComponent<T>(out T value) where T : class =>
        (value = View as T ?? Ai as T ?? new Character() as T) != null;
}
class MonsterAI : GameObject
{
    public List<ItemDrop> m_consumeItems = [new()];
    public Action<ItemDrop> m_onConsumedItem => null;
}
class ZSyncAnimation { public void SetTrigger(string name) {} }
class Effects { public void Create(Vector3 position, Quaternion rotation) {} }
static class Strings { public static int GetStableHashCode(this string name) => name.GetHashCode(); }
namespace UnityEngine
{
    record struct Quaternion { public static Quaternion identity => default; public static Vector3 operator *(Quaternion q, Vector3 v) => v; }
    static class Time { public static float unscaledTime, time; }
}
namespace BepInEx.Configuration
{
    class AcceptableValueRange<T> { public AcceptableValueRange(T min, T max) {} }
    class Definition { public string Section => "Pantry"; }
    class Entry { public Definition Definition => new(); }
    class ConfigEntry<T>(T value) : Entry { public T Value => value; }
    class Changed { public Entry ChangedSetting => new(); }
    class ConfigFile { public event Action<object, Changed> SettingChanged { add {} remove {} } }
}
namespace HarmonyLib
{
    class HarmonyPostfix : Attribute {}
    class HarmonyPrefix : Attribute {}
    static partial class AccessTools
    {
        public delegate ref TField FieldRef<T, TField>(T value);
        public static FieldRef<T,TField> FieldRefAccess<T,TField>(string name) => throw new Exception("Unexpected commit");
    }
}
namespace AllInOne
{
    static partial class Settings
    {
        public static ConfigFile File = new();
        public static ConfigEntry<T> Module<T>(string section, string key, T value, string group, string label,
            string help, AcceptableValueRange<T> range = null) => new(value);
    }
    static class Loc { public static string T(string key, params object[] args) => key; public static string GameText(string key) => key; }
    static class FeaturePolicy { public static HashSet<string> ReadSet(string text) => new(); }
    static class ChestSizes { public static bool IsChest(Container box) => true; public static string Key(GameObject go) => go.name; }
    static class WardAccess { public static bool Allows(Vector3 pos, long id) => true; }
    namespace Domestication
    {
        static class TameModule { public static bool Active => true; public static bool CanEat(ZDO animal) => true; }
    }
    namespace Pantry
    {
        static class PantryAuthority
        {
            public static void Tick() {}
            public static void Clear() {}
            public static bool Request(ZDOID id, ZDOID chest, int food, int token) => throw new Exception("Unexpected request");
        }
    }
}
