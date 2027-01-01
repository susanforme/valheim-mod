using System;
using System.Collections.Generic;
using AllInOne.Stations;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using Connect = System.Action<System.Func<UnityEngine.Component, bool, bool>, System.Action<UnityEngine.Component>>;
using FoundryExchange = System.Func<UnityEngine.Component, int, int, int, bool, (bool Success, bool Marked)>;
using WorkshopExchange = System.Func<UnityEngine.Component,
    (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality)[], int, bool, (int Index, bool Marked)>;

namespace AllInOne;

// The automation and support bridges are optional. Resolve once after plugin Awake.
// A v1-only installation keeps the bronze foundry and does not register v2 settings.
internal static class WorksAutomation
{
    private const string Guid = "Anonymous.ValheimWorks";
    private static readonly Dictionary<string, Device> Devices = new(StringComparer.Ordinal);
    private static readonly HashSet<int> Prefabs = new();
    private static Type foundry, workshop;
    private static Connect connectV1, connectV2;
    private static Func<Component, IEnumerable<ItemDrop>> producesV3;
    internal static IEnumerable<ItemDrop> Products(Component station) => producesV3?.Invoke(station) ?? Array.Empty<ItemDrop>();
    private static Func<Component, ZDO, ItemDrop, int, bool, (int Held, int Limit, int Taken)> receiveV3;
    private static Func<Func<bool>, Func<Component, Vector2>> connectGround;
    private static Action<Func<Player, Inventory>> connectRepair;
    internal static Func<Component, Vector2> Footprint { get; private set; }
    private static Action<Component, FoundryExchange> serviceV1;
    private static Action<Component, WorkshopExchange> serviceV2;
    private static ConfigEntry<string> allowedFish;
    private static ConfigEntry<int> maxQuality;
    private static string lastList;
    private static HashSet<string> species;

    private sealed class Device
    {
        internal readonly int Hash;
        internal readonly bool Foundry, Fish;
        private readonly ConfigEntry<bool> enabled;
        private readonly ConfigEntry<Automation> mode;
        private readonly ConfigEntry<float> radius;
        internal readonly ConfigEntry<int> Limit;

        internal Device(string section, string prefab, string token, string title)
        {
            Foundry = token == "$vw_foundry";
            Fish = token == "$vw_fish";
            Hash = prefab.GetStableHashCode();
            enabled = Settings.Bind(section, "Enabled", true, Loc.T("works.enabled", title), Loc.T("works.enabled.help"));
            mode = Settings.Bind(section, "Automation", Automation.Both, Loc.T("StationAutomation.Automation"), Loc.T("config.StationAutomation.Automation.help"));
            radius = Settings.Bind(section, "RangeMeters", 5f, Loc.T("works.range", title), Loc.T("works.range.help"), new AcceptableValueRange<float>(0, 50));
            Limit = Settings.Bind(section, "ProductThreshold", 0, Loc.T("works.stock", title), Loc.T("works.stock.help"), new AcceptableValueRange<int>(0, 1000));
            Devices.Add(token, this);
            Prefabs.Add(Hash);
        }

        internal bool Allows(Component station, bool deposit)
        {
            if (!Settings.Ready || !enabled.Value || !deposit && Fish && (maxQuality.Value <= 0 || Species().Count == 0)) return false;
            if (Settings.StationRules) return mode.Value != (deposit ? Automation.Fuel : Automation.Deposit);
            return deposit ? Production.AutoDeposit && AutomationRules.Allows(station, AutomationAction.Output)
                           : Production.AutoLoad && AutomationRules.Allows(station, AutomationAction.Input);
        }

        internal float Range => Settings.StationRules ? ResourceRules.ProductionRange(radius.Value) : Production.Range;
    }

    // Only stable prefab IDs enter the allow list. Reparse after sync/config changes.
    private static HashSet<string> Species()
    {
        string current = allowedFish.Value;
        if (species == null || current != lastList)
        {
            lastList = current;
            species = FeaturePolicy.ReadSet(current);
        }
        return species;
    }

