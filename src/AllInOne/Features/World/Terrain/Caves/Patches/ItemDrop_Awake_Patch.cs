using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(ItemDrop), "Awake")]
internal static class ItemDrop_Awake_Patch
{
	private static void Postfix(ItemDrop __instance)
	{
		Rescue.TryUnbury(__instance.m_nview, __instance.transform, __instance.m_body, 0.3f, 0.5f);
	}
}
