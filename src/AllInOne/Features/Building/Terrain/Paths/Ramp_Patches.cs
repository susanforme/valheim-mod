using HarmonyLib;

namespace AllInOne.TerrainTools;

internal static class Ramp_Patches
{
	[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
	private static class ZInput_GetMouseScrollWheel_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(ref float __result)
		{
			if (!RampTool.IsActive && !RoadTool.IsActive && !WallTool.IsActive && !MoatTool.IsActive && !RiverTool.IsActive)
			{
				return true;
			}
			__result = 0f;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static class Player_TryPlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, Piece piece, ref bool __result)
		{
			if (!LandscapeTools.Enabled || __instance != Player.m_localPlayer)
			{
				return true;
			}
			if (RampTool.IsRampPiece(piece))
			{
				__result = Clutter_Patches.TryConsumePlaceClick() && RampTool.OnPlaceClicked(__instance);
				return false;
			}
			if (RoadTool.IsRoadPiece(piece))
			{
				__result = Clutter_Patches.TryConsumePlaceClick() && RoadTool.OnPlaceClicked(__instance);
				return false;
			}
			if (WallTool.IsWallPiece(piece))
			{
				__result = Clutter_Patches.TryConsumePlaceClick() && WallTool.OnPlaceClicked(__instance);
				return false;
			}
			if (MoatTool.IsMoatPiece(piece))
			{
				__result = Clutter_Patches.TryConsumePlaceClick() && MoatTool.OnPlaceClicked(__instance);
				return false;
			}
			if (RiverTool.IsRiverPiece(piece))
			{
				__result = Clutter_Patches.TryConsumePlaceClick() && RiverTool.OnPlaceClicked(__instance);
				return false;
			}
			return true;
		}
	}
}
