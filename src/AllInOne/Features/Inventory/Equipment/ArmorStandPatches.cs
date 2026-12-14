using Bags = global::AdventureBackpacks.AdventureBackpacks;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Equipment;

public static class ArmorStandPatches
{
	[HarmonyPatch(typeof(ArmorStand), "UpdateAttach")]
	private static class ArmorStandUpdateAttachPatch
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

	[HarmonyPatch(typeof(ArmorStand), "UseItem")]
	private static class ArmorStandUseItemPatch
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
