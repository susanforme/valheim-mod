using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Game), "Logout")]
internal static class EnhancementLogoutPatch
{
	[HarmonyPrefix]
	private static void Prefix()
	{
		EnhancementStatusSession.Logout();
	}
}
