// Offline runtime substitutes. The query, filtering and commit paths are the production source.
namespace UnityEngine
{
    class Object { public static GameObject Instantiate(GameObject go, Vector3 p, Quaternion q) => go; public static implicit operator bool(Object value) => value != null; }
    record struct Vector3(float x)
    {
        public static Vector3 up => default;
        public static Vector3 operator +(Vector3 l, Vector3 r) => new(l.x+r.x);
        public static Vector3 operator *(Vector3 l, float n) => new(l.x*n);
        public static Vector3 operator -(Vector3 l, Vector3 r) => new(l.x-r.x);
        public float sqrMagnitude => x*x;
        public static float Distance(Vector3 a, Vector3 b) => Math.Abs(a.x - b.x);
    }
    class GameObject : Object
    {
        public Object Component;
        public GameObject gameObject => this;
        public bool TryGetComponent<T>(out T value) where T : class => (value = Component as T) != null;
        public string name;
        public readonly ZNetView View = new();
        public GameObject transform => this;
        public Quaternion rotation => default;
        public Vector3 InverseTransformPoint(Vector3 point) => point-position;
        public Vector3 position = new(0);
        public T GetComponent<T>() where T:class => View as T ?? Component as T;
        public T GetComponentInParent<T>() where T:class => new Piece() as T;
    }
}
static class ZDOVars { public const int s_creator = 1, s_fuel = 2, s_tamed = 3, s_tameLastFeeding = 4, s_cheatedQueued = 5, s_items = 6; }
class ZDO : UnityEngine.Object
{
    public ZDOID m_uid = new(1);
    public bool Owner = true;
    public long OtherOwner = 2;
    public int GetPrefab() => 1;
    public bool HasOwner() => GetOwner() != 0;
    public long GetOwner() => Owner ? ZNet.GetUID() : OtherOwner;
    public void SetOwner(long sender) { Owner = sender == ZNet.GetUID(); OtherOwner = sender; OwnerRevision++; }
    public UnityEngine.Vector3 GetPosition() => default;
    public UnityEngine.Quaternion GetRotation() => default;
    private readonly Dictionary<string,object> fields = new();
    public void Set(string key, object value) => fields[key] = value;
    public long GetLong(string key) => (long)fields.GetValueOrDefault(key, 0L);
    public int GetInt(string key, int fallback=0) => (int)fields.GetValueOrDefault(key, fallback);
    public bool GetBool(string key) => (bool)fields.GetValueOrDefault(key, false);
    public string GetString(string key) => (string)fields.GetValueOrDefault(key, "");
    public int OwnerRevision;
    public bool IsOwner() => Owner;
    public bool GetBool(int key) => true;
    public void Set(int key, long value) {}
    private readonly Dictionary<int, int> numbers = new();
    private readonly Dictionary<int, byte[]> snapshots = new();
    public void Set(int key, byte[] bytes) => snapshots[key] = bytes;
    public byte[] GetByteArray(int key) => snapshots.GetValueOrDefault(key);
    public int GetInt(int key) => numbers.GetValueOrDefault(key);
    public void Set(int key, int value) => numbers[key] = value;
    public long Creator = 42;
    public long GetLong(int key) => Creator;
    public bool Valid = true;
    public bool IsValid() => Valid;
}
class ZNetView : ZDO
{
    public float GetFloat(int key) => 0;
    public ZNetView GetZDO() => this;
    public readonly List<string> Queued = new();
    public void InvokeRPC(string rpc, string name, bool cheated)
    {
        if (!Owner || rpc != "RPC_AddOre") throw new Exception("Invalid ore dispatch");
        Queued.Add(name);
    }
    public int FuelCalls;
    public void InvokeRPC(string name)
    {
        if (!Owner || name != "RPC_AddFuel") throw new Exception("Invalid furnace dispatch");
        FuelCalls++;
    }
    public void ClaimOwnership() => throw new Exception("Unexpected claim");
}
class Piece : UnityEngine.Object { public long GetCreator() => 42; public bool IsPlacedByPlayer() => true; }
class Vagon : UnityEngine.Object { public bool InUse() => false; }
class Ship : UnityEngine.Object {}
class Incinerator : UnityEngine.Object {}
class TombStone : UnityEngine.Object {}
namespace PlanBuild.Plans { class PlanPiece : UnityEngine.Object {} }
class Humanoid : UnityEngine.GameObject { public string Last; public void Message(MessageHud.MessageType type, string text) => Last = text; public Effects m_consumeItemEffects => null; public Inventory GetInventory() => Carried; private readonly Inventory Carried = new(); }
class Player : Humanoid
{
    public bool IsDead() => false;
    public bool IsTeleporting() => false;
    public static Player Local;
    public void GetFirstRequiredItem() {}
    public void ConsumeResources() {}
    public readonly Dictionary<string,string> m_customData = new();
    public bool m_isLoading { get; set; }
    public static Player m_localPlayer => Local ?? throw new Exception("Dedicated server accessed a local player");
    public long GetPlayerID() => 42;
}
class ZNet : UnityEngine.Object
{
    public static ZNet instance = new();
    public bool Server = true;
    public bool IsServer() => Server;
    public long ClientId = 42;
    public static long GetUID() => instance.Server ? 1 : instance.ClientId;
    public ZNetPeer GetServerPeer() => PeerSession.Host;
    public DateTime Now = DateTime.UtcNow;
    public DateTime GetTime() => Now;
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
    public bool IsOwner() => View.Owner;
    public bool m_loading => false;
    public bool CheckAccess(long id) { AccessChecks++; return Access && id == 42; }
    public void Save() => Saves++;
    public Action Loaded;
    public void Load() { Loads++; Loaded?.Invoke(); }
}
class ItemDrop : UnityEngine.Object
{
    public UnityEngine.GameObject gameObject = new();
    public static readonly List<bool> Drops = new();
    public static void OnCreateNew(ItemDrop drop, bool cheated) => Drops.Add(cheated);
    public ItemData m_itemData = new();
    public class ItemData
    {
        public UnityEngine.GameObject m_dropPrefab;
        public int m_quality = 1;
        public bool m_cheated;
        public bool m_equipped, m_questItem;
        public byte m_worldLevel;
        public ItemData m_shared => this;
        public string m_name = "Wood";
        public enum ItemType { Ammo, AmmoNonEquipable, Consumable }
        public ItemType m_itemType { get; set; }
        public string m_ammoType { get; set; }
        public int GridVectorToGridIndex(int width) => 0;
        public int m_stack = 1;
        public ItemData Clone() => (ItemData)MemberwiseClone();
    }
}
class Inventory
{
    public int m_width, m_height;
    public void Save(AllInOne.ZPackage packet) => packet.Write(m_inventory.Sum(i => i.m_stack));
    public List<ItemDrop.ItemData> m_inventory = new();
    public int CountItems(string name) => m_inventory.Where(i => i.m_name == name).Sum(i => i.m_stack);
    public bool ContainsItem(ItemDrop.ItemData item) => m_inventory.Contains(item);
    public int GetWidth() => 8;
    public void GetAmmoItem() {}
    public bool HaveItem(string name) => CountItems(name) > 0;
    public ItemDrop.ItemData GetItem(string name) => m_inventory.FirstOrDefault(i => i.m_name == name);
    public void RemoveItem(string name, int amount) { if (!RemoveItem(GetItem(name), amount)) throw new Exception("Unpaid ore"); }
    public bool RemoveOneItem(ItemDrop.ItemData item) => RemoveItem(item, 1);
    public bool RemoveItem(ItemDrop.ItemData item, int amount)
    {
        if (!m_inventory.Contains(item) || item.m_stack < amount) return false;
        if ((item.m_stack -= amount) == 0) m_inventory.Remove(item);
        return true;
    }
    public List<ItemDrop.ItemData> GetAllItems() => m_inventory;
    public bool MoveItemToThis(Inventory from, ItemDrop.ItemData item, int n, int x, int y)
    {
        if (!from.RemoveItem(item, n)) return false;
        m_inventory.Add(new() { m_stack=n }); return true;
    }
    public void Changed() {}
}
namespace AllInOne
{
    class BaseCoverage
    {
        internal bool Contains(UnityEngine.Vector3 point) => point.x < 2;
    }
    static partial class LineDispatch
    {
        internal static ZDOID Needed;
        internal static void NeedStock(ZDOID id) => Needed = id;
        internal static bool Reserved(ZDO z) => false;
        internal static BaseCoverage ContainerArea(ZDO z, UnityEngine.Vector3 point) => z.GetString(SaveKeys.StationTarget) == "" ? null : new();
    }
    static partial class Settings
    {
        public static bool Ready = true, Dedicated = true;
        private static bool perStation;
        public static bool StationRules { get => Ready && perStation; set => perStation = value; }
    }
    static class ResourceTurn { public static void Defer<T>(T target, Action<T> action) => action(target); public static void ManualStation(UnityEngine.Component station) {} public static void Manual(Container box) => box.Busy = true; public static bool CanAutomate(ZDO zdo) => true; public static bool CanAutomate(Container box) => !box.Busy; }
    static class ContainerScanner
    {
        public static List<Container> All = new();
        public static readonly Dictionary<ZDOID, Container> Assigned = new();
        public static float LastRadius;
        public static Container Resolve(ZDOID id) => Assigned.GetValueOrDefault(id);
        public static int Searches;
        public static void Save(Container box) => box.Save();
        public static ZNetView GetNView(Container box) => box.View;
        public static void Refresh(Container box) => box.Load();
        public static List<Container> GetNearby(UnityEngine.Vector3 pos, float radius) => All;
        public static bool CanAccess(Container box, long actor) => box.Access;
        public static List<Container> Candidates(UnityEngine.Vector3 position, float radius) { Searches++; LastRadius = radius; return All; }
        public static bool IsOpen(Container box) => box.Open;
    }
    static class ChestHandoff
    {
        public static bool Acquire(Container box, HandoffUse use = HandoffUse.Feed) { box.Load(); return true; }
        public static List<(Container Box, ZNetView Source)> Requests = new();
        public static void Prefetch(Container box, ZNetView source = null) => Requests.Add((box, source));
    }
    namespace Logistics { static class LogisticsModule { public static bool Reserved(ZNetView zdo) => false; } }
    static class WorldAccess
    {
        public static bool PlayerFor(long sender, out long player, out UnityEngine.Vector3 position)
        {
            player = sender;
            position = default;
            return sender != 0;
        }
        public static bool Permit = true;
        public static bool Within(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float radius) => (a-b).sqrMagnitude <= radius*radius;
        public static bool CanChange(ZDO zdo, long id) => Permit;
        public static bool CanChange(UnityEngine.Vector3 pos, long id) => Permit && id == 42;
    }
    namespace MultiUser
    {
        static class DrawerRules { public static bool Allowed = true; public static bool Accepts(Container box, ItemDrop.ItemData item) => Allowed; }
        static class ChestOrder
        {
            public const int Any = -1;
            public static Inventory Copy(Inventory inv) => new() { m_inventory = inv.m_inventory.Select(i => i.Clone()).ToList() };
            public static int Capacity(Inventory inv, ItemDrop.ItemData item, int slot) => 50 - inv.CountItems(item.m_shared.m_name);
            public static ItemDrop.ItemData Portion(ItemDrop.ItemData item, int n) { var copy = item.Clone(); copy.m_stack = n; return copy; }
            public static bool Insert(Inventory inv, ItemDrop.ItemData item, int slot) { inv.m_inventory.Add(item); return true; }
        }
    }
}
