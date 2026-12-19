// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

internal static class BuildCamera
{
	internal static bool IsActive => PlacementRules.Enabled && BuildingPlacement.BuildCameraController.BuildCameraActive;
}

[HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
internal static class Patch_Location_IsInsideNoBuildLocation
{
	[HarmonyPrefix]
	private static bool AllInOne_AllowBuilding(ref bool __result)
	{
		if (!PlacementRules.Enabled || AllInOnePlugin.BuildInNoBuildZones?.Value != true)
		{
			return true;
		}
		__result = false;
		return false;
	}
}
