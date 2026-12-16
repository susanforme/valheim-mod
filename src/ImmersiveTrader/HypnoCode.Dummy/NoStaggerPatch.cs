using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Character), "Stagger")]
internal static class NoStaggerPatch
{
	private static bool Prefix(Character __instance)
	{
		if (!(__instance == null))
		{
			return __instance.GetComponent<TrainingDummyBase>() == null;
		}
		return true;
	}
}