    internal static void Bind()
    {
        if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || !info.Instance) return;
        _ = new Device("Production.Foundry", "VW_BronzeFoundry", "$vw_foundry", Loc.T("works.group"));
        if (info.Instance.GetType().GetMethod("ConnectV2") == null) return;
        _ = new Device("Production.MeadKettle", "VW_MeadKettle", "$vw_kettle", Loc.T("works.kettle"));
        _ = new Device("Production.DoughKneader", "VW_DoughKneader", "$vw_kneader", Loc.T("works.kneader"));
        _ = new Device("Production.FoodPrep", "VW_FoodPrep", "$vw_prep", Loc.T("works.prep"));
        const string fish = "Production.FishTable";
        _ = new Device(fish, "VW_FishTable", "$vw_fish", Loc.T("works.fish"));
        allowedFish = Settings.Bind(fish, "AllowedFish", "*", Loc.T("works.species"), Loc.T("works.species.help"));
        maxQuality = Settings.Bind(fish, "MaxFishQuality", 1, Loc.T("works.quality"), Loc.T("works.quality.help"), new AcceptableValueRange<int>(0, 5));
    }

    internal static void Attach()
    {
        if (Devices.Count == 0 || !Chainloader.PluginInfos.TryGetValue(Guid, out var info) || !info.Instance) return;
        var type = info.Instance.GetType();
        if (!Settings.Dedicated && type.GetMethod("ConnectRepairV1") != null)
        {
            try
            {
                connectRepair = Bridge<Action<Func<Player, Inventory>>>("ConnectRepairV1");
                connectRepair(player => InventoryFeatures.Storage.BackpackAccess.TryInventory(player, true, out var bag) ? bag : null);
            }
            catch (Exception ex)
            {
                AllInOnePlugin.Log.LogWarning("ValheimWorks backpack repair interface v1 unavailable: " + ex);
            }
        }
        try
        {
            if (type.GetMethod("ConnectGroundV1") != null)
            {
                connectGround = Bridge<Func<Func<bool>, Func<Component, Vector2>>>("ConnectGroundV1");
                Footprint = connectGround(() => StationGround.Enabled);
            }
        }
        catch (Exception ex)
        {
            AllInOnePlugin.Log.LogWarning("ValheimWorks ground support interface v1 unavailable: " + ex);
        }
        try
        {
            foundry = type.Assembly.GetType("ValheimWorks.Foundry", true);
            connectV1 = Bridge<Connect>("ConnectV1");
            serviceV1 = Bridge<Action<Component, FoundryExchange>>("ServiceV1");
            connectV1(Schedule, ResourceTurn.ManualStation);
        }
        catch (Exception ex)
        {
            foundry = null;
            AllInOnePlugin.Log.LogWarning("ValheimWorks automation interface v1 unavailable: " + ex);
        }
        if (allowedFish == null) return;
        try
        {
            workshop = type.Assembly.GetType("ValheimWorks.WorkshopStation", true);
            connectV2 = Bridge<Connect>("ConnectV2");
            serviceV2 = Bridge<Action<Component, WorkshopExchange>>("ServiceV2");
            connectV2(Schedule, ResourceTurn.ManualStation);
            if (type.GetMethod("ProductsV3") != null)
                producesV3 = Bridge<Func<Component, IEnumerable<ItemDrop>>>("ProductsV3");
            if (type.GetMethod("ReceiveV3") != null)
                receiveV3 = Bridge<Func<Component, ZDO, ItemDrop, int, bool, (int, int, int)>>("ReceiveV3");
        }
        catch (Exception ex)
        {
            workshop = null;
            AllInOnePlugin.Log.LogWarning("ValheimWorks automation interface v2 unavailable: " + ex);
        }

        T Bridge<T>(string method) where T : Delegate =>
            (T)Delegate.CreateDelegate(typeof(T), type.GetMethod(method));
    }

    internal static void Detach()
    {
        connectRepair?.Invoke(null);
        connectRepair = null;
        connectGround?.Invoke(null);
        connectGround = null;
        Footprint = null;
        connectV1?.Invoke(null, null);
        connectV2?.Invoke(null, null);
        producesV3 = null;
        receiveV3 = null;
        serviceV1 = null;
        serviceV2 = null;
        connectV1 = connectV2 = null;
        foundry = workshop = null;
        Devices.Clear();
        Prefabs.Clear();
        allowedFish = null;
        maxQuality = null;
        ResetSession();
    }

    internal static void ResetSession()
    {
        ProductionContainers.ResetWorkshop();
        lastList = null;
        species = null;
    }

    internal static bool Supports(int hash) => Prefabs.Contains(hash);

    internal static Component Station(Piece piece)
    {
        if (!piece || piece.m_name == null || !Devices.TryGetValue(piece.m_name, out var device)) return null;
        var type = device.Foundry ? foundry : workshop;
        return type == null ? null : piece.GetComponent(type);
    }

    private static Device Rules(Component station)
    {
        if (!station || !station.TryGetComponent(out Piece piece) || piece.m_name == null ||
            !Devices.TryGetValue(piece.m_name, out var device)) return null;
        return station.GetType() == (device.Foundry ? foundry : workshop) ? device : null;
    }

    internal static bool Allows(Component station, bool output) => Rules(station)?.Allows(station, output) == true;

    internal static (int Held, int Limit, int Taken) Receive(Component station, ZDO z, ItemDrop item, int amount, bool marked)
    {
        var device = Rules(station);
        if (receiveV3 == null || device == null || !device.Allows(station, false)) return default;
        if (device.Foundry && device.Limit.Value > 0)
        {
            var room = receiveV3(station, z, item, 0, false);
            int limit = Math.Min(room.Limit, item.gameObject.name == "Copper" ? 2 : 1);
            if (amount <= 0 || room.Held >= limit) return (room.Held, limit, 0);
            amount = Math.Min(amount, limit - room.Held);
        }
        return receiveV3(station, z, item, amount, marked);
    }

    internal static bool FoundryLimit(Component station)
    {
        var device = Rules(station);
        if (device == null || !device.Foundry || device.Limit.Value == 0) return true;
        var boxes = ProductionContainers.ForWorkshop(station, device.Range);
        return boxes.Fits(ObjectDB.instance.GetItemPrefab("Bronze").GetComponent<ItemDrop>(), 1, device.Limit.Value);
    }

    internal static bool TryRange(Component station, out float range)
    {
        range = 0;
        if (!station || station.GetType() != foundry && station.GetType() != workshop) return false;
        var device = Rules(station);
        if (device != null && (device.Allows(station, false) || device.Allows(station, true))) range = device.Range;
        return true;
    }

    internal static bool AllowsHandoff(GameObject prefab, ZDO actor, Container box, long player)
    {
        if (!prefab.TryGetComponent(out Piece piece) || !ProductionContainers.PlayerBuilt(box) ||
            !(actor.GetFloat(ZDOVars.s_health, 1f) > 0) || !ResourceTurn.CanAutomate(actor)) return false;
        var station = Station(piece);
        var device = Rules(station);
        if (device == null || device.Hash != actor.GetPrefab() || !(device.Allows(station, false) || device.Allows(station, true)) ||
            !(device.Range > 0) || !WorldAccess.Within(actor.GetPosition(), box.transform.position, device.Range)) return false;
        long creator = actor.GetLong(ZDOVars.s_creator);
        return creator != 0 && ContainerAccess.AllowsLive(box, creator) && WorldAccess.CanChange(actor, player) &&
            (creator == player || WorldAccess.CanChange(actor, creator) && WorldAccess.CanChange(box.transform.position, creator));
    }

    private static bool Schedule(Component station, bool deposit)
    {
        var device = Rules(station);
        if (device == null || !device.Allows(station, deposit) || !(device.Range > 0) ||
            !station.TryGetComponent(out ZNetView view) || !view.IsValid() || StationState.Paused(view.GetZDO())) return false;
        ResourceTurn.Defer(station, Run);
        return true;
    }

    private static void Run(Component station)
    {
        if (station.GetType() == foundry) serviceV1?.Invoke(station, TransferFoundry);
        else if (station.GetType() == workshop) serviceV2?.Invoke(station, TransferWorkshop);
    }

    private static ProductionContainers Open(Component station, bool deposit, out Device device, out ZDO z)
    {
        device = Rules(station);
        z = null;
        if (device == null || !device.Allows(station, deposit) || !(device.Range > 0) || !ObjectDB.instance ||
            !station.TryGetComponent(out ZNetView view) || !view.IsValid()) return null;
        z = view.GetZDO();
        if (!ResourceTurn.CanAutomate(z) || !z.IsOwner() || z.GetPrefab() != device.Hash || StationState.Paused(z) ||
            !(z.GetFloat(ZDOVars.s_health, 1f) > 0) || !WorldAccess.CanChange(z, z.GetLong(ZDOVars.s_creator))) return null;
        return ProductionContainers.ForWorkshop(station, device.Range);
    }

    private static int Reserve => Settings.StationRules ? DeviceSupply.Reserve : Production.Reserve;

    private static bool Store(ProductionContainers boxes, ItemDrop output, int count, ZDO z, bool marked) =>
        LineDispatch.Enqueue(z, output, count, ProductionContainers.OutputCheated(z, marked)) ||
        boxes.TryStore(output, count, DeviceRules._mustHave.Value == Toggle.On, ProductionContainers.OutputCheated(z, marked));

    private static (bool, bool) TransferFoundry(Component station, int copper, int tin, int output, bool marked)
    {
        var boxes = Open(station, output > 0, out var device, out var z);
        if (boxes == null) return default;
        var bronze = ObjectDB.instance.GetItemPrefab("Bronze").GetComponent<ItemDrop>();
        if (output > 0) return (Store(boxes, bronze, output, z, marked), false);
        return boxes.TryLoadBatch(ObjectDB.instance.GetItemPrefab("Copper").GetComponent<ItemDrop>(), copper,
            ObjectDB.instance.GetItemPrefab("Tin").GetComponent<ItemDrop>(), tin, Reserve, Settings.StationRules,
            bronze, device.Limit.Value);
    }

    private static (int, bool) TransferWorkshop(Component station,
        (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality)[] choices, int output, bool marked)
    {
        if (choices == null || choices.Length == 0 || output < 0) return (-1, false);
        var boxes = Open(station, output > 0, out var device, out var z);
        if (boxes == null) return (-1, false);
        if (output > 0) return (Store(boxes, choices[0].Product, output, z, marked) ? 0 : -1, false);
        return boxes.TryLoadWorkshop(choices, Reserve, Settings.StationRules, device.Limit.Value,
            device.Fish ? Species() : null, device.Fish ? maxQuality.Value : 0);
    }
}
