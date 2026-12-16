using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(TerrainComp), "Awake")]
internal static class TerrainComp_Awake_Patch
{
	private static bool Prefix(TerrainComp __instance)
	{
		return TerrainCompDedup.Resolve(__instance);
	}
}
