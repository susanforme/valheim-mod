using Bags = global::AdventureBackpacks.AdventureBackpacks;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Equipment;

public static class ItemStandStandPatches
{
	[HarmonyPatch(typeof(ItemStand), "UpdateAttach")]
	private static class ItemStandUpdateAttachPatch
	{
		private static void Prefix()
		{
			Bags.PushBypassMoveProtection();
		}

		private static void Finalizer()
		{
			Bags.PopBypassMoveProtection();
		}
	}

	[HarmonyPatch(typeof(ItemStand), "UseItem")]
	private static class ItemStandUseItemPatch
	{
		private static void Prefix()
		{
			Bags.PushBypassMoveProtection();
		}

		private static void Finalizer()
		{
			Bags.PopBypassMoveProtection();
		}
	}
}
