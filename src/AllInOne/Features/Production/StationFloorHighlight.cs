using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne;

// The hammer paints weak floors red independently of the placement ghost.
// Skip only its hover tint during valid placement, leaving structural support,
// snow, repair mode and other callers of WearNTear.Highlight untouched.
[HarmonyPatch(typeof(Player), "UpdateWearNTearHover")]
internal static class StationFloorHighlight
{
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> AllInOne_FloorHover(IEnumerable<CodeInstruction> instructions)
	{
		var highlight = typeof(WearNTear).GetMethod(nameof(WearNTear.Highlight), System.Type.EmptyTypes);
		bool found = false;
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(highlight))
			{
				found = true;
				instruction.opcode = OpCodes.Call;
				instruction.operand = ((System.Action<WearNTear>)HighlightFloor).Method;
			}
			yield return instruction;
		}
		if (!found) AllInOnePlugin.Log.LogWarning("Hammer hover highlight not found. Keeping vanilla support colors.");
	}

	private static void HighlightFloor(WearNTear wear)
	{
		var player = Player.m_localPlayer;
		if (wear.m_piece && (wear.m_piece.m_usage & Piece.UsageTagFlags.Floor) != 0 &&
			player && player.GetPlacementStatus() == Player.PlacementStatus.Valid &&
			StationGroundPlacement.PlacingStation(player.m_placementGhost)) return;
		wear.Highlight();
	}
}
