using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

[HarmonyPatch(typeof(EffectArea), "IsPointCloseToNoMonsterArea")]
internal static class DummyCloseToNoMonstersPatch
{
	private static void Postfix(Vector3 p, ref EffectArea __result)
	{
		if (__result != null && DummyAreas.InDummyAi && DummyAreas.NearDummy(p))
		{
			__result = null;
		}
	}
}
