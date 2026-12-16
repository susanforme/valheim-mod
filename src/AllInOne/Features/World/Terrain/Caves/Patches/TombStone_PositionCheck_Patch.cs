using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(TombStone), "PositionCheck")]
internal static class TombStone_PositionCheck_Patch
{
	private static bool Prefix(TombStone __instance)
	{
		return !Rescue.HandleTerrainCheck(__instance.transform, __instance.m_body, 0.3f, 0.5f);
	}
}
