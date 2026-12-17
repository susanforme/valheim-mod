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
        root.AddComponent<WorkshopStation>().Kind = kind;
        // All hit boxes live on the interacting root, including those above the tabletop.
        if (kind is WorkKind.Kettle or WorkKind.Kneader)
        {
            Assets.Box(root, new Vector3(0, .7f, 0), new Vector3(2.35f, 1.4f, 1.74f));
            if (kind == WorkKind.Kneader)
                Assets.Box(root, new Vector3(0, 1.775f, .21f), new Vector3(2.32f, .75f, 1.15f));
            else
                Assets.Box(root, new Vector3(0, 1.85f, 0), new Vector3(2.32f, .9f, .56f));
        }
        else
        {
            Assets.Box(root, new Vector3(0, .46f, 0), new Vector3(2.4f, .92f, 1.3f));
            Assets.Box(root, new Vector3(0, 1.37f, .14f), new Vector3(1.9f, .9f, .62f));
            if (kind == WorkKind.Fish)
            {
                // Approximate the sloping chute without a child collider that can intercept Use.
                Assets.Box(root, new Vector3(0, .89f, -.7f), new Vector3(.6f, .26f, .3f));
                Assets.Box(root, new Vector3(0, .74f, -.98f), new Vector3(.6f, .26f, .3f));
            }
        }
        Assets.AddPiece(root, reference, Token(kind), description, icon, () => WorkshopVisuals.Build(root, kind), costs);
    }
}
