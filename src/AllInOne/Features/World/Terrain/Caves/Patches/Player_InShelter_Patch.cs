using HarmonyLib;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Player), "InShelter")]
internal static class Player_InShelter_Patch
{
	private static void Postfix(Player __instance, ref bool __result)
	{
		if (!__result && !(__instance != Player.m_localPlayer) && CaveShelter.PlayerSheltered())
		{
			__result = true;
		}
	}
}
