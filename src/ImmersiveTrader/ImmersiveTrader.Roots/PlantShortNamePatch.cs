using System;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Pickable), "GetHoverName")]
internal static class PlantShortNamePatch
{
	private static void Postfix(ref string __result)
	{
		try
		{
			string text = PlantShortNames.Of(__result);
			if (text != null)
			{
				__result = text;
			}
		}
		catch (Exception)
		{
		}
	}
}
