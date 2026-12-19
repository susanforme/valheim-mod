using System;
using UnityEngine;

namespace ValheimWorks;

// The server may have only the prefab and network record for a remote zone.
// Zero amount is a read-only probe. No client supplies a recipe or a capacity.
internal static class Delivery
{
    internal static (int Held, int Limit, int Taken) Receive(Component device, ZDO z, ItemDrop item, int amount, bool marked)
    {
        if (!Plugin.Ready || !device || !item || z == null || !z.IsValid() || amount < 0 ||
            amount > 0 && (!ZNet.instance.IsServer() || !z.IsOwner() || z.GetFloat(ZDOVars.s_health, 1) <= 0))
            return default;
        if (device is Foundry && z.GetPrefab() == Plugin.Hash)
        {
            Assets.ResolveItems();
            var batch = Batch.Read(z.GetLong(Foundry.Stock));
            bool copper = item == Assets.Copper;
            if (!copper && item != Assets.Tin) return default;
            int held = copper ? batch.Copper : batch.Tin;
            int limit = copper ? Batch.CopperMax : Batch.TinMax;
            int n = Math.Min(limit - held, amount);
            if (n <= 0 || !batch.Add(copper ? n : 0, copper ? 0 : n, marked, WorkDevice.Now)) return (held, limit, 0);
            z.Set(Foundry.Stock, batch.Pack());
            return (held, limit, n);
        }
        if (device is not WorkshopStation station || station.Kind == WorkKind.Fish ||
            z.GetPrefab() != WorkshopAssets.Prefab(station.Kind).GetStableHashCode()) return default;
        var queue = WorkQueue.Read(station.Kind, z.GetByteArray(WorkshopStation.Stock));
        if (queue == null || station.Selection(queue) is not { } recipe) return default;
        foreach (var (input, count) in recipe.Inputs)
        {
            if (input != item) continue;
            string name = item.gameObject.name;
            int held = queue.Count * count + queue.Stored(name);
            int taken = queue.Receive(name, count, amount, marked);
            if (taken > 0) z.Set(WorkshopStation.Stock, queue.Save());
            return (held, queue.Capacity * count, taken);
        }
        return default;
    }
}
