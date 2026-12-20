using System;
using System.Collections.Generic;
using UnityEngine;
using BatchChoice = (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality);

namespace AllInOne;

internal sealed partial class ProductionContainers
{
    internal static ProductionContainers ForWorkshop(Component station, float radius) =>
        new(station.gameObject, radius, checkWard: true, playerBuiltOnly: true, includeOpen: false, coal: true);

    // Whole batches only. An output of two does not fit when the stock is 99/100.
    internal bool Fits(ItemDrop product, int amount, int limit) => amount > 0 && (limit == 0 ||
        limit >= amount && product && !CountStock(product.m_itemData.m_shared.m_name, limit - amount + 1, estimate: true));

    internal (bool, bool) TryLoadBatch(ItemDrop copper, int copperCount, ItemDrop tin, int tinCount,
        int reserve, bool perBox, ItemDrop bronze = null, int limit = 0)
    {
        if (copperCount is < 0 or > 2 || tinCount is < 0 or > 1 || copperCount + tinCount == 0 ||
            !Fits(bronze, 1, limit)) return default;
        // Load checks both exact prefab counts and reserves before requesting ownership.
        // A player may have supplied either or both of the first two ingots.
        (ItemDrop, int)[] inputs = copperCount == 0 ? [(tin, tinCount)] :
            tinCount == 0 ? [(copper, copperCount)] : [(copper, copperCount), (tin, tinCount)];
        return Load((bronze, 1, inputs, 0), reserve, perBox, limit);
    }

    internal (int Index, bool Marked) TryLoadWorkshop(BatchChoice[] choices, int reserve, bool perBox,
        int limit, HashSet<string> species, int maxQuality)
    {
        if (choices == null || choices.Length == 0) return (-1, false);
        if (species == null)
        {
            // Only the selected recipe may be processed at multi-recipe stations.
            var choice = choices[0];
            if (choices.Length != 1 || choice.Quality != 0 || !choice.Product ||
                !Fits(choice.Product, choice.Amount, limit)) return (-1, false);
            // ValheimWorks sends the deficit only. An empty deficit still
            // requires the stock check above, but no chest or debit.
            if (choice.Inputs is { Length: 0 }) return (0, false);
            var result = Load(choice, reserve, perBox, limit);
            return (result.Success ? 0 : -1, result.Marked);
        }

        if (maxQuality <= 0 || species.Count == 0) return (-1, false);
        // Fish recipes all yield the same product. Compare the stock just once
        // before looking at fish, then recheck the chosen yield after handoffs.
        var product = choices[0].Product;
        if (!product || !Fits(product, 1, limit)) return (-1, false);
        var available = FishPresent(choices, species, maxQuality);
        if (available == null) return (-1, false);
        for (int quality = 1; quality <= maxQuality; ++quality)
        for (int i = 0; i < choices.Length; ++i)
        {
            var choice = choices[i];
            if (!available[i] || choice.Quality != quality || choice.Product != product ||
                !Fits(product, choice.Amount, limit)) continue;
            var result = Load(choice, reserve, perBox, limit);
            if (result.Success) return (i, result.Marked);
        }
        return (-1, false);
    }

    // The bridge supplies a shared immutable recipe array per world. Cache only
    // prefab identities and recipe indexes, never stock, access rights or settings.
    private static BatchChoice[] indexedFish;
    private static readonly Dictionary<(GameObject, int), (int Index, string Name)> FishIndex = new();

    internal static void ResetWorkshop()
    {
        indexedFish = null;
        FishIndex.Clear();
    }

    // One pass over chest contents regardless of the number of species and qualities.
    private bool[] FishPresent(BatchChoice[] choices, HashSet<string> species, int maxQuality)
    {
        if (!ReferenceEquals(choices, indexedFish))
        {
            ResetWorkshop();
            for (int i = 0; i < choices.Length; ++i)
            {
                var r = choices[i];
                if (r.Quality < 1 || r.Inputs is not { Length: 1 } || r.Inputs[0].Count != 1 || !r.Inputs[0].Item) continue;
                var fish = r.Inputs[0].Item.gameObject;
                FishIndex[(fish, r.Quality)] = (i, fish.name);
            }
            indexedFish = choices;
        }
        bool[] available = null;
        bool all = species.Contains("*");
        foreach (var box in Boxes)
        {
            if (!Eligible(box)) continue;
            foreach (var stack in box.GetInventory().GetAllItems())
            {
                if (!stack.m_dropPrefab || stack.m_worldLevel < Game.m_worldLevel || stack.m_quality < 1 || stack.m_quality > maxQuality || stack.m_stack <= 0) continue;
                if (FishIndex.TryGetValue((stack.m_dropPrefab, stack.m_quality), out var match) &&
                    (all || species.Contains(match.Name)))
                    (available ??= new bool[choices.Length])[match.Index] = true;
            }
        }
        return available;
    }

