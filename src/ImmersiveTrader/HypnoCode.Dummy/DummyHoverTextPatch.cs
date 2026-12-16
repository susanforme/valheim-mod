using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Character), "GetHoverText")]
internal static class DummyHoverTextPatch
{
	private static void Postfix(Character __instance, ref string __result)
	{
		TrainingDummyBase trainingDummyBase = ((__instance != null) ? __instance.GetComponent<TrainingDummyBase>() : null);
		if (trainingDummyBase != null)
		{
			__result = trainingDummyBase.GetHoverText();
		}
	}
}
