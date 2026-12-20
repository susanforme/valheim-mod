using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class DodgeBuff
{
	[HarmonyPatch(typeof(Player), "RPC_HitWhileDodging")]
	private static class DodgeBuff_RPC__HitWhileDodging_Patch
	{
		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer) && Player.m_localPlayer.GetSEMan().GetStatusEffect("DodgeBuffStatusEffect".GetStableHashCode()) == null && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.DodgeBuff))
			{
				Player.m_localPlayer.GetSEMan().AddStatusEffect("DodgeBuffStatusEffect".GetStableHashCode(), resetTime: false, 0, 0f, -1);
			}
		}
	}
}
