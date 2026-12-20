using System;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.Stations;
using UnityEngine;

namespace AllInOne;

internal static partial class LineDispatch
{
    private static bool Transfer(Component station, ZDO source, LogisticsWorld.Box box, Inventory copy,
        Vector2i size, LineCargo.Lot output, bool commit)
    {
        byte[] remaining = null;
        LinePorts.Intake port = default;
        ItemDrop input = null;
        bool marked = false;
        if (output != null)
        {
            var cargo = LineCargo.Read(source.GetByteArray(Output));
            if (cargo?.Head is not { } lot || lot.Target != LineCargo.Graph || Destination(source) != lot.Target ||
                lot.Marked != output.Marked || lot.Item != output.Item || !LinePorts.Allowed(station, AutomationAction.Output))
                return false;
            var prefab = ObjectDB.instance.GetItemPrefab(lot.Item);
            if (!prefab || !prefab.TryGetComponent(out ItemDrop product) || !LinePorts.CanProduce(station, source, product))
                return false;
            var offer = Item(product, lot);
            if (box.Live && !DrawerRules.Accepts(box.Live, offer)) return false;
            // Old saves can contain items beyond the current size. Do not put
            // new stacks in the extra cells retained for reading those saves.
            copy.m_width = size.x;
            copy.m_height = size.y;
            int count = Math.Min(lot.Amount, ChestOrder.Capacity(copy, offer, ChestOrder.Any));
            if (count <= 0 || !ChestOrder.Insert(copy, ChestOrder.Portion(offer, count), ChestOrder.Any)) return false;
            if (!commit) return true;
            cargo.Debit(count);
            remaining = cargo.Pack();
        }
        else
        {
            foreach (var stack in copy.m_inventory)
            {
                var prefab = stack.m_dropPrefab;
                if (!prefab || stack.m_equipped || stack.m_shared.m_questItem || stack.m_worldLevel < Game.m_worldLevel ||
                    stack.m_stack <= 0 || !prefab.TryGetComponent(out ItemDrop item) ||
                    !LineBoxes.Allows(source.m_uid, box.Record.m_uid, false, prefab.name, false, true, out int keep)) continue;
                port = LinePorts.Intake.Probe(station, source, item);
                if (port.Held < 0 || port.Held >= port.Limit) continue;
                int reserve = Settings.StationRules ? DeviceSupply.Reserve :
                    port.IsFuel && station is not Smelter { m_maxOre: 0 } ? Production.FuelReserve :
                    station is CookingStation ? Math.Max(0, AllInOnePlugin.CookingReserve.Value) : Production.Reserve;
                if (copy.CountItems(stack.m_shared.m_name) <= Math.Max(keep, reserve)) continue;
                if (!commit) return true;
                input = item;
                marked = stack.m_cheated;
                if (--stack.m_stack == 0) copy.m_inventory.Remove(stack);
                break;
            }
            if (!input) return false;
        }

        // Pack the entire projected chest before touching either record. Input
        // is exactly one unit so a refused or full port never consumes stock.
        var packet = new ZPackage();
        copy.Save(packet);
        var contents = packet.GetArray();
        if (!source.IsValid() || !source.IsOwner() || !box.Record.IsValid() || !box.Record.IsOwner()) return false;
        if (remaining != null) source.Set(Output, remaining);
        else if (port.Commit(station, source, input, 1, marked) != 1) return false;
        box.Record.Set(ZDOVars.s_items, contents);
        LogisticsWorld.UpdateLive(box, copy);
        LogisticsWorld.NotifyInventory(box);
        return true;
    }
}
