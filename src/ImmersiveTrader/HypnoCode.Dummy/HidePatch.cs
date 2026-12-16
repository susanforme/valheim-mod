using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(InventoryGui), "Hide")]
internal static class HidePatch
{
	private static void Postfix()
	{
		TrainingWindow.Close();
	}
}
