using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Hud), "Update")]
public static class HealthCriticalHud_Hud_Update_Patch
{
	public static void Postfix(Hud __instance)
	{
		HealthCriticalHud.Refresh(__instance);
	}
}
