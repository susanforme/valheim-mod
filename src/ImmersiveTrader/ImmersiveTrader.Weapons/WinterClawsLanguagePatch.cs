using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class WinterClawsLanguagePatch
{
	private static void Postfix(Localization __instance)
	{
		WinterClaws.AddWords(__instance);
	}
}
