using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Projectile), "Setup")]
internal static class HitSource_Projectile_Setup_Patch
{
	[HarmonyPostfix]
	private static void Postfix(Projectile __instance)
	{
		HitSource.MarkIfBonus(__instance);
	}
}
