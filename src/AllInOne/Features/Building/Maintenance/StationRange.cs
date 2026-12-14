// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(CraftingStation), "GetExtensions")]
internal static class Patch_CraftingStation_GetExtensions
{
	private static void Prefix(CraftingStation __instance)
	{
		if (AllInOnePlugin.StationRangeEnabled != null && AllInOnePlugin.StationRangeEnabled.Value)
		{
			__instance.m_rangeBuild = AllInOnePlugin.StationBuildRange.Value;
		}
	}
}
