using HarmonyLib;

namespace HypnoCode.Sea;

internal static class SeaDbPatches
{
	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	internal static class DbAwake
	{
		private static void Postfix(ObjectDB __instance)
		{
			SeaItems.AddToDatabase(__instance);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	internal static class DbCopy
	{
		private static void Postfix(ObjectDB __instance)
		{
			SeaItems.AddToDatabase(__instance);
		}
	}
}
