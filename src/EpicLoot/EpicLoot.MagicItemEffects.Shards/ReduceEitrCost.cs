using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ReduceEitrCost
{
	[HarmonyPatch(typeof(Player), "UseEitr")]
	private static class Player_UseEitr_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Player __instance, ref float v)
		{
			if (v > 0f)
			{
				v *= GetCostShare(__instance);
			}
		}
	}

	public static float GetCostShare(Character character)
	{
		if (!(character == Player.m_localPlayer))
		{
			return 1f;
		}
		return ModifyAttackCosts.GetEffectPercentage(Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ReduceEitrCost, 0.01f));
	}
}
