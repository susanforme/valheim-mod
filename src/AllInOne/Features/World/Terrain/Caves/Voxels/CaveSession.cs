using UnityEngine;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	internal static void InvalidateSurface(Heightmap map)
	{
		if (SectorProbes.Count > 0) SectorProbes.Remove(ZoneKey(map.transform.position));
		if (Settings.Dedicated || !Player.m_localPlayer) return;
		if (!map.IsPointInside(Player.m_localPlayer.transform.position, 8f)) return;
		CaveShelter.Reset();
		EnvMan_GetEnvironmentOverride_Patch.Invalidate();
	}

	internal static void Reset()
	{
		DirectHeight = false;
		ResetNetwork();
		foreach (var zone in Zones.Values) zone.Dispose(restoreHeightmap: true);
		Zones.Clear();
		VoxelZone.DestroyFinishedOrphans();
		DistantLod.Reset();
		CaveWork.Reset();
		TerrainCompDedup.Reset();
		CarveData.Reset();
		TemporaryHeightmaps.Clear();
		PumpList.Clear();
		PruneBoxes.Clear();
		ReplayedOps.Clear();
		SectorZdos.Clear();
		LastRev.Clear();
		FailedAttempts.Clear();
		SectorProbes.Clear();
		OpCache.Clear();
		restores = default;
		_origin = 0;
		LastSwingPrunedVolume = 0;
		_lastEffectTime = -99;
		DebugMode = "all";
		OverworldVisible = true;
		Character_CustomFixedUpdate_Patch.Reset();
		ZNetScene_IsAreaReady_Patch.Reset();
		TerrainOp_Awake_Patch.Reset();
		CaveShelter.Reset();
		MineRockSupport.Reset();
		if (!Settings.Dedicated)
		{
			Player_Update_DigHud_Patch.Reset();
			DigHud.Reset();
			DigSettings.Reset();
			ShaderLibrary.Reset();
			EnvMan_SetEnv_Patch.Reset();
			EnvMan_GetEnvironmentOverride_Patch.Reset();
			Attack_SpawnOnHitTerrain_Patch.LastHitPoint = null;
		}
	}
}
