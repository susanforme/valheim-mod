using HarmonyLib;

namespace HypnoCode.Sea;

internal static class SeaFinalePatches
{
	[HarmonyPatch(typeof(Container), "Interact")]
	internal static class ChestShut
	{
		private static bool Prefix(Container __instance, Humanoid character, bool hold, ref bool __result)
		{
			if (hold || !SeaFinale.IsReward(__instance))
			{
				return true;
			}
			if (SeaFinale.Guards(__instance.transform.position) <= 0)
			{
				return true;
			}
			if (character != null)
			{
				character.Message(MessageHud.MessageType.Center, "The chest will not open while anything still lives on this island.");
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "GetHoverText")]
	internal static class ChestShutHover
	{
		private static void Postfix(Container __instance, ref string __result)
		{
			if (SeaFinale.IsReward(__instance) && SeaFinale.Guards(__instance.transform.position) > 0)
			{
				__result = "Island treasure\n<color=#ff8a70>(shut: something still lives on this island)</color>";
			}
		}
	}
}
