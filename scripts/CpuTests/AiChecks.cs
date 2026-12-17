using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using AllInOne.CommunityPatch;
using HarmonyLib;
using Mono.Cecil;
using UnityEngine;

static class AiChecks
{
    static void Assert(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        VerifyGuard();
        var origin = new Vector3(-2, 3001, 7);
        int cases = 0;
        foreach (float hear in new[] { -1f, 0, 12, 32, float.NaN, float.PositiveInfinity })
        foreach (float view in new[] { -1f, 0, 4, 30, float.NaN, float.PositiveInfinity })
        foreach (float distance in new[] { 0f, .0001f, 4f, 12f, 30f, 32f, 32.0001f, 80f, float.NaN })
        {
            var target = origin + new Vector3(distance, 0, 0);
            float d = Vector3.Distance(target, origin);
            bool outside = AiPerception.Outside(origin, target, hear, view, out bool beyond);
            Assert(beyond == (d > hear), "Hearing boundary");
            Assert(outside == (d > hear && d > view), "Strict outer sensing bound");
            if (outside)
                Assert(d > Mathf.Min(12f, hear) && d > view, "Interior target could still be sensed");
            cases++;
        }
        VerifyTouches();
        System.Console.WriteLine($"AI: {cases} sensing bounds, passive-rule IL, fallback and same-step navigation cache passed.");
    }

