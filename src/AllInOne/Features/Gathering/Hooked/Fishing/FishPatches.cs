using HarmonyLib;
using UnityEngine;

namespace Hooked.Fishing;

public static class FishPatches
{
	[HarmonyPatch(typeof(Fish), "TestBate")]
	private static class FlexibleBait
	{
		private static void Postfix(Fish __instance, FishingFloat ff, ref bool __result)
		{
			if (!__result && HookedPlugin.flexibleBait.Value != HookedPlugin.Toggle.Off && !BaitTackle.IsNative(__instance, ff.GetBait()) && ff.GetOwner() is Player player && Random.value < BaitTackle.UnlockedChance(__instance, player))
			{
				__result = true;
			}
		}
	}

	[HarmonyPatch(typeof(Fish), "FindFloat")]
	private static class ProximityBite
	{
		private static void Postfix(Fish __instance, ref FishingFloat __result)
		{
			if (__result != null || HookedPlugin.biteProximityBonus.Value <= 0f)
			{
				return;
			}
			foreach (FishingFloat allInstance in FishingFloat.GetAllInstances())
			{
				if (allInstance == null || !allInstance.IsInWater() || allInstance.GetCatch() != null || allInstance.m_range <= 0f)
				{
					continue;
				}
				float num = Vector3.Distance(__instance.transform.position, allInstance.transform.position);
				if (!(num > allInstance.m_range))
				{
					float num2 = 1f - num / allInstance.m_range;
					if (Random.value < HookedPlugin.biteProximityBonus.Value * num2 * num2)
					{
						__result = allInstance;
						break;
					}
				}
			}
		}
	}
}
