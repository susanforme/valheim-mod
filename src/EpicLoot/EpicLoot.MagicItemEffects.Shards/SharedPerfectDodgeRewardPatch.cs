using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

[HarmonyPatch(typeof(Player), "RPC_HitWhileDodging")]
internal static class SharedPerfectDodgeRewardPatch
{
	[HarmonyPrefix]
	[UsedImplicitly]
	private static void Prefix(Player __instance, out bool __state)
	{
		__state = __instance.m_beenHitWhileDodging;
	}

	[HarmonyPostfix]
	[UsedImplicitly]
	private static void Postfix(Player __instance, bool __state)
	{
		if (!__state && __instance.m_beenHitWhileDodging && !(__instance != Player.m_localPlayer))
		{
			PerfectDodgeGivesHealth.OnPerfectDodge(__instance);
			PerfectDodgeGivesStamina.OnPerfectDodge(__instance);
			PerfectDodgeGivesEitr.OnPerfectDodge(__instance);
			PerfectDodgeGivesSpeed.OnPerfectDodge(__instance);
			PerfectDodge.OnPerfectDodge(__instance);
		}
	}
}
