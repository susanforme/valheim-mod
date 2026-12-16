using HarmonyLib;

namespace HypnoCode.ItIsle;

internal static class LevBridgePatches
{
	[HarmonyPatch(typeof(Door), "Awake")]
	internal static class Wake
	{
		private static void Postfix(Door __instance)
		{
			if (Utils.GetPrefabName(__instance.gameObject) == "piece_drawbridge_log" && __instance.GetComponent<LevBridge>() == null)
			{
				__instance.gameObject.AddComponent<LevBridge>();
			}
		}
	}

	[HarmonyPatch(typeof(Door), "Interact")]
	internal static class NoHand
	{
		private static bool Prefix(Door __instance, ref bool __result)
		{
			if (!LevBridge.Barred(__instance))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Door), "UseItem")]
	internal static class NoKey
	{
		private static bool Prefix(Door __instance, ref bool __result)
		{
			if (!LevBridge.Barred(__instance))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Door), "GetHoverText")]
	internal static class NoText
	{
		private static bool Prefix(Door __instance, ref string __result)
		{
			if (!LevBridge.Barred(__instance))
			{
				return true;
			}
			__result = "";
			return false;
		}
	}
}