    private readonly struct Debit(Container box, ItemDrop.ItemData item, int amount, GameObject prefab,
        int quality, int minimum, bool first)
    {
        internal readonly Container Box = box;
        internal readonly ItemDrop.ItemData Item = item;
        internal readonly int Amount = amount, Stack = item.m_stack;
        internal readonly int Epoch = box.m_nview.GetZDO().OwnerRevision;
        internal readonly GameObject Prefab = prefab;
        internal readonly int Quality = quality, Minimum = minimum;
        internal readonly bool First = first;
    }

    private static bool Matches(ItemDrop.ItemData item, GameObject prefab, int quality) =>
        item.m_dropPrefab == prefab && item.m_stack > 0 && !item.m_equipped && !item.m_shared.m_questItem &&
        item.m_worldLevel >= Game.m_worldLevel && (quality == 0 || item.m_quality == quality);

    private static int CountMatching(Container box, GameObject prefab, int quality)
    {
        int count = 0;
        foreach (var item in box.GetInventory().GetAllItems())
            if (Matches(item, prefab, quality)) count += item.m_stack;
        return count;
    }

    private bool Enough(GameObject prefab, int quality, int need, int reserve, bool perBox, bool ownedOnly)
    {
        if (!perBox) need += reserve;
        foreach (var box in Boxes)
        {
            if (!Eligible(box) || ownedOnly && !box.m_nview.IsOwner() ||
                !Route(box, false, prefab, out int keep)) continue;
            int count = CountMatching(box, prefab, quality) - (perBox ? Math.Max(reserve, keep) : 0);
            if (count <= 0 || ownedOnly && !Permitted(box)) continue;
            need -= count;
            if (need <= 0) return true;
        }
        return false;
    }

    private (bool Success, bool Marked) Load(BatchChoice recipe, int reserve, bool perBox, int limit)
    {
        var inputs = recipe.Inputs;
        int quality = recipe.Quality;
        if (reserve < 0 || inputs == null || inputs.Length == 0) return default;
        for (int i = 0; i < inputs.Length; ++i)
        {
            var (item, amount) = inputs[i];
            if (!item || amount <= 0 || amount > int.MaxValue - reserve ||
                !Enough(item.gameObject, quality, amount, reserve, perBox, false)) return default;
            // The recipe catalog must already have merged repeated requirements.
            for (int j = 0; j < i; ++j)
                if (inputs[j].Item.gameObject == item.gameObject) return default;
        }

        var plan = new List<Debit>(inputs.Length);
        foreach (var (item, amount) in inputs)
            if (!Plan(plan, item.gameObject, amount, quality, perBox ? reserve : 0)) return default;

        // A chest refresh can change another chest, its owner, or its reserve.
        if (!Fits(recipe.Product, recipe.Amount, limit)) return default;
        if (!perBox && reserve > 0)
            foreach (var (item, amount) in inputs)
                if (!Enough(item.gameObject, quality, amount, reserve, false, true)) return default;

        foreach (var d in plan)
        {
            var box = d.Box;
            if (d.First && (!Eligible(box) || !box.m_nview.IsOwner() || box.m_nview.GetZDO().OwnerRevision != d.Epoch ||
                !Permitted(box))) return default;
            if (d.Item.m_stack != d.Stack || !Matches(d.Item, d.Prefab, d.Quality) ||
                !Route(box, false, d.Prefab, out _) ||
                !box.GetInventory().GetAllItems().Contains(d.Item) ||
                d.Minimum > 0 && CountMatching(box, d.Prefab, d.Quality) < d.Minimum) return default;
        }

        bool cheated = false;
        foreach (var d in plan)
        {
            cheated |= d.Item.m_cheated;
            d.Item.m_stack -= d.Amount;
            if (d.Item.m_stack == 0) d.Box.GetInventory().GetAllItems().Remove(d.Item);
        }
        // No callbacks until every ingredient has been debited. Notify each chest once.
        foreach (var d in plan)
        {
            if (!d.First) continue;
            d.Box.Save();
            d.Box.GetInventory().Changed();
        }
        return (true, cheated);
    }

    private bool Plan(List<Debit> plan, GameObject prefab, int need, int quality, int keep)
    {
        foreach (var box in Boxes)
        {
            if (!Eligible(box) || !Route(box, false, prefab, out int reserve)) continue;
            int minimumStock = Math.Max(keep, reserve);
            if (CountMatching(box, prefab, quality) <= minimumStock) continue;
            bool first = true;
            foreach (var prior in plan)
                if (prior.Box == box) { first = false; break; }
            if (first && !Acquire(box)) continue;
            int available = Math.Min(need, CountMatching(box, prefab, quality) - minimumStock);
            if (available <= 0) continue;
            int minimum = minimumStock > 0 ? available + minimumStock : 0;
            foreach (var item in box.GetInventory().GetAllItems())
            {
                if (!Matches(item, prefab, quality)) continue;
                int n = Math.Min(available, item.m_stack);
                plan.Add(new Debit(box, item, n, prefab, quality, minimum, first));
                first = false;
                minimum = 0;
                available -= n;
                need -= n;
                if (need == 0) return true;
                if (available == 0) break;
            }
        }
        return false;
    }
}
