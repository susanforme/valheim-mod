using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
internal static class TraderHouseWarmthPatch
{
	private static void Prefix(Player __instance)
	{
		if ((object)__instance == Player.m_localPlayer && __instance.InShelter() && TraderLocationAnchor.PlayerNearIndoorTrader(__instance.transform.position))
		{
			__instance.OnNearFire(__instance.transform.position);
		}
	}
}
