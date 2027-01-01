using System;
using System.Collections.Generic;
using UnityEngine;

namespace ValheimWorks;

// Only the local inventory owner reaches this after the server permit.
// Optional integrations can supply one equipped bag, never nearby storage.
internal static class RepairItems
{
    internal static Func<Player, Inventory> EquippedBag;
    private static readonly List<ItemDrop.ItemData> Worn = new();

    internal static int All(Player player)
    {
        var carried = player.GetInventory();
        var bag = EquippedBag?.Invoke(player);
        int count = Repair(player, carried);
        if (bag != null && bag != carried) count += Repair(player, bag);
        return count;
    }

    private static int Repair(Player player, Inventory inventory)
    {
        Worn.Clear();
        inventory.GetWornItems(Worn);
        int count = 0;
        foreach (var item in Worn)
        {
            if (!item.m_shared.m_canBeReparied) continue;
            float max = item.GetMaxDurability();
            if (!(max > 0 && item.m_durability < max) || float.IsInfinity(max)) continue;
            float amount = Mathf.Clamp01(1f - item.m_durability / max);
            item.m_durability = max;
            player.RaiseSkill(Skills.SkillType.Crafting, amount);
            count++;
        }
        Worn.Clear();
        if (count > 0) ManualInputs.Changed(inventory);
        return count;
    }
}
