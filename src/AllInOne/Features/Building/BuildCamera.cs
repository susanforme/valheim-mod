// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

internal static class BuildCamera
{
	internal static bool IsActive => Valheim_Build_Camera.Valheim_Build_CameraPlugin.BuildCameraActive;
}

[HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
internal static class Patch_Location_IsInsideNoBuildLocation
{
	private static bool Prefix(ref bool __result)
	{
		if (AllInOnePlugin.BuildInNoBuildZones == null || !AllInOnePlugin.BuildInNoBuildZones.Value)
		{
			return true;
		}
		__result = false;
		return false;
	}
}
