using System.Reflection;
using UnityEngine;
namespace HarmonyLib
{
    class HarmonyPatch : Attribute
    {
        public HarmonyPatch() {}
        public HarmonyPatch(Type t) {}
        public HarmonyPatch(Type t, string name) {}
        public HarmonyPatch(string name, params Type[] signature) {}
    }
    static class Priority { public const int First = 800, Last = 0; }
    class HarmonyTargetMethods : Attribute {}
    class HarmonyFinalizer : Attribute {}
    class HarmonyPriority : Attribute { public HarmonyPriority(int priority) {} }
    static partial class AccessTools { public static MethodInfo Method(Type type, string name, Type[] signature = null) => null; }
}

namespace UnityEngine { class Component : Object { public GameObject gameObject = new(); } }
class InventoryGrid { public Inventory m_inventory; public void DropItem() {} }
class Station : Component
{
    public ZNetView m_nview = new();
    public ItemDrop m_fuelItem = new();
    public int m_maxFuel = 2;
    public float Fuel;
    public float GetFuel() => Fuel;
}
class Fireplace : Station { public void Interact() {} public bool m_canRefill = true, m_infiniteFuel = false; }
partial class Smelter : Station { public int m_maxOre = 10; }
class Fermenter : Station { public void Interact() {} }
class CookingStation : Station { public bool m_useFuel = true, m_recordCrafter = false, m_canOvercookItems = false; }
class Turret { public void UseItem() {} }
namespace LongshipUpgrades { class ShipTurret : Turret {} }
class ShieldGenerator : Station { public List<ItemDrop> m_fuelItems = new(); }
record struct Vector2i(int x, int y);
namespace AllInOne
{
    static class AllInOnePlugin
    {
        public record Entry(bool Value);
        public static Entry AutoCooking = new(true);
        public static (int Value, bool Unused) CookingReserve => (0, false);
        public static Entry InfiniteFireFuel = new(false);
        public static Entry FeedCookingStations = new(true), FeedFromContainers = new(true), ProtectRareWood = new(true);
        public class Sink { public void LogWarning(string msg) {} }
        public static Sink Log = new();
    }
    enum MaterialUse { Feed }
    enum HandoffUse { Feed }
    static partial class CraftFromContainers
    {
        public static bool Enabled => false;
        public static bool HandlesFuel => false;
        public static bool HandlesOre, FillOre;
        public static bool HandlesCooking => false;
        public static bool AllowByKey() => true;
        public static bool TryAcquire(Container box, Vector3 center, MaterialUse use) => false;
        public static List<Container> GetNearbyContainers(Vector3 pos, bool ordered, MaterialUse use) => HandlesOre ? ContainerScanner.All : throw new Exception();
        public static int GetPullAmount(Inventory inv, string name, int qty) => Math.Min(inv.CountItems(name), qty);
    }
    static class EquipmentRow { public static Vector2i FindFreeNormal(Inventory inv) => default; }
    static class ResourceRules { public const float CraftRange = 5; public static float ProductionRange(float range) => range; }
}
class Beehive : Station { public ItemDrop m_honeyItem = new(); }
class SapCollector : Station { public ItemDrop m_spawnItem = new(); }
namespace AllInOne
{
    static partial class Production
    {
        public static bool AutoLoad = false, AutoFuel = false, AutoFuelSmelters = false, AutoDeposit = false;
    }
    enum AutomationAction { Input, Fuel, Output }
    static class AutomationRules
    {
        public static AutomationAction? Denied;
        public static bool Allows(Component source, AutomationAction action) => action != Denied;
    }
}
