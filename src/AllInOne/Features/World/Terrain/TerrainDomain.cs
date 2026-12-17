using System;
using UnityEngine;
using AllInOne.Terrain.Caves.Diagnostics;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Water;
using AllInOne.Terrain.Caves;
using AllInOne.Terrain.Caves.Voxels;
using HarmonyLib;

namespace AllInOne;

// Both systems follow the lifetime of the current world, including a headless one.
// Keep per-player previews and camera hooks out of the dedicated server.
[HarmonyPatch]
internal static class TerrainDomain
{
	internal static void Initialize()
	{
		CaveSettings.Initialize();
		WaterSystem.Initialize();
		if (!Settings.Dedicated && Terminal.m_terminalInitialized) Commands();
	}

	private static readonly SurfaceChanges<Heightmap> Changed = new(Refresh);
	private static ZNetScene scene;
	private static int commandRevision = -1;

	[HarmonyPostfix, HarmonyPatch(typeof(Terminal), "InitTerminal")]
	private static void Commands()
	{
		if (Settings.Dedicated) return;
		CaveCommand.Register();
		WaterSystem.RegisterCommand();
		commandRevision = Loc.Revision;
	}

	// Many digs can arrive from one ZDO. Update the surface once per tile,
	// after applying the batch, never while the density field is being built.
	internal static void SurfaceChanged(Heightmap map)
	{
		if (!map || map.IsDistantLod || !Changed.Mark(map)) return;
		VoxelWorld.InvalidateSurface(map);
	}

	private static void Refresh(Heightmap map)
	{
		if (map) WaterPatches.TerrainChanged(map);
	}

	internal static void FlushSurface(Heightmap map)
	{
		if (Settings.Ready) Changed.Flush(map);
	}

	internal static void ForgetSurface(Heightmap map) => Changed.Forget(map);

	internal static void StartWorld(ZNetScene current)
	{
		if (ReferenceEquals(scene, current)) return;
		if (!ReferenceEquals(scene, null)) ResetSession();
		scene = current;
		VoxelWorld.DirectHeight = CommunityPatch.QueryHooks.Exclusive(AccessTools.Method(typeof(Heightmap),
			nameof(Heightmap.GetHeight), new[] { typeof(Vector3), typeof(float).MakeByRefType() })) &&
			CommunityPatch.QueryHooks.Exclusive(AccessTools.Method(typeof(Heightmap), nameof(Heightmap.FindHeightmap), new[] { typeof(Vector3) }));
		WaterRecord.RegisterPrefab(current);
	}

	internal static void EndWorld(ZNetScene current)
	{
		if (ReferenceEquals(scene, current)) ResetSession();
	}

	internal static void Save()
	{
		if (!Settings.Ready || !scene || !scene.enabled || !ReferenceEquals(scene, ZNetScene.instance)) return;
		try
		{
			Changed.Flush();
			WaterSystem.FlushAll(saving: true);
		}
		catch (Exception e) { WaterPatches.Report(nameof(Save), e); }
	}

	internal static bool IsServerPatch(Type type) =>
		type == typeof(TerrainLifecycle) || type.Namespace == typeof(WaterSystem).Namespace ||
		(type.Namespace == typeof(CaveShelter).Namespace &&
		type != typeof(GameCamera_RayTestPoint_Patch) && type != typeof(Player_Update_DigHud_Patch) &&
		type != typeof(ZInput_GetMouseScrollWheel_Patch) && type != typeof(Player_PieceRayTest_Patch) &&
		type != typeof(EnvMan_GetEnvironmentOverride_Patch) && type != typeof(EnvMan_SetEnv_Patch) &&
		type != typeof(Player_InShelter_Patch));

	internal static void CollisionRebuilt(Heightmap map)
	{
		if (map.IsDistantLod) DistantLod.Register(map);
		else if (VoxelWorld.GetZone(map) != null) SurfaceChanged(map);
		else
		{
			// Preserve synchronous vanilla height changes for queries later in
			// this frame. An older voxel notification is superseded.
			Changed.Forget(map);
			Refresh(map);
		}
	}

	internal static void RenderRebuilt(Heightmap map)
	{
		if (map.IsDistantLod) DistantLod.OnRenderMeshRebuilt(map);
		else VoxelWorld.GetZone(map)?.OnVanillaRenderMeshRebuilt();
	}

	internal static bool HasDisplayTime() => FrameBudget.RemainingMs > 0;

	internal static void Tick()
	{
		if (!Settings.Dedicated && commandRevision != Loc.Revision && Terminal.m_terminalInitialized) Commands();
		// Account for the simulation work, but never gate it on a client
		// display budget. Visuals use whatever remains after collisions.
		using (new FrameTrace.Budgeted(Phase.WaterFlow))
		{
			if (Settings.Ready) Changed.Flush();
			WaterSystem.Tick();
		}
		VoxelWorld.PollNetwork();
		if (!Settings.Ready || !Game.instance || !ZNet.instance || ZNet.instance.HaveStopped)
		{
			// A physics worker can complete after the last zone was retired.
			VoxelZone.DestroyFinishedOrphans();
			return;
		}
		using (FrameTrace.Measure(Phase.CaveMesh)) VoxelWorld.PumpAllZones();
		if (Settings.Dedicated) return;
		using (new FrameTrace.Budgeted(Phase.CaveMesh)) DistantLod.Tick();
		using (new FrameTrace.Budgeted(Phase.WaterFlow)) WaterSystem.DrainVisuals();
	}

	internal static void ResetSession()
	{
		scene = null;
		Changed.Clear();
		try { VoxelWorld.Reset(); }
		finally
		{
			WaterSystem.Reset();
			Changed.Clear();
		}
	}
}
