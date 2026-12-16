using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(InventoryGui), "IsVisible")]
internal static class VisiblePatch
{
	private static void Postfix(ref bool __result)
	{
		if (TrainingWindow.IsOpen)
		{
			__result = true;
		}
	}
}
