using AllInOne.InventoryFeatures.Recipes;
using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Interface;

internal static class HudPatches
{
	[HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	private static class HudSetupPieceInfoPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix()
		{
			CraftingContext.Enter();
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer()
		{
			CraftingContext.Exit();
		}
	}
}
