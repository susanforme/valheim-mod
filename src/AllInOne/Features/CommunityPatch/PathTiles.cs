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
	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		compatible = patched;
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
			nav.PokeArea(from, agent);
			nav.PokeArea(to, agent);
			return;
		}
		using var sample = PerformanceMetrics.Measure(WorkKind.Navigation);
		int skipped = Refresh(nav, nav.GetTile(from, agent), nav.GetTile(to, agent), Time.time);
		PerformanceMetrics.Count(WorkKind.Navigation, 18, skipped);
	}

	internal static int Refresh(Pathfinding nav, Vector3Int first, Vector3Int last, float time)
	{
		// TimeoutTiles may leave a removed tile in the game's last lookup.
		// A second visit must then recreate it just as in the unmerged traversal.
		bool stale = nav.m_cachedTileID == first &&
			(!nav.m_tiles.TryGetValue(first, out var entry) || !ReferenceEquals(entry, nav.m_cachedTile));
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
