// Offline runtime substitutes. The query, filtering and commit paths are the production source.
namespace UnityEngine
{
    class Object { public static implicit operator bool(Object value) => value != null; }
    record struct Vector3(float x)
    {
        public static Vector3 operator -(Vector3 l, Vector3 r) => new(l.x-r.x);
        public float sqrMagnitude => x*x;
    }
    class GameObject : Object
    {
        public readonly ZNetView View = new();
        public GameObject transform => this;
        public Vector3 position = new(0);
        public T GetComponent<T>() where T:class => View as T;
        public T GetComponentInParent<T>() where T:class => new Piece() as T;
    }
}
static class ZDOVars { public const int s_creator = 1; }
class ZDO : UnityEngine.Object
{
    public long Creator = 42;
    public long GetLong(int key) => Creator;
    public bool IsValid() => true;
}
class ZNetView : ZDO
{
    public bool Owner = true;
    public int OwnerRevision;
    public bool IsOwner() => Owner;
    public ZNetView GetZDO() => this;
    public bool HasOwner() => true;
    public void ClaimOwnership() => throw new Exception("Unexpected claim");
    public bool GetBool(string key) => false;
    public string GetString(string key) => "";
}
class Piece : UnityEngine.Object { public long GetCreator() => 42; public bool IsPlacedByPlayer() => true; }
class Vagon : UnityEngine.Object { public bool InUse() => false; }
class Ship : UnityEngine.Object {}
class Incinerator : UnityEngine.Object {}
class TombStone : UnityEngine.Object {}
namespace PlanBuild.Plans { class PlanPiece : UnityEngine.Object {} }
class Player : UnityEngine.Object
{
    public static Player m_localPlayer => throw new Exception("Dedicated server accessed a local player");
    public long GetPlayerID() => 7;
}
class ZNet : UnityEngine.Object
{
    public static ZNet instance = new();
    public bool IsServer() => true;
    public static bool IsOpenServer() => true;
}
static class Game { public const int m_worldLevel = 0; }
class Container(float x, int count) : UnityEngine.GameObject
{
    public enum PrivacySetting { Public, Private }
    public PrivacySetting m_privacy;
    public ZNetView m_nview => View;
    public bool Access = true, Open, Busy, m_checkGuardStone = true;
    public int Saves, Loads, AccessChecks;
    public Vagon m_wagon => null;
    public Container m_defaultItems => null;
    public List<object> m_drops => null;
    public new Container transform => this;
    public new UnityEngine.Vector3 position => new(x);
    private readonly Inventory inv = new() { m_inventory = [new() { m_stack=count, m_cheated=true }] };
    public Inventory GetInventory() => inv;
    public bool m_loading => false;
    public bool CheckAccess(long id) { AccessChecks++; return Access && id == 42; }
    public void Save() => Saves++;
    public Action Loaded;
    public void Load() { Loads++; Loaded?.Invoke(); }
}
class ItemDrop : UnityEngine.Object
{
    public UnityEngine.GameObject gameObject = new();
    public ItemData m_itemData = new();
    public class ItemData
    {
        public UnityEngine.GameObject m_dropPrefab;
        public bool m_cheated;
        public byte m_worldLevel;
        public ItemData m_shared => this;
        public string m_name => "Wood";
        public int m_stack = 1;
        public ItemData Clone() => (ItemData)MemberwiseClone();
    }
}
class Inventory
{
    public List<ItemDrop.ItemData> m_inventory = new();
    public int CountItems(string name) => m_inventory.Where(i => i.m_name == name).Sum(i => i.m_stack);
    public bool HaveItem(string name) => CountItems(name) > 0;
    public ItemDrop.ItemData GetItem(string name) => m_inventory.FirstOrDefault(i => i.m_name == name);
    public bool RemoveItem(ItemDrop.ItemData item, int amount)
    {
        if (!m_inventory.Contains(item) || item.m_stack < amount) return false;
        if ((item.m_stack -= amount) == 0) m_inventory.Remove(item);
        return true;
    }
    public void Changed() {}
}
namespace AllInOne
{
    static class SaveKeys { public const string ChestIgnore = "ignore", ChestReceipts = "receipts"; }
    static class Settings { public static bool Ready = true, Dedicated = true; }
    static class ResourceTurn { public static bool CanAutomate(Container box) => !box.Busy; }
    static class ContainerScanner
    {
        public static List<Container> All = new();
        public static int Searches;
        public static List<Container> Candidates(UnityEngine.Vector3 position, float radius) { Searches++; return All; }
        public static bool IsOpen(Container box) => box.Open;
    }
    static class ChestHandoff
    {
        public static bool Acquire(Container box) { box.Load(); return true; }
        public static void Prefetch(Container box) => throw new Exception("Unexpected transfer");
    }
    namespace Logistics { static class LogisticsModule { public static bool Reserved(ZNetView zdo) => false; } }
    static class WorldAccess
    {
        public static bool Permit = true;
        public static bool CanChange(UnityEngine.Vector3 pos, long id) => Permit && id == 42;
    }
    namespace MultiUser
    {
        static class DrawerRules { public static bool Accepts(Container box, ItemDrop.ItemData item) => true; }
        static class ChestOrder
        {
            public const int Any = -1;
            public static Inventory Copy(Inventory inv) => new() { m_inventory = inv.m_inventory.Select(i => i.Clone()).ToList() };
            public static int Capacity(Inventory inv, ItemDrop.ItemData item, int slot) => 50 - inv.CountItems(item.m_shared.m_name);
            public static ItemDrop.ItemData Portion(ItemDrop.ItemData item, int n) => new() { m_stack = n };
            public static bool Insert(Inventory inv, ItemDrop.ItemData item, int slot) { inv.m_inventory.Add(item); return true; }
        }
    }
}
