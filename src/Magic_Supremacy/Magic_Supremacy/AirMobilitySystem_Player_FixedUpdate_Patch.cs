using HarmonyLib;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(Player), "FixedUpdate")]
public static class AirMobilitySystem_Player_FixedUpdate_Patch
{
	private static void Postfix(Player __instance)
	{
		if (!(__instance == null) && !(__instance.m_nview == null) && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
		{
			AirMobilitySystem.UpdateGroundedState(__instance);
			AirMobilitySystem.UpdateDashLock(__instance);
		}
	}
}
