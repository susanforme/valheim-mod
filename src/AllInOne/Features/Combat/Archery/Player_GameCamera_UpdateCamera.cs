using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
public static class Player_GameCamera_UpdateCamera
{
	[HarmonyPriority(0)]
	public static void Prefix(GameCamera __instance)
	{
		using var frameTrace = global::AllInOne.FrameTrace.Measure(global::AllInOne.Phase.ArcheryCamera);
		if (ArcheryModule.ConfigBowZoomEnabled.Value && (ArcheryModule.__ZoomState == ArcheryModule.ZoomState.ZoomingOut || ArcheryModule.__ZoomState == ArcheryModule.ZoomState.ZoomingIn))
		{
			__instance.m_fov = ArcheryModule.__NewZoomFov;
		}
	}
}
