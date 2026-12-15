// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(CraftingStation), "GetExtensions")]
internal static class Patch_CraftingStation_GetExtensions
{
	private static void Prefix(CraftingStation __instance, out float __state)
	{
		__state = __instance.m_rangeBuild;
		if (Settings.Ready && AllInOnePlugin.StationRangeEnabled?.Value == true)
		{
			__instance.m_rangeBuild = AllInOnePlugin.StationBuildRange.Value;
		}
	}

	// Only the calculated build radius is cached by the game. Do not overwrite
	// the prefab baseline when switching worlds or disabling the custom range.
	private static void Postfix(CraftingStation __instance, float __state) => __instance.m_rangeBuild = __state;
}
