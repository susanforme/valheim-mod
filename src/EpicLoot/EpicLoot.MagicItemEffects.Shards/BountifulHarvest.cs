using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BountifulHarvest
{
	[HarmonyPatch(typeof(Pickable), "Interact")]
	private static class Pickable_Interact_Patch
	{
		[UsedImplicitly]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Ldstr, "RPC_Pick"));
			if (codeMatcher.IsValid)
			{
				codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Box, typeof(int)));
			}
			if (codeMatcher.IsInvalid)
			{
				EpicLoot.LogWarningForce("Bountiful Harvest: could not find the pick bonus in Pickable.Interact, so it will not add extra harvest. Another mod may have changed that method.");
				return codeMatcher.Instructions();
			}
			codeMatcher.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldarg_2), new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BountifulHarvest), "AddBonus")));
			return codeMatcher.Instructions();
		}
	}

	private static int AddBonus(int bonus, Pickable pickable, Humanoid character, bool repeat)
	{
		if (repeat || character == null || character != Player.m_localPlayer || pickable.GetPicked() || pickable.m_itemPrefab == null)
		{
			return bonus;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.BountifulHarvest, 0.01f);
		if (totalActiveMagicEffectValue <= 0f || Random.value >= totalActiveMagicEffectValue)
		{
			return bonus;
		}
		return bonus + 1;
	}
}
