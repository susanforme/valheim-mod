using System.Reflection;
using AllInOne.CommunityPatch;
using HarmonyLib;
using UnityEngine;

static class TerrainCompatibilityChecks
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    static Patch Hook(Type type, string method, string owner) =>
        new(type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static), 0, owner, 400, [], [], false);

    internal static TraderTerrain Islands()
    {
        var height = QueryHooks.Unique(typeof(WorldGenerator), "GetBiomeHeight");
        var hook = Hook(typeof(HypnoCode.Sea.SeaTerrainPatches.BiomeHeight), "Postfix", ModHooks.Trader);
        var hooks = new Patches([], [hook], [], [], []);
        TraderTerrain trader = null;
        Require(!TraderTerrain.Compatible(height, new Patches([hook], [], [], [], []), ref trader) &&
            !TraderTerrain.Compatible(QueryHooks.Unique(typeof(WorldGenerator), "GetTerrainDelta"), hooks, ref trader),
            "Unknown terrain rewrite accepted");
        Require(TraderTerrain.Compatible(height, hooks, ref trader), "Trader terrain adapter missing");
        var colors = Hook(typeof(ImmersiveTrader.Components.MokraGroundColours), "Postfix", ModHooks.Trader);
        bool Accepts(string name) => TerrainMeshJobs.KnownWrapper(name, colors.owner, colors.PatchMethod);
        Require(Accepts("RebuildRenderMesh"), "Original trader palette hook");
        ModHooks.TraderVersion = "1.6.11";
        Require(TraderTerrain.Compatible(height, hooks, ref trader) &&
            Accepts("RebuildRenderMesh") && !Accepts("RebuildCollisionMesh"), "Standalone trader hooks");
        ModHooks.TraderVersion = "1.6.12";
        Require(!TraderTerrain.Compatible(height, hooks, ref trader) && !Accepts("RebuildRenderMesh"),
            "Unknown trader version must retain original terrain loops");
        ModHooks.TraderVersion = "1.6.9";
        HypnoCode.Sea.SeaTerrain.Table = [new() { X = 138, Z = 70, Reach = 10 }];
        Require(!trader.Outside(Vector3.zero, 64, 2) && trader.Outside(Vector3.zero, 32, 2), "Island boundary");
        HypnoCode.Sea.SeaTerrain.Table = [new() { X = -32, Z = -8, Reach = 5 }];
        Require(!trader.Unchanged() && !trader.Outside(new(-64, 0, -64), 32, 2), "Replaced island table");
        HypnoCode.Sea.SeaTerrain.Bypass = true;
        Require(!trader.Outside(Vector3.zero, 32, 2), "Thread-local bypass");
        HypnoCode.Sea.SeaTerrain.Bypass = false;
        HypnoCode.Sea.LabWorld.On = true;
        Require(!trader.Outside(Vector3.zero, 32, 2), "Trader test world");
        HypnoCode.Sea.LabWorld.On = false;
        HypnoCode.Sea.SeaTerrain.Table = [new() { X = 0, Z = 0, Reach = 8 }];
        return trader;
    }

    internal static void SeasonsOnCaller(Heightmap tile, WorldGenerator gen, Vector3 origin)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
        const string seasons = "shudnal.Seasons";
        const string collision = "RebuildCollisionMesh";
        var health = Hook(typeof(Seasons.WearNTear_SetHealthVisual_UpdateCoverStatus), "Postfix", seasons);
        var foreign = Hook(typeof(Seasons.WearNTear_SetHealthVisual_UpdateCoverStatus), "Postfix", "unknown");
        Require(AllInOne.CommunityPatch.Client.BaseCompatibility.LocalHealth(new Patches([], [health], [], [], [])) &&
            !AllInOne.CommunityPatch.Client.BaseCompatibility.LocalHealth(new Patches([health], [], [], [], [])) &&
            !AllInOne.CommunityPatch.Client.BaseCompatibility.LocalHealth(new Patches([], [health, foreign], [], [], [])) &&
            !AllInOne.CommunityPatch.Client.BaseCompatibility.LocalHealth(new Patches([], [], [health], [], [])),
            "Only the reviewed health callback may narrow a renderer check");
        var snow = Hook(typeof(Seasons.Heightmap_Geometry_SnowCover), "Postfix", seasons);
        var bake = Hook(typeof(TerrainMeshJobs), "AllInOne_Collision", AllInOnePlugin.PluginGuid);
        var combined = new Patches([], [snow], [bake], [], []);
        Require(TerrainMeshJobs.RejectedHook(collision, combined) == null &&
            TerrainMeshJobs.RejectedHook(collision, new Patches([], [], [bake], [], [])) == null,
            "Snow invalidation runs after the mesh handoff and must not block baking");
        var unknown = Hook(typeof(Seasons.Heightmap_GetBiomeColor_TerrainColor), "Postfix", seasons);
        Require(TerrainMeshJobs.RejectedHook("Regenerate", combined) != null &&
            TerrainMeshJobs.RejectedHook(collision, new Patches([snow], [], [bake], [], [])) != null &&
            TerrainMeshJobs.RejectedHook(collision, new Patches([], [], [snow, bake], [], [])) != null &&
            TerrainMeshJobs.RejectedHook(collision, new Patches([], [snow, unknown], [bake], [], []))
                ?.Contains("Seasons.Heightmap_GetBiomeColor_TerrainColor.Postfix") == true,
            "A different target, stage or extra hook should preserve the original collision code and name the offender");
        var color = typeof(Seasons.Heightmap_GetBiomeColor_TerrainColor);
        var edge = Hook(typeof(Seasons.Heightmap_GetBiomeColor_BiomesEdgeFix), "Postfix", seasons);
        Require(TerrainMeshJobs.SeasonColors(new Patches([], [], [], [], []), true, out var empty) && empty == null,
            "Unpatched color method should use the original palette");
        Require(TerrainMeshJobs.SeasonColors(new Patches([Hook(color, "Prefix", seasons)],
            [Hook(color, "Postfix", seasons)], [], [], []), false, out _), "Season palette rejected");
        Require(!TerrainMeshJobs.SeasonColors(new Patches([], [edge, edge], [], [], []), true, out _) &&
            !TerrainMeshJobs.SeasonColors(new Patches([], [edge], [edge], [], []), true, out _),
            "Unexpected color hooks must keep original loop");
        Require(TerrainMeshJobs.SeasonColors(new Patches([], [edge], [], [], []), true, out var callback) &&
            callback != null, "Season edge callback missing");
        var active = typeof(TerrainMeshJobs).GetField("edge", hidden);
        active.SetValue(null, callback);
        int caller = Environment.CurrentManagedThreadId;
        tile.m_width = 64;
        tile.m_isDistantLod = false;
        LoadingChecks.Original(tile, gen, origin);
        var raw = Heightmap.s_tempColors.ToArray();
        foreach (float factor in new[] { 0.25f, 0.75f, 0f })
        {
            int calls = 0;
            Seasons.Heightmap_GetBiomeColor_BiomesEdgeFix.Apply = (Heightmap h, float x, float y, ref Color value) =>
            {
                int i = calls++;
                Require(ReferenceEquals(tile, h) && caller == Environment.CurrentManagedThreadId &&
                    x == DUtils.SmoothStep(0, 1, (i % 65) / 64f) && y == DUtils.SmoothStep(0, 1, (i / 65) / 64f),
                    "Wrong thread, tile or season blend weights");
                value = Color.Lerp(value, new Color(x, y, 1, 0), factor);
            };
            LoadingChecks.Patched(tile, gen, origin);
            Require(calls == raw.Length, "Skipped seasonal color on a cache hit");
            for (int i = 0; i < raw.Length; ++i)
            {
                float x = DUtils.SmoothStep(0, 1, (i % 65) / 64f);
                float y = DUtils.SmoothStep(0, 1, (i / 65) / 64f);
                Color32 expected = Color.Lerp(raw[i], new Color(x, y, 1, 0), factor);
                Require(expected.Equals(Heightmap.s_tempColors[i]), "Stale seasonal color");
            }
        }
        active.SetValue(null, null);
        Seasons.Heightmap_GetBiomeColor_BiomesEdgeFix.Apply = null;
        System.Console.WriteLine("Season edge callback: three palettes on one cached tile, 12675 caller-thread samples.");
    }
}

namespace ImmersiveTrader.Components { class MokraGroundColours { static void Postfix() {} } }

namespace HypnoCode.Sea
{
    class SeaTerrainPatches { internal class BiomeHeight { static void Postfix() {} } }
    class TerrainSite { internal float X, Z, Reach; }
    static class SeaTerrain
    {
        internal static TerrainSite[] Table { get; set; } = [];
        internal static bool Bypass { get; set; }
    }
    static class LabWorld { internal static bool On { get; set; } }
}

namespace Seasons
{
    static class WearNTear_SetHealthVisual_UpdateCoverStatus
    {
        static void Postfix(WearNTear __instance) {}
    }
    static class Heightmap_Geometry_SnowCover
    {
        static void Postfix(Heightmap __instance) {}
    }
    static class Heightmap_GetBiomeColor_TerrainColor
    {
        static void Prefix() {}
        static void Postfix() {}
    }
    static class Heightmap_GetBiomeColor_BiomesEdgeFix
    {
        internal static VertexGrid.EdgeColor Apply;
        static void Postfix(Heightmap tile, float ix, float iy, ref Color color) => Apply(tile, ix, iy, ref color);
    }
}
