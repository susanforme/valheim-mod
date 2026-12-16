using HarmonyLib;

namespace AllInOne.Display;

// Include the other UI patches in the 30-second totals. A steady cost of
// several milliseconds can go unnoticed in the individual slow-frame trace.
internal static class InventoryTimings
{
	[HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
	private static class Grid
	{
		[HarmonyPriority(Priority.First + 200)]
		private static void Prefix(out PerformanceMetrics.Scope __state) =>
			__state = PerformanceMetrics.Measure(WorkKind.InventoryGrid);

		[HarmonyPriority(Priority.Last - 200)]
		private static void Postfix(PerformanceMetrics.Scope __state) => __state.Dispose();
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe))]
	private static class Recipe
	{
		[HarmonyPriority(Priority.First + 200)]
		private static void Prefix(out PerformanceMetrics.Scope __state) =>
			__state = PerformanceMetrics.Measure(WorkKind.RecipePanel);

		[HarmonyPriority(Priority.Last - 200)]
		private static void Postfix(PerformanceMetrics.Scope __state) => __state.Dispose();
	}
}
