using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Player), "TakeInput")]
internal static class TakeInputPatch
{
	private static void Postfix(ref bool __result)
	{
		if (TrainingWindow.IsOpen)
		{
			__result = false;
		}
	}
}
