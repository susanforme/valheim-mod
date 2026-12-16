using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(Fish), "FindFloat", new Type[] { })]
internal static class SeaShoalBite
{
	internal const float Bite = 0.35f;

	internal const float Reach = 35f;

	private static readonly AccessTools.FieldRef<Fish, float> Chance = AccessTools.FieldRefAccess<Fish, float>("m_baseHookChance");

	private static bool Prefix(Fish __instance, ref FishingFloat __result)
	{
		if (!SeaEventClient.ShoalRuns)
		{
			return true;
		}
		__result = null;
		foreach (FishingFloat allInstance in FishingFloat.GetAllInstances())
		{
			if (allInstance.IsInWater() && !(Vector3.Distance(__instance.transform.position, allInstance.transform.position) > allInstance.m_range) && !(allInstance.GetCatch() != null))
			{
				float num = (SeaEventClient.InShoal(allInstance.transform.position, 35f) ? Mathf.Max(0.35f, Chance(__instance)) : Chance(__instance));
				if (UnityEngine.Random.value < num)
				{
					__result = allInstance;
					break;
				}
			}
		}
		return false;
	}
}
