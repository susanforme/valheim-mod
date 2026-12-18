using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Managers;
using ServerSync;
using UnityEngine;

namespace ValheimWorks;

internal static class WorkshopAssets
{
    private sealed class Device(string prefab, string token)
    {
        internal readonly string Prefab = prefab, Token = token;
        internal readonly int Hash = prefab.GetStableHashCode();
        internal ConfigEntry<int> Duration;
    }

    // Indexed by the stable WorkKind values, shared by clients and dedicated servers.
    private static readonly Device[] Devices =
    {
        new("VW_MeadKettle", "$vw_kettle"),
        new("VW_DoughKneader", "$vw_kneader"),
        new("VW_FoodPrep", "$vw_prep"),
        new("VW_FishTable", "$vw_fish")
    };

    internal static string Prefab(WorkKind kind) => Devices[(int)kind].Prefab;
    internal static string Token(WorkKind kind) => Devices[(int)kind].Token;
    internal static int Seconds(WorkKind kind) => Mathf.Clamp(Devices[(int)kind].Duration.Value, 1, 600);

    internal static bool Supports(int hash) => TryKind(hash, out _);

    internal static bool TryKind(int hash, out WorkKind kind)
    {
        for (int i = 0; i < Devices.Length; i++)
        {
            if (Devices[i].Hash != hash) continue;
            kind = (WorkKind)i;
            return true;
        }
        kind = default;
        return false;
    }

    internal static void Bind(ConfigFile config, ConfigSync sync)
    {
        Configure(WorkKind.Kettle, "MeadKettle", 15, "token.vw_kettle");
        Configure(WorkKind.Kneader, "DoughKneader", 10, "token.vw_kneader");
        Configure(WorkKind.Prep, "FoodPrep", 8, "token.vw_prep");
        Configure(WorkKind.Fish, "FishTable", 5, "token.vw_fish");

        void Configure(WorkKind kind, string section, int seconds, string group)
        {
            var entry = config.Bind(section, "SecondsPerBatch", seconds,
                Loc.Describe(group, "config.work.duration", "config.work.duration.help", new AcceptableValueRange<int>(1, 600)));
            sync.AddConfigEntry(entry).SynchronizedConfig = true;
            Devices[(int)kind].Duration = entry;
        }
    }

    internal static void Register()
    {
        Add(WorkKind.Kettle, "$vw_kettle_desc", "kettle.png", Cost("Wood", 10), Cost("Copper", 6), Cost("Tin", 5), Cost("Stone", 6));
        Add(WorkKind.Kneader, "$vw_kneader_desc", "kneader.png", Cost("Wood", 10), Cost("FineWood", 5), Cost("Iron", 4));
        Add(WorkKind.Prep, "$vw_prep_desc", "prep.png", Cost("FineWood", 10), Cost("Iron", 5), Cost("LeatherScraps", 4), Cost("Flint", 2));
        Add(WorkKind.Fish, "$vw_fish_desc", "fish.png", Cost("Wood", 10), Cost("Flint", 4), Cost("LeatherScraps", 4));

        static RequirementConfig Cost(string item, int amount) => new(item, amount, 0, true);
    }

    private static void Add(WorkKind kind, string description, string icon, params RequirementConfig[] costs)
    {
        var reference = PrefabManager.Instance.GetPrefab(kind == WorkKind.Kettle ? "smelter" : "piece_workbench");
        var root = Assets.CreatePiece(Prefab(kind), reference);
        var station = root.AddComponent<WorkshopStation>();
        station.Kind = kind;
        var footprint = DeviceFootprint.For(kind);
        var body = Assets.Body(root, footprint, kind == WorkKind.Prep ? .92f : .24f);
        switch (kind)
        {
            case WorkKind.Kettle:
                Assets.Box(body, new Vector3(0, .9f, 0), new Vector3(1.62f, 1.32f, 1.62f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Assets.Box(body, new Vector3(side * 1.26f, .88f, 0), new Vector3(.25f, 1.28f, 1.86f));
                    Assets.Box(body, new Vector3(side * 1.26f, 1.91f, 0), new Vector3(.25f, .78f, .84f));
                }
                Assets.Box(body, new Vector3(0, 1.28f, 0), new Vector3(2.88f, .25f, .25f));
                Assets.Box(body, new Vector3(0, 2.35f, 0), new Vector3(2.96f, .48f, .36f));
                break;
            case WorkKind.Kneader:
                Assets.Box(body, new Vector3(0, .33f, 0), new Vector3(2.92f, .18f, 1.1f));
                Assets.Box(body, new Vector3(0, .99f, 0), new Vector3(2.21f, 1.14f, 1.77f));
                Assets.Box(body, new Vector3(0, 1.99f, .21f), new Vector3(2.38f, .86f, 1.24f));
                break;
            default:
                bool fish = kind == WorkKind.Fish;
                float z = fish ? .32f : 0;
                if (fish)
                {
                    Assets.Box(body, new Vector3(0, .58f, z), new Vector3(2, .68f, 1.27f));
                    Assets.Box(body, new Vector3(0, .89f, -.38f), new Vector3(.52f, .26f, .3f));
                    Assets.Box(body, new Vector3(0, .74f, -.68f), new Vector3(.52f, .26f, .37f));
                }
                Assets.Box(body, new Vector3(0, 1.09f, z), new Vector3(1.96f, .34f, fish ? 1.16f : .94f));
                Assets.Box(body, new Vector3(fish ? -.27f : -.45f, 1.55f, fish ? .26f : -.12f),
                    new Vector3(fish ? 1.46f : .94f, .58f, fish ? .7f : .18f));
                break;
        }
        Assets.AddPiece(root, reference, Token(kind), description, icon, () => WorkshopVisuals.Build(root, kind), costs);
    }
}
