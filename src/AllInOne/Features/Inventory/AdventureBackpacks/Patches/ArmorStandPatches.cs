using HarmonyLib;

namespace AdventureBackpacks.Patches;

public static class ArmorStandPatches
{
	[HarmonyPatch(typeof(ArmorStand), "UpdateAttach")]
	private static class ArmorStandUpdateAttachPatch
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

	[HarmonyPatch(typeof(ArmorStand), "UseItem")]
	private static class ArmorStandUseItemPatch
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
