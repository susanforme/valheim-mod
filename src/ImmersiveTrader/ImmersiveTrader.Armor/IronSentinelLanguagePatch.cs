using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class IronSentinelLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		IronSentinel.AddWords(__instance, language);
	}
}
