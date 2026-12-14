using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.TerrainTools;

[HarmonyPatch]
internal static class HoeStamina
{
	private static bool Free(Player player)
	{
		if (!Settings.Ready) return false;
		var prefab = player.GetRightItem()?.m_dropPrefab;
		if (!prefab) return false;
		if (prefab.name == "DirtyHoe") return LandscapeSettings.staminaUsage?.Value == false;
		if (TerrainModule.HoeStaminaUsage?.Value != false) return false;
		if (prefab.name == "Hoe") return true;
		if (prefab.name != "Cultivator" || !player.m_buildPieces) return false;
		var piece = player.GetSelectedPiece();
		return piece && piece.name is "cultivate_v2" or "cultivate_v2_square" or "cultivate_v2_path" or "cultivate_v2_path_square";
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.GetBuildStamina))]
	private static void Cost(Player __instance, ref float __result)
	{
		if (Free(__instance)) __result = 0;
	}

	// UpdatePlacement checks raw attack stamina before calculating the actual
	// cost. Even HaveStamina(0) fails at zero. Scope the exemption to those
	// calls so sprinting and jumping with a hoe still use normal stamina.
	internal static bool CanUse(Player player, float required) => Free(player) || player.HaveStamina(required);

	[HarmonyTranspiler, HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacement))]
	private static IEnumerable<CodeInstruction> CheckPlacement(IEnumerable<CodeInstruction> instructions)
	{
		var signature = new[] { typeof(float) };
		var player = typeof(Player).GetMethod(nameof(Player.HaveStamina), signature);
		var character = typeof(Character).GetMethod(nameof(Character.HaveStamina), signature);
		var check = typeof(HoeStamina).GetMethod(nameof(CanUse), BindingFlags.Static | BindingFlags.NonPublic);
		foreach (var code in instructions)
		{
			if (code.Calls(player) || code.Calls(character))
			{
				code.opcode = OpCodes.Call;
				code.operand = check;
			}
			yield return code;
		}
	}
}
