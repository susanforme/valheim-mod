using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Floating), "TerrainCheck")]
internal static class Floating_TerrainCheck_Patch
{
	[HarmonyPrefix]
	private static bool AllInOne_CheckTerrain(Floating __instance)
	{
		if (!__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
		{
			return true;
		}
		return !Rescue.HandleTerrainCheck(__instance.transform, __instance.m_body, 0.3f, 0.5f, floating: true);
	}
}
