using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// GetPath touches two 3x3 blocks consecutively, with the same agent and
// Time.time. Keep the first-touch order and the final one-entry tile cache.
[HarmonyPatch(typeof(Pathfinding), "GetPath")]
internal static class PathTiles
{
	private static bool patched, compatible;
	// Direct-mapped, bounded by a fixed number of centers irrespective of world
	// size. A collision loses a cache hit, never a tile update. No path data.
	private struct TouchBlock
	{
		internal Vector3Int Center;
		internal uint Stamp;
	}
	private static readonly TouchBlock[] Blocks = new TouchBlock[64];
	private static object tiles;
	private static int tileCount, frame;
	private static uint stamp;
	private static float clock;
	private static bool batch;

	internal static void Reset()
	{
		compatible = batch = false;
		Invalidate();
	}

	internal static void Invalidate() => tiles = null;

	internal static void Check()
	{
		Invalidate();
		compatible = patched;
		var timeout = QueryHooks.Unique(typeof(Pathfinding), "TimeoutTiles");
		var lookup = AccessTools.DeclaredMethod(typeof(Pathfinding), "GetNavTile", new[] { typeof(Vector3Int) });
		batch = timeout?.GetMethodBody()?.GetILAsByteArray().Length == 152 &&
			lookup?.GetMethodBody()?.GetILAsByteArray().Length == 108 && QueryHooks.Exclusive(timeout);
		foreach (var method in typeof(Pathfinding).GetMethods(BindingFlags.Instance | BindingFlags.Public |
			BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
		{
			if (method.Name is "GetPath" or "PokeArea" or "PokeTile" or "GetTile" or "GetNavTile" or "GetTilePos")
				compatible &= QueryHooks.Exclusive(method);
		}
		if (!compatible) QueryHooks.Warn(typeof(Pathfinding), "GetPath");
	}

	private static void Touch(Pathfinding nav, Vector3 from, Pathfinding.AgentType agent, Vector3 to)
	{
		if (!compatible || !Rules.NavigationTiles.Active())
		{
			Invalidate();
			nav.PokeArea(from, agent);
			nav.PokeArea(to, agent);
			return;
		}
		using var sample = PerformanceMetrics.Measure(WorkKind.Navigation);
		var first = nav.GetTile(from, agent);
		var last = nav.GetTile(to, agent);
		int skipped = batch ? RefreshBatch(nav, first, last, Time.time, Time.frameCount) : Refresh(nav, first, last, Time.time);
		PerformanceMetrics.Count(WorkKind.Navigation, 18, skipped);
	}

	private static int Slot(Vector3Int center) =>
		unchecked(center.x * 31 ^ center.y * 17 ^ center.z * 7) & (Blocks.Length - 1);

	// Time.time inside FixedUpdate is the physics clock. A render frame can
	// contain multiple ticks. Conversely, paused frames can share a timestamp.
	internal static int RefreshBatch(Pathfinding nav, Vector3Int first, Vector3Int last, float time, int now)
	{
		if (!ReferenceEquals(tiles, nav.m_tiles) || frame != now || clock != time || tileCount != nav.m_tiles.Count)
		{
			tiles = nav.m_tiles;
			frame = now;
			clock = time;
			if (++stamp == 0)
			{
				System.Array.Clear(Blocks, 0, Blocks.Length);
				stamp++;
			}
		}
		ref var origin = ref Blocks[Slot(first)];
		ref var destination = ref Blocks[Slot(last)];
		if (origin.Stamp == stamp && origin.Center == first && destination.Stamp == stamp && destination.Center == last)
		{
			// Restore the same last-tile cache as two complete PokeArea calls.
			nav.GetNavTile(new Vector3Int(last.x + 1, last.y + 1, last.z));
			return PerformanceMetrics.Enabled ? 18 : 0;
		}
		bool stale = Stale(nav, first);
		int skipped = Refresh(nav, first, last, time, stale);
		tileCount = nav.m_tiles.Count;
		if (stale) Invalidate();
		else
		{
			origin = new TouchBlock { Center = first, Stamp = stamp };
			destination = new TouchBlock { Center = last, Stamp = stamp };
		}
		return skipped;
	}

	private static bool Stale(Pathfinding nav, Vector3Int first) =>
		nav.m_cachedTileID == first && (!nav.m_tiles.TryGetValue(first, out var entry) || !ReferenceEquals(entry, nav.m_cachedTile));

	internal static int Refresh(Pathfinding nav, Vector3Int first, Vector3Int last, float time) =>
		Refresh(nav, first, last, time, Stale(nav, first));

	private static int Refresh(Pathfinding nav, Vector3Int first, Vector3Int last, float time, bool stale)
	{
		// TimeoutTiles may leave a removed tile in the game's last lookup.
		// A second visit must then recreate it just as in the unmerged traversal.
		FullBlock(nav, first, time);
		if (!stale && first == last) return PerformanceMetrics.Enabled ? 9 : 0;
		if (stale || last.z != first.z || unchecked((uint)(last.x - first.x + 2)) > 4 ||
			unchecked((uint)(last.y - first.y + 2)) > 4)
		{
			FullBlock(nav, last, time);
			return 0;
		}

		bool measure = PerformanceMetrics.Enabled;
		int skipped = 0;
		if (!Inside(first, last)) nav.GetNavTile(last).m_pokeTime = time;
		else if (measure) ++skipped;
		for (int y = -1; y <= 1; ++y)
		for (int x = -1; x <= 1; ++x)
		{
			if (x == 0 && y == 0) continue;
			var key = new Vector3Int(last.x + x, last.y + y, last.z);
			if (Inside(first, key))
			{
				if (x == 1 && y == 1) nav.GetNavTile(key);
				if (measure) skipped++;
			}
			else nav.GetNavTile(key).m_pokeTime = time;
		}
		return skipped;
	}

	private static bool Inside(Vector3Int center, Vector3Int key) =>
		unchecked((uint)(key.x - center.x + 1)) <= 2 && unchecked((uint)(key.y - center.y + 1)) <= 2;

	private static void FullBlock(Pathfinding nav, Vector3Int center, float time)
	{
		nav.GetNavTile(center).m_pokeTime = time;
		for (int y = -1; y <= 1; ++y)
		for (int x = -1; x <= 1; ++x)
			if (x != 0 || y != 0)
				nav.GetNavTile(new Vector3Int(center.x + x, center.y + y, center.z)).m_pokeTime = time;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		patched = false;
		var code = new List<CodeInstruction>(instructions);
		var area = QueryHooks.Unique(typeof(Pathfinding), "PokeArea");
		if (original.GetMethodBody()?.GetILAsByteArray().Length != 245 ||
			area?.GetMethodBody()?.GetILAsByteArray().Length != 86 ||
			QueryHooks.Unique(typeof(Pathfinding), "PokeTile")?.GetMethodBody()?.GetILAsByteArray().Length != 18) return code;
		int at = code.FindIndex(op => op.Calls(area));
		if (at < 3 || at + 4 >= code.Count || code.FindLastIndex(op => op.Calls(area)) != at + 4 ||
			code[at - 3].opcode != OpCodes.Ldarg_0 || code[at - 2].opcode != OpCodes.Ldarg_1 ||
			code[at - 1].opcode != OpCodes.Ldarg_S || code[at + 1].opcode != OpCodes.Ldarg_0 ||
			code[at + 2].opcode != OpCodes.Ldarg_2 || code[at + 3].opcode != OpCodes.Ldarg_S ||
			!Equals(code[at - 1].operand, code[at + 3].operand)) return code;
		for (int i = at; i <= at + 4; i++)
			if (code[i].labels.Count != 0 || code[i].blocks.Count != 0) return code;
		code[at] = new CodeInstruction(OpCodes.Ldarg_2);
		code[at + 1] = new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(PathTiles), nameof(Touch)));
		code.RemoveRange(at + 2, 3);
		patched = true;
		return code;
	}
}

// A removal followed by an insertion could leave Count unchanged. Expire
// the batch before the only in-world removal path, even if no tile expires.
[HarmonyPatch(typeof(Pathfinding), "TimeoutTiles")]
internal static class PathTileExpiry
{
	private static void Prefix() => PathTiles.Invalidate();
}
