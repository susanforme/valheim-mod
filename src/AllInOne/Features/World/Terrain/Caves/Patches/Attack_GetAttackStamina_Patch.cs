using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
internal static class Attack_GetAttackStamina_Patch
{
	private static void Postfix(Attack __instance, ref float __result)
	{
		if (!(__result <= 0f) && CaveSettings.DiggingEnabled && !(__instance.m_character == null) && !(Player.m_localPlayer != __instance.m_character) && DigSettings.IsDigTool(__instance.m_weapon) && MeleeAim.WillDig(Player.m_localPlayer, __instance.m_weapon))
		{
			__result *= DigSettings.CostFor(ToolLimits.Swing(__instance.m_weapon));
		}
	}
}
