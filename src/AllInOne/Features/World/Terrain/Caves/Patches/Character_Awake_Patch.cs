using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Character), "Awake")]
internal static class Character_Awake_Patch
{
	private static void Postfix(Character __instance)
	{
		if (!__instance.IsPlayer())
		{
			Rescue.TryUnbury(__instance.m_nview, __instance.transform, __instance.m_body, 1f, 1.5f);
		}
	}
}
