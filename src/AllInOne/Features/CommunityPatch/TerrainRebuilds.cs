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
		internal bool ChargeRebuild;
		internal string Request;
	}

	private static ConditionalWeakTable<Heightmap, Tile> tiles = new();
	private static TileBudget budget;
	private static bool compatible;
	private static int? rebuilt;
	internal static bool RebuiltThisFrame => rebuilt == Time.frameCount;

	internal static void Reset()
	{
		tiles = new();
		budget = default;
		rebuilt = null;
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
	private static bool AllInOne_Queued(Heightmap __instance)
	{
		if (__instance.m_doLateUpdate != 2 || !compatible || !Settings.Ready ||
			Rules.QueuedTiles <= 0 || !ZNet.instance || __instance.IsDistantLod) return true;
		if (!Settings.Dedicated && (!Player.m_localPlayer || Player.m_localPlayer.IsTeleporting())) return true;
		var tile = tiles.GetOrCreateValue(__instance);
		int now = Time.frameCount;
		bool nearby = Nearby(__instance);
		// Full regeneration also publishes collision and invalidates attached
		// pieces. Only distant paint may wait on a client display preference.
		bool paint = __instance.m_regenRequest == Heightmap.RegenRequest.PaintOnly;
		bool wait = Client.DisplayWork.WaitForPaint(now, paint, nearby, ref tile.Waiting);
		bool run = !wait && budget.Allow(now, Rules.QueuedTiles, nearby, ref tile.Waiting,
			!paint && !nearby && (RebuiltThisFrame || FrameBudget.RemainingMs <= 0));
		tile.ChargeRebuild = run && !Settings.Dedicated && FrameBudget.Adaptive;
		if (!run && PerformanceMetrics.Enabled) FrameTrace.DeferTile();
		return run;
	}

	internal static bool Nearby(Heightmap map)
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

	// CustomLateUpdate runs on every active tile, even when idle. Charge only
	// the actual Regenerate call, reusing the diagnostic timestamps if active.
	private struct Rebuild
	{
		internal PerformanceMetrics.Timer Timer;
		internal FrameBudget.Slice? Slice;
		internal string Request;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch("Regenerate")]
	private static void AllInOne_StartRebuild(Heightmap __instance, out Rebuild __state)
	{
		if (FrameBudget.Adaptive && __instance.m_regenRequest != Heightmap.RegenRequest.PaintOnly)
			rebuilt = Time.frameCount;
		__state = new Rebuild { Timer = PerformanceMetrics.Start() };
		if (tiles.TryGetValue(__instance, out var tile))
		{
			tile.Waiting = null;
			__state.Request = tile.Request;
			tile.Request = null;
			if (tile.ChargeRebuild)
			{
				tile.ChargeRebuild = false;
				__state.Slice = __state.Timer.Active ? new FrameBudget.Slice(__state.Timer.Start) : FrameBudget.Enter();
			}
		}
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch("Regenerate")]
	private static void End(Heightmap __instance, bool __runOriginal)
	{
		if (__runOriginal) VoxelWorld.OnHeightmapRegenerated(__instance);
	}

	[HarmonyFinalizer, HarmonyPatch("Regenerate")]
	private static void Finish(Heightmap __instance, Rebuild __state)
	{
		if (!__state.Timer.Active)
		{
			__state.Slice?.Dispose();
			return;
		}
		long ticks = __state.Timer.ElapsedTicks;
		if (__state.Slice.HasValue) FrameBudget.EndShared(Time.frameCount, __state.Timer.Start + ticks);
		if (!__instance) return;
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
