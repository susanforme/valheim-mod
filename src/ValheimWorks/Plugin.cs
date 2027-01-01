using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using ServerSync;
using UnityEngine;

namespace ValheimWorks;

[BepInPlugin(Id, "ValheimWorks", Release)]
[BepInDependency(ValheimCommon.CommonPlugin.Guid, ValheimCommon.CommonPlugin.Version)]
[BepInDependency("com.jotunn.jotunn", "2.30.3")]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Id = "Anonymous.ValheimWorks", Release = "1.3.0";
    internal const string Prefab = "VW_BronzeFoundry";
    internal static readonly int Hash = Prefab.GetStableHashCode();
    private readonly Harmony patches = new(Id);
    private static ConfigEntry<int> duration;
    private static ConfigEntry<bool> repair;
    internal static bool RepairEnabled => Ready && repair.Value;
    private static readonly ConfigSync Sync = new(Id)
    {
        DisplayName = "ValheimWorks", CurrentVersion = Release, MinimumRequiredVersion = Release, ModRequired = true
    };

    internal static int Seconds => Mathf.Clamp(duration.Value, 1, 600);
    internal static bool Ready => ZNet.instance && !ZNet.instance.HaveStopped && ZNetScene.instance &&
        ObjectDB.instance && ZDOMan.instance != null && !ConfigSync.ProcessingServerUpdate &&
        (ZNet.instance.IsServer() || (!Sync.IsSourceOfTruth && Sync.InitialSyncDone));

    private void Awake()
    {
        Loc.Register();
        WorkshopAssets.Bind(Config, Sync);
        if (!GUIManager.IsHeadless()) gameObject.AddComponent<RecipeWheel>();
        Sync.AddLockingConfigEntry(Config.Bind("General", "Locked", true,
            Loc.Describe("config.general", "config.lock", "config.lock.help")));
        duration = Config.Bind("Foundry", "SecondsPerBar", 10,
            Loc.Describe("config.foundry", "config.duration", "config.duration.help", new AcceptableValueRange<int>(1, 600)));
        Sync.AddConfigEntry(duration).SynchronizedConfig = true;
        repair = Config.Bind("RepairBench", "Enabled", true,
            Loc.Describe("token.vw_repair", "config.repair.enabled", "config.repair.help"));
        Sync.AddConfigEntry(repair).SynchronizedConfig = true;
        InvokeRepeating(nameof(RefreshRepairRecipe), .5f, .5f);
        PrefabManager.OnVanillaPrefabsAvailable += Assets.Register;
        patches.PatchAll(typeof(Plugin).Assembly);
    }

    private void RefreshRepairRecipe() => RepairBench.Refresh();

    private void OnDestroy()
    {
        CancelInvoke(nameof(RefreshRepairRecipe));
        RepairItems.EquippedBag = null;
        PrefabManager.OnVanillaPrefabsAvailable -= Assets.Register;
        patches.UnpatchSelf();
        DevicePlacement.GroundOnly = null;
        FeedProtocol.Reset();
        WorkshopStation.Schedule = null;
        WorkshopStation.Manual = null;
        Foundry.Schedule = null;
        Foundry.Manual = null;
    }

    // Optional integration. All arguments use framework/Unity types, no hard DLL dependency.
    public static void ConnectRepairV1(Func<Player, Inventory> equippedBag) => RepairItems.EquippedBag = equippedBag;

    public static Func<Component, Vector2> ConnectGroundV1(Func<bool> enabled)
    {
        DevicePlacement.GroundOnly = enabled;
        return piece => piece.TryGetComponent(out WorkDevice device) ? device.Feet : default;
    }

    public static System.Collections.Generic.IEnumerable<ItemDrop> ProductsV3(Component station)
    {
        if (!Ready) yield break;
        if (station is Foundry) { Assets.ResolveItems(); yield return Assets.Bronze; }
        if (station is WorkshopStation device)
            foreach (var recipe in Recipes.For(device.Kind)) yield return recipe.Product;
    }

    public static (int Held, int Limit, int Taken) ReceiveV3(Component device, ZDO record, ItemDrop item, int amount, bool marked)
        => Delivery.Receive(device, record, item, amount, marked);

    public static void ConnectV1(Func<Component, bool, bool> schedule, Action<Component> manual)
    {
        Foundry.Schedule = schedule;
        Foundry.Manual = manual;
    }

    public static void ServiceV1(Component station,
        Func<Component, int, int, int, bool, (bool Success, bool Marked)> exchange)
    {
        if (station is Foundry foundry && foundry) foundry.Service(exchange);
    }

    // Input is a complete recipe. Output is an exact amount already produced.
    // A negative result leaves both inventories unchanged.
    public static void ConnectV2(Func<Component, bool, bool> schedule, Action<Component> manual)
    {
        WorkshopStation.Schedule = schedule;
        WorkshopStation.Manual = manual;
    }

    public static void ServiceV2(Component station,
        Func<Component, (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality)[],
            int, bool, (int Index, bool Marked)> exchange)
    {
        if (station is WorkshopStation device && device) device.Service(exchange);
    }
}
