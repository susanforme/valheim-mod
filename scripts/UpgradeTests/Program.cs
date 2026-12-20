using ExtraSlots;
using AllInOne.Storage;
using static AllInOne.InventoryFeatures.UpgradeEquipment;

static void Check(bool result, string reason)
{
    if (!result) throw new InvalidOperationException(reason);
}

static void Upgrade(bool worn = true, bool inSlot = true, bool moved = false, int created = 1,
    bool removed = true, bool run = true, bool failed = false, bool alreadyWorn = false, bool switched = false,
    bool kept = false, bool duplicate = true)
{
    var player = Player.m_localPlayer = new();
    var bag = Slots.PlayerInventory = player.GetInventory();
    var source = new ItemDrop.ItemData("Sword", inSlot ? 10 : 1);
    var spare = new ItemDrop.ItemData("Sword", 3);
    bag.m_inventory.Add(source);
    if (duplicate) bag.m_inventory.Add(spare);
    KeptItems.AllInOne_LoadKeptItems(player);
    if (kept) KeptItems.Toggle(player, source);
    if (worn) player.Worn = source;
    AllInOne_CaptureUpgrade(new() { m_craftUpgradeItem = source }, player, run, out var state);
    if (removed)
    {
        bag.m_inventory.Remove(source);
        KeptItems.AllInOne_InventoryChanged(player);
        player.Worn = null;
    }
    var result = new ItemDrop.ItemData("Sword", moved ? 4 : source.m_gridPos.x);
    if (created == 0) bag.m_inventory.Add(new("Iron", 2));
    if (created > 0) bag.m_inventory.Add(result);
    if (created > 1) bag.m_inventory.Add(new("Sword", 5));
    if (alreadyWorn) player.Worn = result;
    if (switched) Player.m_localPlayer = new();
    AllInOne_RestoreUpgrade(player, state, failed ? new Exception() : null);
    bool success = removed && created == 1 && run && !failed && !switched;
    Check(player.EquipCount == (success && worn && !alreadyWorn ? 1 : 0), "Unexpected equip count");
    if (success && worn) Check(player.Worn == result, "Did not restore upgraded item");
    if (success && (worn || inSlot)) Check(source.m_gridPos == result.m_gridPos, "Lost original position");
    Check(player.Worn != spare && spare.m_gridPos.x == 3, "Touched unrelated duplicate");
    bool shouldKeep = kept && (duplicate || !removed || success);
    Check(KeptItems.Contains("Sword") == shouldKeep && player.m_customData.ContainsKey(SaveKeys.KeptItems) == shouldKeep,
        "Wrong kept state after upgrade");
    if (!worn && !inSlot && moved) Check(result.m_gridPos.x == 4, "Moved a regular bag item");
}

Upgrade();
Upgrade(moved: true);
Upgrade(inSlot: false);
Upgrade(worn: false, moved: true);
Upgrade(worn: false, inSlot: false);
Upgrade(created: 0);
Upgrade(created: 2);
Upgrade(removed: false);
Upgrade(run: false);
Upgrade(failed: true);
Upgrade(alreadyWorn: true);
Upgrade(switched: true);
Upgrade(kept: true, duplicate: false);
Upgrade(kept: true, duplicate: false, worn: false, inSlot: false, moved: true);
Upgrade(kept: true, duplicate: false, created: 0);
Upgrade(kept: true, created: 0);
Upgrade(kept: true, duplicate: false, switched: true);
Console.WriteLine("Worn and stored upgrades, slot restoration, duplicates, breakage, cancellation and player changes passed.");

namespace HarmonyLib
{
    internal class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type t, string name) {} }
    internal class HarmonyPostfix : Attribute { }
    internal class HarmonyPrefix : Attribute { }
    internal class HarmonyFinalizer : Attribute { }
    internal class HarmonyPriority(int priority) : Attribute { public int Order => priority; }
    internal static class Priority { public const int Last = 0; }
}
namespace ExtraSlots
{
    internal static class ExtraSlots { internal static void LogWarning(string message) => throw new Exception(message); }
    internal static class Slots
    {
        internal static Inventory PlayerInventory;
        internal record Slot(bool IsEmptySlot);
        internal static Slot GetSlotInGrid(Vector2i position) => position.x >= 10 ? new(false) : null;
    }
}
internal static class Settings { internal static bool Ready => true; }
internal static class SaveKeys { internal const string KeptItems = "kept"; }
internal class InventoryGrid
{
    internal Inventory m_inventory = new();
    public void DropItem() {}
}
internal record struct Vector2i(int x);
internal static class ItemDrop
{
    internal record Prefab(string name)
    {
        public static implicit operator bool(Prefab prefab) => prefab != null;
    }
    internal class ItemData(string name, int pos)
    {
        internal ItemData m_shared => this;
        internal string m_name => m_dropPrefab.name;
        internal int m_stack = 1;
        internal readonly Prefab m_dropPrefab = new(name);
        internal Vector2i m_gridPos = new(pos);
    }
}
internal class InventoryGui
{
    internal ItemDrop.ItemData m_craftUpgradeItem;
    public void DoCrafting(Player player) { }
}
internal class Inventory
{
    internal readonly List<ItemDrop.ItemData> m_inventory = new();
    internal bool ContainsItem(ItemDrop.ItemData item) => m_inventory.Contains(item);
}
internal class Player
{
    internal static Player m_localPlayer;
    internal bool m_isLoading => false;
    internal readonly Dictionary<string, string> m_customData = new();
    internal int EquipCount;
    internal ItemDrop.ItemData Worn;
    private readonly Inventory bag = new();
    public static implicit operator bool(Player p) => p != null;
    internal bool IsDead() => false;
    internal Inventory GetInventory() => bag;
    internal bool IsItemEquiped(ItemDrop.ItemData item) => Worn == item;
    internal bool EquipItem(ItemDrop.ItemData item, bool triggerEquipEffects)
    {
        if (triggerEquipEffects || !bag.ContainsItem(item)) throw new Exception("Invalid replacement");
        EquipCount++;
        Worn = item;
        return true;
    }
}
internal static class PlayerInventoryOperations
{
    internal static class ItemReferenceComparer
    {
        internal static IEqualityComparer<ItemDrop.ItemData> Instance => ReferenceEqualityComparer.Instance;
    }
    internal static void Move(ItemDrop.ItemData item, Vector2i position) => item.m_gridPos = position;
}
