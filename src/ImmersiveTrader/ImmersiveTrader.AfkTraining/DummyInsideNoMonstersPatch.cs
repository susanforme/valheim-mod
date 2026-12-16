using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

[HarmonyPatch(typeof(EffectArea), "IsPointInsideNoMonsterArea")]
internal static class DummyInsideNoMonstersPatch
{
	private static void Postfix(Vector3 p, ref EffectArea __result)
	{
		if (__result != null && DummyAreas.InDummyAi && DummyAreas.NearDummy(p))
		{
			__result = null;
		}
	}
}
