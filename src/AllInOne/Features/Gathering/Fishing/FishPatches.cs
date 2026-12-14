using HarmonyLib;
using UnityEngine;

namespace AllInOne.Angling;

public static class FishPatches
{
	[HarmonyPatch(typeof(Fish), "TestBate")]
	private static class FlexibleBait
	{
		private static void Postfix(Fish __instance, FishingFloat ff, ref bool __result)
		{
			if (Settings.Ready && !__result && FishingModule.flexibleBait.Value != FishingModule.Toggle.Off && !BaitTackle.IsNative(__instance, ff.GetBait()) && ff.GetOwner() is Player player && Random.value < BaitTackle.UnlockedChance(__instance, player))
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
			if (!Settings.Ready || __result != null || FishingModule.biteProximityBonus.Value <= 0f)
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
					if (Random.value < FishingModule.biteProximityBonus.Value * num2 * num2)
					{
						__result = allInstance;
						break;
					}
				}
			}
		}
	}
}
