using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Character), "IsStaggering")]
internal static class NotStaggeringPatch
{
	private static void Postfix(Character __instance, ref bool __result)
	{
		if (__result && __instance != null && __instance.GetComponent<TrainingDummyBase>() != null)
		{
			__result = false;
		}
	}
}
