using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch]
internal static class SE_Rested_Patch
{
	[HarmonyPatch(typeof(SE_Rested), "UpdateTTL")]
	[HarmonyPostfix]
	private static void UpdateTTLPostfix(SE_Rested __instance)
	{
		if (__instance.m_character is Player player && !(player != Player.m_localPlayer))
		{
			int comfortLevel = player.GetComfortLevel();
			if ((object)__instance != GainMaxCarryWeightFromRested.RestedEffect)
			{
				GainMaxCarryWeightFromRested.RestedEffect = __instance;
				GainMaxCarryWeightFromRested.RestedComfort = comfortLevel;
			}
			else if (comfortLevel > GainMaxCarryWeightFromRested.RestedComfort)
			{
				GainMaxCarryWeightFromRested.RestedComfort = comfortLevel;
			}
		}
	}

	[HarmonyPatch(typeof(StatusEffect), "Stop")]
	[HarmonyPrefix]
	private static void StopPrefix(StatusEffect __instance)
	{
		ClearIfTracked(__instance);
	}

	[HarmonyPatch(typeof(StatusEffect), "OnDestroy")]
	[HarmonyPrefix]
	private static void OnDestroyPrefix(StatusEffect __instance)
	{
		ClearIfTracked(__instance);
	}

	private static void ClearIfTracked(StatusEffect effect)
	{
		if ((object)effect == GainMaxCarryWeightFromRested.RestedEffect)
		{
			GainMaxCarryWeightFromRested.RestedEffect = null;
			GainMaxCarryWeightFromRested.RestedComfort = 0;
		}
	}
}