    static void VerifyGuard()
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
        var sense = typeof(BaseAI).GetMethods().Single(m => m.Name == "CanSenseTarget" && m.IsStatic);
        var wrapper = typeof(BaseAI).GetMethod("CanSenseTarget", [typeof(Character), typeof(bool)]);
        var helpers = AiPerception.Helpers().ToHashSet();
        var ghost = helpers.Single(m => m.DeclaringType == typeof(Player) && m.Name == "InGhostMode");
        var fly = helpers.Single(m => m.DeclaringType == typeof(Player) && m.Name == "InDebugFlyMode");
        Patch Dev(Type type, string method) => new(type.GetMethod(method, hidden), 0, "server_devcommands", 400, [], [], false);
        var ghostHook = Dev(typeof(ServerDevcommands.GhostFeatures), "InGhostModePostfix");
        var flyHook = Dev(typeof(ServerDevcommands.FlyFeatures), "InDebugFlyModePostfix");
        Assert(AiPerception.CompatibleHelper(ghost, new Patches([], [ghostHook], [], [], [])) &&
            AiPerception.CompatibleHelper(fly, new Patches([], [flyHook], [], [], [])),
            "Reviewed visibility postfixes should keep the distance guard available");
        Assert(!AiPerception.CompatibleHelper(ghost, new Patches([], [flyHook], [], [], [])) &&
            !AiPerception.CompatibleHelper(fly, new Patches([flyHook], [], [], [], [])) &&
            !AiPerception.CompatibleHelper(ghost, new Patches([], [ghostHook], [ghostHook], [], [])),
            "Reject changed targets, prefixes and rewrites even for a known owner");
        Assert(wrapper is { IsStatic: false } && !helpers.Contains(wrapper) &&
            helpers.Any(m => m.IsStatic && m.Name == "CanHearTarget") &&
            helpers.Any(m => m.IsStatic && m.Name == "CanSeeTarget"),
            "Keep Seasons on the outer caller while protecting both skipped helpers");
        using var game = ModuleDefinition.ReadModule(sense.Module.Assembly.Location);
        var (il, code) = Bindings.ReadBody(game, sense, new DynamicMethod("sense", typeof(void), Type.EmptyTypes));
        var patch = typeof(AiPerception).GetMethod("AllInOne_SenseTranspiler", hidden);
        List<CodeInstruction> Rewrite(List<CodeInstruction> original) =>
            ((IEnumerable<CodeInstruction>)patch.Invoke(null, [original, il, sense])).ToList();
        var changed = code.ConvertAll(i => new CodeInstruction(i));
        changed.RemoveAll(i => i.operand is MethodInfo m && m.Name == "CanHearTarget");
        Assert(Rewrite(changed).Count == changed.Count, "Unknown sensing code should pass through untouched");
        var guards = Rewrite(code);
        int Index(string name) => guards.FindIndex(i => i.operand is MethodInfo m && m.Name == name);
        int skip = Index("Skip");
        Assert(Index("IsAlerted") >= 0 && Index("IsAlerted") < skip && skip < Index("CanHearTarget") &&
            Index("CanHearTarget") < Index("CanSeeTarget"), "Guard must leave passive and vanilla helper calls in order");
        Assert(guards[skip + 1].opcode == OpCodes.Brtrue &&
            guards[^2].labels.Contains((Label)guards[skip + 1].operand), "Skip must return false");
        Assert(guards[skip + 3].opcode == OpCodes.Brtrue &&
            guards[Index("CanSeeTarget") - 7].labels.Contains((Label)guards[skip + 3].operand),
            "An inaudible target must still reach sight with its full argument list");
        foreach (var branch in guards.Where(i => i.operand is Label))
            Assert(guards.Count(i => i.labels.Contains((Label)branch.operand)) == 1, "Broken sensing branch");
    }

    static Pathfinding NewNav()
    {
        var nav = (Pathfinding)RuntimeHelpers.GetUninitializedObject(typeof(Pathfinding));
        nav.m_tileSize = 32;
        nav.m_cachedTileID = new Vector3Int(-10000, -10000, -10000);
        nav.m_tiles = new();
        return nav;
    }

    static void VerifyTouches()
    {
        var baseline = NewNav();
        var actual = NewNav();
        var a = new Vector3Int(-7, 0, 1);
        var b = new Vector3Int(-6, 1, 1);
        static void Compare(Pathfinding expected, Pathfinding tested)
        {
            Assert(expected.m_tiles.Keys.SequenceEqual(tested.m_tiles.Keys) &&
                expected.m_cachedTileID == tested.m_cachedTileID &&
                expected.m_cachedTile.m_tile == tested.m_cachedTile.m_tile, "Navigation side effects");
            foreach (var pair in expected.m_tiles)
                Assert(pair.Value.m_pokeTime == tested.m_tiles[pair.Key].m_pokeTime, "Navigation touch lost");
        }
        int Step(Vector3Int from, Vector3Int to, float clock = 42f, int frame = 96)
        {
            PathTiles.Refresh(baseline, from, to, clock);
            int result = PathTiles.RefreshBatch(actual, from, to, clock, frame);
            Compare(baseline, actual);
            return result;
        }
        PathTiles.Reset();
        Assert(Step(a, b) == 4 && Step(b, a) == 18, "Reversed endpoint reuse");
        Assert(Step(a, a) == 18 && Step(a, a, 42.02f) == 9, "Distinct physics steps");
        Assert(Step(a, a, 42.02f, 97) == 9, "Paused frame");
        Assert(Step(new(a.x, a.y, 2), new(a.x, a.y, 2)) == 9, "Agent type in key");
        Step(a, b);
        foreach (var nav in new[] { baseline, actual })
        {
            nav.GetNavTile(a);
            nav.m_tiles.Remove(a);
        }
        Assert(Step(a, a) == 0, "Stale center must still recreate the missing tile");
        Step(a, a);
        PathTiles.Invalidate();
        Assert(Step(a, a) == 9, "Timeout invalidation");
        Assert(PathTiles.RefreshBatch(NewNav(), a, a, 42, 96) == 9, "Other pathfinding instance");
        PathTiles.Reset();
    }
}

namespace ServerDevcommands
{
    static class GhostFeatures { static bool InGhostModePostfix(bool result, Player player) => result; }
    static class FlyFeatures { static bool InDebugFlyModePostfix(bool result, Player player) => result; }
}
