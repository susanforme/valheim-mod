using UnityEngine;
using AllInOne;

static class RepairTests
{
    internal static void Run()
    {
        var p = Player.m_localPlayer = new() { Station = new() };
        var wood = new ItemDrop.ItemData { m_useDurability = true, stationAllows = true };
        var iron = new ItemDrop.ItemData { m_useDurability = true };
        var fragile = new ItemDrop.ItemData { m_useDurability = true, m_canBeReparied = false };
        var tool = new ItemDrop.ItemData { m_useDurability = true };
        var material = new ItemDrop.ItemData();
        p.GetInventory().Items.AddRange([wood, iron, fragile, material]);
        p.Bag.Items.Add(tool);
        AutoRepair.Poll();
        if (wood.m_durability != 10 || iron.m_durability != 5 || tool.m_durability != 5 || p.Skill != .5f)
            throw new Exception("Ordinary station ignored restrictions");
        int beforeBench = p.GetInventory().Changes;
        if (ValheimWorks.RepairItems.All(p) != 1 || tool.m_durability != 5)
            throw new Exception("Standalone repair requires no AllInOne bag");
        ValheimWorks.RepairItems.EquippedBag = player => player.Bag;
        if (ValheimWorks.RepairItems.All(p) != 1) throw new Exception("Equipped backpack ignored");
        AutoRepair.Poll();
        if (ValheimWorks.RepairItems.All(p) != 0) throw new Exception("Repaired intact items twice");
        if (iron.m_durability != 10 || tool.m_durability != 10 || fragile.m_durability != 5 ||
            material.m_durability != 5 || p.Skill != 1.5f || p.GetInventory().Changes != beforeBench + 1 || p.Bag.Changes != 1)
            throw new Exception("Repair bench skipped a backpack, repaired invalid items or awarded duplicate skill");
        Console.WriteLine("Ordinary station limits, bench repair, backpack, exclusions and duplicate skill checks passed");
    }
}

class Inventory
{
    public bool ItemCheated(object requirements) => false;
    public readonly List<ItemDrop.ItemData> Items = [];
    public int Changes;
    public void Changed() => Changes++;
    public void GetWornItems(List<ItemDrop.ItemData> list) =>
        list.AddRange(Items.Where(i => i.m_shared.m_useDurability && i.m_durability < i.GetMaxDurability()));
}
class InventoryGui
{
    public static InventoryGui instance = new();
    public static bool IsVisible() => true;
    public bool CanRepair(ItemDrop.ItemData item) => item.m_shared.m_canBeReparied && item.stationAllows;
}
class CraftingStation : Component
{
    public bool CheckUsable(Player player, bool showMessage) => true;
    public CraftingStation m_repairItemDoneEffects => this;
    public void Create(Vector3 position, Quaternion rotation) { }
}
partial class Player
{
    private readonly Inventory carried = new();
    public readonly Inventory Bag = new();
    public CraftingStation Station;
    public float Skill;
    public Inventory GetInventory() => carried;
    public CraftingStation GetCurrentCraftingStation() => Station;
    public void RaiseSkill(Skills.SkillType type, float amount) => Skill += amount;
    public void Message(MessageHud.MessageType type, string message) { }
}
static class MessageHud { public enum MessageType { Center } }
static class Loc { public static string T(string key, params object[] args) => key; }
static class Mathf { public static float Clamp01(float value) => Math.Clamp(value, 0, 1); }
namespace ValheimWorks
{
    static class ManualInputs { internal static void Changed(Inventory inventory) => inventory.Changed(); }
}
