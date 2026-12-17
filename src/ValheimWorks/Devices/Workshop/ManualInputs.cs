using System;
using System.Collections.Generic;
using System.Reflection;

namespace ValheimWorks;

internal static class ManualInputs
{
    // Inventory.Changed updates weight and notifies listeners. Invoke it only after
    // the caller has committed the new station state so observers see both sides.
    private static readonly Action<Inventory, bool, bool> Notify =
        (Action<Inventory, bool, bool>)typeof(Inventory).GetMethod("Changed",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
            new[] { typeof(bool), typeof(bool) }, null).CreateDelegate(typeof(Action<Inventory, bool, bool>));

    internal static void Changed(Inventory inventory) => Notify(inventory, false, false);

    private static bool Usable(ItemDrop.ItemData item) =>
        item != null && item.m_dropPrefab && item.m_stack > 0 && item.m_worldLevel >= Game.m_worldLevel;

    internal static WorkRecipe Fish(Inventory inventory, ItemDrop.ItemData preferred, IReadOnlyList<WorkRecipe> options)
    {
        foreach (var item in inventory.GetAllItems())
        {
            if (!Usable(item) || (preferred == null ? item.m_quality != 1 : item != preferred)) continue;
            for (int i = 0; i < options.Count; ++i)
            {
                var recipe = options[i];
                if (recipe.Quality <= 0 || recipe.Quality != item.m_quality || recipe.Inputs.Length != 1) continue;
                var (fish, count) = recipe.Inputs[0];
                if (!fish || item.m_dropPrefab != fish.gameObject || item.m_stack < count) continue;
                return recipe;
            }
        }
        return null;
    }

    // Synchronous Unity-thread scratch space. No callbacks while a plan is live.
    private static readonly Dictionary<ItemDrop.ItemData, int> Debits = new();

    internal static bool Take(Inventory inventory, WorkRecipe recipe, ItemDrop.ItemData preferred, out bool marked)
    {
        marked = false;
        if (recipe?.Inputs == null || recipe.Inputs.Length == 0) return false;
        // Never fall through to a collectible when a held interaction exhausts quality 1.
        if (recipe.Quality > 1 && preferred == null) return false;
        var items = inventory.GetAllItems();
        if (preferred != null && (!Usable(preferred) || !items.Contains(preferred))) return false;
        try
        {
            foreach (var (input, count) in recipe.Inputs)
            {
                if (!input || count <= 0) return false;
                int needed = count;
                if (preferred != null) needed -= Reserve(preferred, input, recipe.Quality, needed);
                foreach (var item in items)
                {
                    if (needed == 0) break;
                    if (item != preferred) needed -= Reserve(item, input, recipe.Quality, needed);
                }
                if (needed != 0) return false;
            }
            if (preferred != null && !Debits.ContainsKey(preferred)) return false;
            foreach (var item in Debits.Keys)
                if (items.IndexOf(item) != items.LastIndexOf(item)) return false;

            foreach (var debit in Debits)
            {
                var item = debit.Key;
                marked |= item.m_cheated;
                item.m_stack -= debit.Value;
                if (item.m_stack == 0) items.Remove(item);
            }
            return true;
        }
        finally { Debits.Clear(); }
    }

    private static int Reserve(ItemDrop.ItemData item, ItemDrop input, int quality, int needed)
    {
        if (!Usable(item) || item.m_dropPrefab != input.gameObject ||
            quality > 0 && item.m_quality != quality) return 0;
        Debits.TryGetValue(item, out int reserved);
        int amount = Math.Min(needed, item.m_stack - reserved);
        Debits[item] = reserved + amount;
        return amount;
    }
}
