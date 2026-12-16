using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Character), "GetHoverName")]
internal static class DummyHoverNamePatch
{
	private static void Postfix(Character __instance, ref string __result)
	{
		if (__instance != null && __instance.GetComponent<TrainingDummyBase>() != null)
		{
			__result = DummySettings.HoverName;
		}
	}
}
