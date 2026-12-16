using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
internal static class ZInput_GetMouseScrollWheel_Patch
{
	private static void Postfix(ref float __result)
	{
		if (DigHud.WantsScroll && __result != 0f)
		{
			DigHud.ConsumeScroll(__result);
			__result = 0f;
		}
	}
}
