using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class RobeLanguage
{
	private static void Postfix(Localization __instance, string language)
	{
		RobeSets.AddWords(__instance, language);
	}
}
