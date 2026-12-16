using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(ItemDrop), "TerrainCheck")]
internal static class ItemDrop_TerrainCheck_Patch
{
	private static bool Prefix(ItemDrop __instance)
	{
		return !Rescue.HandleTerrainCheck(__instance.transform, __instance.m_body, 0.3f, 0.5f);
	}
}
