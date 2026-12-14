using Bags = global::AdventureBackpacks.AdventureBackpacks;
using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Interface;

public class FejdStartupPatches
{
	[HarmonyPatch(typeof(FejdStartup), "Start")]
	[HarmonyAfter(new string[] { "vapok.common.LocalizationManager", "org.bepinex.helpers.LocalizationManager" })]
	[HarmonyBefore(new string[] { "vapok.common.ItemManager", "org.bepinex.helpers.ItemManager" })]
	public static class FejdStartupAwakePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix()
		{
			Bags.Waiter.ValheimIsAwake(awakeFlag: true);
		}
	}
}
