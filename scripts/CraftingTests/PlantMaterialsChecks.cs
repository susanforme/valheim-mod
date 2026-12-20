using System;
using System.Collections.Generic;

class Piece
{
    public sealed class Requirement(string item, int amount)
    {
        public readonly Drop m_resItem = new(item);
        public int m_amount = amount;
        public bool m_upgraderResource;
        public int GetAmount(int level) => level == 0 ? m_amount : throw new InvalidOperationException();
    }
    public sealed class Drop(string name) : SceneObject
    {
        public Drop m_itemData => this;
        public Drop m_shared => this;
        public string m_name => name;
    }
}
class Inventory : Dictionary<string, int>
{
    public int CountItems(string name) => this.GetValueOrDefault(name);
}
static class Game { public static int m_worldLevel; }
namespace AllInOne.Logistics
{
    class StockBox : Inventory { public bool Writable = true; }
    static class BaseStock { public static bool Inside = true; public static int Generation; }
}

namespace AllInOne.InventoryFeatures.Recipes
{
    sealed class CraftingContext : IDisposable
    {
        public static CraftingContext Enter() => new();
        public void Dispose() { }
    }
}
namespace AllInOne
{
    internal static partial class CraftFromContainers
    {
        enum MaterialUse { Plant }
        static readonly AllInOne.Logistics.StockBox Chest = new();
        static int searches;
        static int ReservedPlants(Piece.Requirement[] requirements, string name) => 0;
        static bool enabled, reserve;
        static bool Reserve(bool building) => building && reserve;
        static bool UsesContainers(Player player) => enabled;
        static List<AllInOne.Logistics.StockBox> MaterialBoxes(int center, MaterialUse use, bool ordered = false) { ++searches; return [Chest]; }
        static int Stored(List<AllInOne.Logistics.StockBox> boxes, string name, int wanted, bool building) =>
            building ? Math.Min(wanted, Available(boxes[0], name)) : throw new InvalidOperationException();
        static int Available(Inventory bag, string name) =>
            MaterialBudget.Available(bag.CountItems(name), bag.CountItems(name), bag is AllInOne.Logistics.StockBox && reserve);
        static List<Source> Sources(Player player, bool ordered, MaterialUse use)
        {
            var box = PlantBoxes(player)[0];
            return [new(player, player.GetInventory(), null), new(player, box, box)];
        }
        readonly struct Source : IMaterialSource
        {
            readonly Inventory bag;
            public Source(Player player, Inventory inventory, AllInOne.Logistics.StockBox box) => bag = inventory;
            public object Identity => bag;
            public int Count(string name, int quality) => quality == -1 ? Available(bag, name) : throw new InvalidOperationException();
            public bool CanWrite => bag is not AllInOne.Logistics.StockBox box || box.Writable;
            public bool Acquire() => CanWrite;
            public void Spend(string name, int quality, int amount) => bag[name] -= amount;
        }

        internal static void CheckPlantMaterials()
        {
            static void Check(bool valid, string reason)
            {
                if (!valid) throw new InvalidOperationException(reason);
            }
            const string seeds = "$item_carrotseeds", carrot = "$item_carrot";
            Piece.Requirement[] crop = [new(seeds, 1)], seedCrop = [new(carrot, 1)];
            var player = new Player();
            var bag = player.GetInventory();
            bag[seeds] = 4;
            enabled = true;
            Chest.Writable = false;
            Check(PlantingLimit(player, crop, 4) == 4, "Personal seeds missing");
            for (int i = 0; i < 4; ++i)
                Check(PreparePlant(player, crop, out var plan) && plan.Commit() && !plan.Commit(), "Personal cell payment");
            Check(searches == 0 && bag[seeds] == 0, "A funded planting searched chests or paid twice");
            Chest[seeds] = 6;
            bag[seeds] = 1;
            Check(PlantingLimit(player, seedCrop, 1, out var missing) == 0 && missing == (carrot, 1, 0),
                "Seed carrot requires a carrot, not another seed");
            bag[carrot] = 1;
            Check(PreparePlant(player, seedCrop, out var seedPlan) && seedPlan.Commit() && bag[carrot] == 0 &&
                bag[seeds] == 1, "Seed crop consumed the wrong ingredient");
            crop[0].m_amount = 2;
            reserve = true;
            Check(PlantingLimit(player, crop, 5) == 3 && PlantingLimit(player, crop, 1) == 1, "Combined seed count");
            Check(!PreparePlant(player, crop, out var waiting) && waiting.AwaitingHandoff && !waiting.Commit() &&
                bag[seeds] == 1 && Chest[seeds] == 6, "Failed ownership handoff consumed stock");
            Chest.Writable = true;
            searches = 0;
            BeginPlantBatch(player);
            for (int i = 3; i > 0; --i)
                Check(PlantingLimit(player, crop, 5) == i && PreparePlant(player, crop, out var plan) && plan.Commit(),
                    "Mixed inventory and chest payments diverged from preview");
            EndPlantBatch();
            Check(searches == 1, "Repeated plant candidate search in a single batch");
            Check(!PreparePlant(player, crop, out _) && Chest[seeds] == 1 && bag[seeds] == 0, "Box reserve consumed");
            enabled = false;
            Chest[seeds] = 100;
            bag[seeds] = 1;
            Check(PlantingLimit(player, crop, 1, out missing) == 0 && missing == (seeds, 2, 1) &&
                !PreparePlant(player, crop, out _), "Disabled shared stock bypassed");
            Piece.Requirement[] split = [new(seeds, 1), new(seeds, 1), new(carrot, 1) { m_upgraderResource = true }];
            bag[seeds] = 2;
            Check(PlantingLimit(player, split, 4) == 1, "Split charges");
            Check(PreparePlant(player, split, out var stale), "Prepare changed stock");
            bag[seeds] = 1;
            Check(!stale.Commit() && bag[seeds] == 1, "Click used stale preview inventory");
            enabled = true;
            reserve = false;
            searches = 0;
            bag[seeds] = 0;
            Chest[seeds] = 12;
            for (int i = 0; i < 500; ++i)
                Check(PreviewPlantingLimit(player, crop, 3) == 3, "Repeated preview lost the stock");
            Check(searches == 1, "Stationary preview rescanned the same warehouse");
            Check(PreviewPlantingLimit(player, crop, 500) == 6 && searches == 2, "Larger grid used truncated stock");
            bag[seeds] = 2;
            Check(PreviewPlantingLimit(player, crop, 500) == 7 && searches == 2, "Personal changes invalidated box stock");
            reserve = true;
            Check(PreviewPlantingLimit(player, crop, 500) == 6 && searches == 3, "Reserve change ignored");
            Chest[seeds] = 3;
            Check(PlantingLimit(player, crop, 500) == 2, "Placement used the preview cache");
            ++Logistics.BaseStock.Generation;
            Check(PreviewPlantingLimit(player, crop, 500) == 2, "Warehouse snapshot change ignored");
            Chest[seeds] = 5;
            ++Game.m_worldLevel;
            Check(PreviewPlantingLimit(player, crop, 500) == 3, "World level change ignored");
            Chest[seeds] = 0;
            Logistics.BaseStock.Inside = false;
            Check(PreviewPlantingLimit(player, crop, 500) == 1, "Stale base cache after leaving");
            ResetPlantPreview();
            Logistics.BaseStock.Inside = true;
            Check(PreviewPlantingLimit(player, crop, 500) == 1, "Cached stock crossed sessions");
            Console.WriteLine("Carrot and seed-carrot planting costs, handoff, per-cell payments and shortages passed.");
        }
    }
}
