using AdventureBackpacks.Assets.Factories;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Items;

internal static class ObjectDBPatches
{
	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	private static class ObjectDBCopyOtherDBPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(ObjectDB __instance)
		{
			BackpackFactory.ApplyUpgraderResources(__instance);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	private static class ObjectDBAwakePatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(ObjectDB __instance)
		{
			BackpackFactory.ApplyUpgraderResources(__instance);
		}
	}
}
