using AllInOne.Terrain.Caves.Voxels;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(Heightmap))]
internal static class TerrainRebuilds
{
	private sealed class Tile
	{
		internal int? Waiting;
		internal string Request;
	}

	private static ConditionalWeakTable<Heightmap, Tile> tiles = new();
	private static TileBudget budget;
	private static bool compatible;

	internal static void Reset()
	{
		tiles = new();
		budget = default;
		compatible = false;
	}

	internal static void Check()
	{
		compatible = QueryHooks.Exclusive(QueryHooks.Unique(typeof(Heightmap), "CustomLateUpdate"));
		if (!compatible) QueryHooks.Warn(typeof(Heightmap), "CustomLateUpdate");
	}

	// A modifier loaded with the scene queues Poke(2). Keep that flag intact
	// until the game runs CustomLateUpdate again. Further Pokes then coalesce.
	// Direct edits, Poke(1), OnEnable and ForceGenerateAll never pass this gate.
	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch("CustomLateUpdate")]
	private static bool Queued(Heightmap __instance)
	{
		if (__instance.m_doLateUpdate != 2 || !compatible || !Settings.Ready ||
			Rules.QueuedTiles.Value <= 0 || !ZNet.instance || __instance.IsDistantLod) return true;
		if (!Settings.Dedicated && (!Player.m_localPlayer || Player.m_localPlayer.IsTeleporting())) return true;
		var tile = tiles.GetOrCreateValue(__instance);
		bool run = budget.Allow(Time.frameCount, Rules.QueuedTiles.Value, Nearby(__instance), ref tile.Waiting);
		if (!run && PerformanceMetrics.Enabled) FrameTrace.DeferTile();
		return run;
	}

	private static bool Nearby(Heightmap map)
	{
		var center = map.transform.position;
		float extent = map.m_width * map.m_scale * .5f + 16f;
		bool Contains(Vector3 point) => Mathf.Abs(point.x - center.x) <= extent && Mathf.Abs(point.z - center.z) <= extent;
		var net = ZNet.instance;
		if (Contains(net.GetReferencePosition())) return true;
		foreach (var player in Player.GetAllPlayers())
			if (player && Contains(player.transform.position)) return true;
		if (net.IsServer())
			foreach (var peer in net.GetPeers()) if (Contains(peer.GetRefPos())) return true;
		return false;
	}

	[HarmonyPrefix, HarmonyPatch("OnEnable")]
	private static void Enabled(Heightmap __instance)
	{
		if (PerformanceMetrics.Enabled) tiles.GetOrCreateValue(__instance).Request = "OnEnable";
	}

	[HarmonyPrefix, HarmonyPatch("Poke")]
	private static void Request(Heightmap __instance, int delayed)
	{
		if (PerformanceMetrics.Enabled)
			tiles.GetOrCreateValue(__instance).Request = delayed switch { 2 => "Poke(2)", 1 => "Poke(1)", _ => "Poke(0)" };
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch("Regenerate")]
	private static void Start(Heightmap __instance, out (PerformanceMetrics.Timer Timer, string Request) __state)
	{
		string request = null;
		if (tiles.TryGetValue(__instance, out var tile))
		{
			tile.Waiting = null;
			request = tile.Request;
			tile.Request = null;
		}
		__state = (PerformanceMetrics.Start(), request);
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch("Regenerate")]
	private static void End(Heightmap __instance, (PerformanceMetrics.Timer Timer, string Request) __state, bool __runOriginal)
	{
		if (__runOriginal) VoxelWorld.OnHeightmapRegenerated(__instance);
		if (!__state.Timer.Active || !__instance) return;
		long ticks = __state.Timer.ElapsedTicks;
		FrameTrace.Record(Phase.Regenerate, __state.Timer.Start, ticks);
		var zone = ZoneSystem.GetZone(__instance.transform.position);
		FrameTrace.Terrain(__instance.GetInstanceID(), zone.x, zone.y,
			__instance.IsDistantLod ? "TerrainLod" : __state.Request ?? "Regenerate", ticks);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch("RebuildCollisionMesh")]
	private static void BeginCollision(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.RebuildCollisionMesh);

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch("RebuildCollisionMesh")]
	private static void EndCollision(Heightmap __instance, FrameTrace.Scope __state, bool __runOriginal)
	{
		if (__runOriginal) TerrainDomain.CollisionRebuilt(__instance);
		__state.Dispose();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch("RebuildRenderMesh")]
	private static void BeginRender(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.RebuildRenderMesh);

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch("RebuildRenderMesh")]
	private static void EndRender(Heightmap __instance, FrameTrace.Scope __state, bool __runOriginal)
	{
		if (__runOriginal) TerrainDomain.RenderRebuilt(__instance);
		__state.Dispose();
	}
}
