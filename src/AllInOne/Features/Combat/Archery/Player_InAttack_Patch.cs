using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Player), "InAttack")]
public static class Player_InAttack_Patch
{
	private static void Postfix(Player __instance, ref bool __result)
	{
		if (__result && CrouchBowDrawOverlay.IsActiveFor(__instance) && __instance.IsDrawingBow())
		{
			__result = false;
		}
	}
}
