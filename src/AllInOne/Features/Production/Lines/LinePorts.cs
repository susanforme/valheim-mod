using System;
using UnityEngine;
using AllInOne.Stations;
using D = AllInOne.Stations.DeviceRules;

namespace AllInOne;

// Probe prefabs against the authoritative record. A dedicated server does not
// necessarily instantiate either endpoint. Only Commit may change quantities.
internal static class LinePorts
{
    internal static Component Station(ZDO z)
    {
        if (z == null || !z.IsValid() || z.GetLong(ZDOVars.s_creator) == 0 ||
            !(z.GetFloat(ZDOVars.s_health, 1f) > 0) || !ZNetScene.instance) return null;
        var prefab = ZNetScene.instance.GetPrefab(z.GetPrefab());
        return prefab && prefab.TryGetComponent(out Piece piece) && !piece.GetComponent<PlanBuild.Plans.PlanPiece>()
            ? PreviewRules.Station(piece) : null;
    }

    internal static bool Allowed(Component station, AutomationAction action)
    {
        if (!station || PreviewRules.Radius(station, out _) <= 0) return false;
        bool output = action == AutomationAction.Output;
        if (station is not (Smelter or CookingStation or Fireplace or Beehive or SapCollector or Fermenter))
            return WorksAutomation.Allows(station, output);
        if (!Settings.StationRules)
        {
            if (!AutomationRules.Allows(station, action)) return false;
            if (output) return Production.AutoDeposit;
            if (action == AutomationAction.Input) return Production.AutoLoad &&
                (station is not CookingStation c || !c.m_canOvercookItems ||
                 Production.AutoDeposit && AutomationRules.Allows(c, AutomationAction.Output));
            return station is Smelter s ? s.m_maxOre == 0 ? Production.AutoLoad : Production.AutoFuelSmelters : Production.AutoFuel;
        }
        var mode = station switch
        {
            Smelter kiln when CoalAutomation.IsKiln(kiln) => D._kilnAutomation.Value,
            Smelter s => s.m_name switch
            {
                "$piece_smelter" => D._smelterAutomation.Value,
                "$piece_blastfurnace" => D._blastfurnaceAutomation.Value,
                "$piece_spinningwheel" => D._spinningwheelAutomation.Value,
                "$piece_windmill" => D._windmillAutomation.Value,
                "$piece_eitrrefinery" => D._eitrrefineryAutomation.Value,
                "$cws_stone_kiln" => D._steelKilnAutomation.Value,
                _ => Automation.Fuel
            },
            CookingStation c => c.m_name switch
            {
                "$piece_oven" => D._stoneOvenAutomation.Value,
                "$piece_cookingstation_iron" => D._ironCookingStationIronAutomation.Value,
                _ => D._cookingStationAutomation.Value
            },
            Fermenter => D._fermenterAutomation.Value,
            Fireplace => Automation.Fuel,
            _ => Automation.Deposit
        };
        return mode == Automation.Both || mode == (output ? Automation.Deposit : Automation.Fuel);
    }

    private enum Port { Fuel, Ore, Food, Mead, Works }

    internal readonly struct Intake
    {
        private readonly Port port;
        internal bool IsFuel => port == Port.Fuel;
        internal readonly int Held, Limit;
        private Intake(Port kind, int held, int limit) { port = kind; Held = held; Limit = limit; }

        internal static Intake Probe(Component station, ZDO z, ItemDrop item, bool preview = false)
        {
            if (!item || !station || z == null || !preview && StationState.Paused(z)) return default;
            var fuel = station switch
            {
                Smelter s when s.m_fuelItem == item => Mathf.RoundToInt(s.m_maxFuel * Production.Capacity),
                CookingStation c when c.m_useFuel && c.m_fuelItem == item => c.m_maxFuel,
                Fireplace f when f.m_fuelItem == item && f.m_canRefill && !f.m_infiniteFuel => f.m_maxFuel,
                _ => 0
            };
            if (fuel > 0 && Allowed(station, AutomationAction.Fuel))
                return new Intake(Port.Fuel, Mathf.CeilToInt(z.GetFloat(ZDOVars.s_fuel)), (int)fuel);
            if (!Allowed(station, AutomationAction.Input)) return default;
            switch (station)
            {
                case Smelter s:
                    var input = z.GetString(SaveKeys.StationInput);
                    if (!StationState.MatchesInput(input, item.gameObject.name) || StationFeed.IsRareWoodPrefab(item.gameObject.name)) break;
                    foreach (var r in s.m_conversion)
                        if (r?.m_from == item && r.m_to)
                            return new Intake(Port.Ore, z.GetInt(ZDOVars.s_queued), Mathf.RoundToInt(s.m_maxOre * Production.Capacity));
                    if (ExtraOre(s, item.gameObject.name))
                        return new Intake(Port.Ore, z.GetInt(ZDOVars.s_queued), Mathf.RoundToInt(s.m_maxOre * Production.Capacity));
                    break;
                case CookingStation c when !c.m_recordCrafter:
                    foreach (var r in c.m_conversion)
                    {
                        if (r?.m_from != item || !r.m_to) continue;
                        int used = 0;
                        for (int i = 0; i < c.m_slots.Length; ++i)
                            if (z.GetString("slot" + i).Length > 0) used++;
                        return new Intake(Port.Food, used, c.m_slots.Length);
                    }
                    break;
                case Fermenter f:
                    foreach (var r in f.m_conversion)
                        if (r?.m_from == item && r.m_to) return new Intake(Port.Mead, z.GetInt(ZDOVars.s_content) == 0 ? 0 : 1, 1);
                    break;
                default:
                    var room = WorksAutomation.Receive(station, z, item, 0, false);
                    return new Intake(Port.Works, room.Held, room.Limit);
            }
            return default;
        }

        internal int Commit(Component station, ZDO z, ItemDrop item, int amount, bool marked)
        {
            if (Held < 0 || Held >= Limit || amount <= 0 || !z.IsOwner() || !ZNet.instance.IsServer()) return 0;
            int count = Math.Min(Limit - Held, amount);
            string name = item.gameObject.name;
            switch (port)
            {
                case Port.Fuel:
                    z.Set(ZDOVars.s_fuel, z.GetFloat(ZDOVars.s_fuel) + count);
                    break;
                case Port.Ore:
                    for (int i = 0; i < count; ++i) z.Set("item" + (Held + i), name);
                    z.Set(ZDOVars.s_queued, Held + count);
                    z.Set(ZDOVars.s_cheatedQueued, marked || Held > 0 && z.GetBool(ZDOVars.s_cheatedQueued));
                    break;
                case Port.Food:
                    int placed = 0;
                    for (int i = 0; placed < count && i < Limit; i++)
                    {
                        string slot = "slot" + i;
                        if (z.GetString(slot).Length != 0) continue;
                        z.Set(slot, name);
                        z.Set(slot, 0f);
                        z.Set("slotstatus" + i, (int)CookingStation.Status.NotDone);
                        z.Set(ZDOVars.s_cheatedQueued + i, marked);
                        placed++;
                    }
                    return placed;
                case Port.Mead:
                    z.Set(ZDOVars.s_content, name.GetStableHashCode());
                    z.Set(ZDOVars.s_startTime, ZNet.instance.GetTime().Ticks);
                    z.Set(ZDOVars.s_cheatedQueued, marked);
                    break;
                case Port.Works:
                    return WorksAutomation.Receive(station, z, item, count, marked).Taken;
            }
            return count;
        }
    }

