using HarmonyLib;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(Player), "SetControls")]
public static class AirMobilitySystem_Player_SetControls_Patch
{
	private static void Prefix(Player __instance, ref bool __state)
	{
		__state = __instance != null && __instance.IsOnGround();
	}

	private static void Postfix(Player __instance, bool jump, bool __state)
	{
		if (__instance == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
		{
			return;
		}
		AirMobilityState state = AirMobilitySystem.GetState(__instance);
		if (state != null)
		{
			if (jump && !state.WasJumpHeldLastFrame && !__state && !__instance.IsOnGround())
			{
				AirMobilitySystem.TryUseAirMobility(__instance, jumpPressedThisFrame: true);
			}
			AirMobilitySystem.UpdateJumpHoldState(__instance, jump);
		}
	}
}
