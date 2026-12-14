using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(ZSyncAnimation), "SetTrigger")]
public static class ZSyncAnimation_SetTrigger_Patch
{
	private static bool Prefix(ZSyncAnimation __instance, string name)
	{
		try
		{
			return !CrouchBowDrawOverlay.OnFireTrigger(__instance, name);
		}
		catch
		{
			return true;
		}
	}
}
