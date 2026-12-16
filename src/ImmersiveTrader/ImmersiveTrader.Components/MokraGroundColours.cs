using System;
using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "RebuildRenderMesh")]
internal static class MokraGroundColours
{
	private static bool failed;

	// Paint the finished mesh once the seasonal palette has been applied.
	[HarmonyAfter("shudnal.Seasons")]
	private static void Postfix(Heightmap __instance)
	{
		try
		{
			MokraGroundLook.Colour(__instance, fresh: true);
		}
		catch (Exception ex)
		{
			if (!failed)
			{
				Plugin.Log.LogError("Mokra ground look (colour): " + ex);
			}
			failed = true;
		}
	}
}
