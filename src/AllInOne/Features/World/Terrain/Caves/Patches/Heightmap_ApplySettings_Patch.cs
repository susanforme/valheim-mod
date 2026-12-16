using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Heightmap), "ApplySettings")]
internal static class Heightmap_ApplySettings_Patch
{
	private static void Postfix(Heightmap __instance)
	{
		if (!__instance.IsDistantLod)
		{
			VoxelWorld.GetZone(__instance)?.CaptureRendererProperties();
		}
	}
}
