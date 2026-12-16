using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class BjornStaffLanguagePatch
{
	private static void Postfix(Localization __instance)
	{
		BjornStaff.AddWords(__instance);
	}
}
