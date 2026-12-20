using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Aoe), "Setup")]
internal static class HitSource_Aoe_Setup_Patch
{
	[HarmonyPostfix]
	private static void Postfix(Aoe __instance)
	{
		HitSource.MarkIfBonus(__instance);
	}
}
