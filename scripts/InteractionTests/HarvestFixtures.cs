using UnityEngine;
namespace HarmonyLib
{
    class HarmonyPrefixAttribute : Attribute { }
    class HarmonyPatchAttribute(Type target, string name) : Attribute
    {
        public string Target => target.Name + "." + name;
    }
}
namespace UnityEngine
{
    static class Time { public static float time = 1, unscaledTime = 1; }
    partial class GameObject
    {
        public bool activeInHierarchy = true;
        public Component Parent;
        public T GetComponentInParent<T>() where T:class => Parent as T;
    }
    class Component : UnityObject
    {
        public readonly GameObject gameObject = new();
        public Transform transform => gameObject.transform;
        public readonly ZNetView View = new();
        public T GetComponent<T>() where T:class => View as T;
    }
}
interface Interactable { void Interact(Player actor, bool hold, bool alt) {} }
class Beehive : Component, Interactable { public int GetHoneyLevel() => 0; }
class Pickable : Component, Interactable
{
    public ZNetView m_nview => View;
    public bool Ready = true;
    public bool CanBePicked() => Ready;
    public int Picks;
    public void Interact(Player actor, bool hold, bool alt)
    {
        if (!AllInOne.Planting.AreaHarvest.Sweeping || hold || alt) throw new Exception("Not a fresh area pick");
        Picks++;
    }
    public bool GetPicked() => false;
    public int GetEnabled => 1;
    public float m_respawnTimeMinutes => 0;
    public bool m_hideWhenPicked => false;
}
class Humanoid : UnityObject { public bool IsOwner() => true; }
partial class Player
{
    public bool InDodge() => false;
    public bool InAttack() => false;
    public float m_lastHoverInteractTime => 0;
}
partial class Config
{
    public bool EnableBulkHarvest => true;
    public bool AllowReplant => true;
    public int KeyboardHarvestModifierKey => 0;
}
static class ZInput { public static bool GetKey(int key, bool logWarning) => true; }
record struct ZDOID(long Id) { public static ZDOID None => default; }
partial class ZDO
{
    public ZDOID m_uid = new(1);
    public long GetOwner() => 11;
}
partial class ZPackage
{
    public int Size() => 16;
    public int GetPos() => 4;
    public ZDOID Id;
    public ZDOID ReadZDOID() => Id;
    public void Write(ZDOID id) => Id = id;
}
static class NetworkProtocol
{
    public static bool TryReadHeader(ZPackage reply) => true;
    public static ZPackage CreatePacket() => new();
    public const string HarvestConfirmed = "ack";
}
class ZRoutedRpc
{
    public static ZRoutedRpc instance = new();
    public Action<long, ZPackage> Ack;
    public void Register<T>(string name, Action<long,T> callback) => Ack = (Action<long,ZPackage>)(object)callback;
    public void InvokeRoutedRPC(long uid, string name, ZPackage packet) {}
}
static class Utils { public static string GetPrefabName(GameObject go) => "crop"; }
static partial class ModUtils
{
    public static string GetReplantPrefabKey(Pickable pickable) => "crop";
    public static readonly HashSet<Interactable> Nearby = [];
    public static bool LooseMushroom(ItemDrop drop) => true;
    public static HashSet<Interactable> FindResourcesInRadius(Component source) => Nearby;
}
class ReplantDB
{
    public static Dictionary<string, ReplantDB> Registry = new();
    public Piece Piece = new();
}
