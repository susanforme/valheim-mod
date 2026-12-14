// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(PlayerProfile), "s_bypassCheatChecks", MethodType.Getter)]
internal static class Patch_PlayerProfile_BypassCheatChecks
{
	private static void Postfix(ref bool __result)
	{
		if (AllInOnePlugin.AllowAchievements != null && AllInOnePlugin.AllowAchievements.Value)
		{
			__result = true;
		}
	}
}
