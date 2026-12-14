using HarmonyLib;

namespace BetterArchery;

[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
public static class Player_GameCamera_UpdateCamera
{
	[HarmonyPriority(0)]
	public static void Prefix(GameCamera __instance)
	{
		if (BetterArchery.ConfigBowZoomEnabled.Value && (BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingOut || BetterArchery.__ZoomState == BetterArchery.ZoomState.ZoomingIn))
		{
			__instance.m_fov = BetterArchery.__NewZoomFov;
		}
	}
}
