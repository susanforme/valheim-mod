using HarmonyLib;

namespace AdventureBackpacks.Patches;

public static class ItemStandStandPatches
{
	[HarmonyPatch(typeof(ItemStand), "UpdateAttach")]
	private static class ItemStandUpdateAttachPatch
	{
		private static void Prefix()
		{
			AdventureBackpacks.PushBypassMoveProtection();
		}

		private static void Finalizer()
		{
			AdventureBackpacks.PopBypassMoveProtection();
		}
	}

	[HarmonyPatch(typeof(ItemStand), "UseItem")]
	private static class ItemStandUseItemPatch
	{
		private static void Prefix()
		{
			AdventureBackpacks.PushBypassMoveProtection();
		}

		private static void Finalizer()
		{
			AdventureBackpacks.PopBypassMoveProtection();
		}
	}
}
