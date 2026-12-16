using System;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Localization), "Localize", new Type[] { typeof(string) })]
internal static class RootsNamesPatch
{
	private static void Postfix(ref string __result)
	{
		try
		{
			__result = RootsNames.Translate(__result);
		}
		catch (Exception)
		{
		}
	}
}
