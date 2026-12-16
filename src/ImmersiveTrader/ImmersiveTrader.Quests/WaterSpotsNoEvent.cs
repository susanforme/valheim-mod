using HarmonyLib;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(SeaEventServer), "Crowded")]
internal static class WaterSpotsNoEvent
{
	private static void Postfix(Vector3 at, ref bool __result)
	{
		if (!__result)
		{
			SeaDen den = WaterSpotsRoom.Den;
			if (WaterSpots.Taken(at, 600f) || (den != null && WaterSpots.Taken(den.Middle, 600f)))
			{
				ImmersiveTrader.Plugin.Log.LogInfo("Water places: no event at " + at.ToString("0") + ": a quest's place on the sea is within " + 600f.ToString("0") + " m.");
				__result = true;
			}
		}
	}
}
