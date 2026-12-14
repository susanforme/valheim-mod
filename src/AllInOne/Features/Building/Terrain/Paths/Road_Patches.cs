using HarmonyLib;

namespace AllInOne.TerrainTools;

internal static class Road_Patches
{
	[HarmonyPatch(typeof(Player), "GetRunSpeedFactor")]
	private static class Player_GetRunSpeedFactor_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, ref float __result)
		{
			if (__instance == Player.m_localPlayer)
			{
				__result *= 1f + RoadTravel.Bonus;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "CheckRun")]
	private static class Player_CheckRun_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix(Player __instance)
		{
			inRunCheck = __instance == Player.m_localPlayer;
		}

		private static void Finalizer()
		{
			inRunCheck = false;
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyRunStaminaDrain")]
	private static class SEMan_ModifyRunStaminaDrain_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(ref float drain)
		{
			if (inRunCheck)
			{
				drain *= 1f - RoadTravel.Bonus;
			}
		}
	}

	private static bool inRunCheck;
}