    // The simulating owner checks conditions that are not replicated to a headless server.
    internal static bool Ready(Component station, ZDO z)
    {
        if (station is Fermenter f) return f.m_hasRoof && !f.m_exposed;
        if (station is Smelter s && CoalAutomation.IsKiln(s) && Settings.StationRules && D._kilnProductThreshold.Value > 0)
        {
            var boxes = DeviceSupply.GetNearbyContainers(s.gameObject, D._kilnRadius.Value, true);
            foreach (var conversion in s.m_conversion)
                if (conversion?.m_to) return !boxes.HasAtLeast(conversion.m_to.m_itemData.m_shared.m_name, D._kilnProductThreshold.Value);
        }
        return WorksAutomation.FoundryLimit(station);
    }

    // Extra conversions are added to live instances in Awake, not the prefab.
    private static bool ExtendedFurnace(Smelter s) => s.m_name == "$piece_blastfurnace" && Settings.StationRules &&
        D._enableBlastFurnace.Value == Toggle.On && D._blastfurnaceAllowAllOres.Value == Toggle.On;

    internal static bool ExtraOre(Smelter furnace, string input) => ExtendedFurnace(furnace) &&
        input is "CopperOre" or "IronScrap" or "SilverOre" or "TinOre" or "CopperScrap" or "IronOre";

    private static readonly string[] ExtraProducts = { "Copper", "Iron", "Silver", "Tin" };

    // Pausing a line must not prevent editing it. Real delivery always re-probes.
    internal static bool Compatible(Component station, ZDO source, Component receiver, ZDO target) =>
        receiver && Match(station, source, receiver, target);

    internal static ItemDrop Match(Component station, ZDO source, Component receiver, ZDO target)
    {
        bool Accepts(ItemDrop item) => item && (!receiver || Intake.Probe(receiver, target, item, preview: true).Limit > 0);
        if (!Allowed(station, AutomationAction.Output)) return null;
        switch (station)
        {
            case Smelter s:
                foreach (var r in s.m_conversion)
                    if (r != null && Accepts(r.m_to)) return r.m_to;
                if (ExtendedFurnace(s) && ObjectDB.instance)
                    foreach (var name in ExtraProducts)
                        if (ObjectDB.instance.GetItemPrefab(name) is { } prefab &&
                            prefab.TryGetComponent(out ItemDrop extra) && Accepts(extra)) return extra;
                break;
            case CookingStation c:
                foreach (var r in c.m_conversion) if (r != null && Accepts(r.m_to)) return r.m_to;
                break;
            case Beehive b: return Accepts(b.m_honeyItem) ? b.m_honeyItem : null;
            case SapCollector sap: return Accepts(sap.m_spawnItem) ? sap.m_spawnItem : null;
            case Fermenter f:
                foreach (var r in f.m_conversion) if (r != null && Accepts(r.m_to)) return r.m_to;
                break;
            default:
                foreach (var item in WorksAutomation.Products(station))
                    if (Accepts(item)) return item;
                break;
        }
        return null;
    }

    internal static bool CanProduce(Component station, ZDO z, ItemDrop item)
    {
        switch (station)
        {
            case Smelter s:
                foreach (var r in s.m_conversion) if (r?.m_to == item) return true;
                return ExtendedFurnace(s) && Array.IndexOf(ExtraProducts, item.gameObject.name) >= 0;
            case CookingStation c:
                foreach (var r in c.m_conversion) if (r?.m_to == item) return true;
                return c.m_overCookedItem == item;
            case Beehive b: return b.m_honeyItem == item;
            case SapCollector sap: return sap.m_spawnItem == item;
            case Fermenter f:
                foreach (var r in f.m_conversion) if (r?.m_to == item) return true;
                return false;
            default:
                foreach (var product in WorksAutomation.Products(station)) if (product == item) return true;
                return false;
        }
    }
}
