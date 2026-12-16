using System;
using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class MokraGroundMask
{
	private static bool failed;

	private static void Postfix(Heightmap __instance)
	{
		try
		{
			MokraGroundLook.Mask(__instance);
		}
		catch (Exception ex)
		{
			if (!failed)
			{
				Plugin.Log.LogError("Mokra ground look (mask): " + ex);
			}
			failed = true;
		}
	}
}
