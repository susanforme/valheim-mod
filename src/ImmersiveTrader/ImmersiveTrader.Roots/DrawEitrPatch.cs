using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Player), "UpdateAttackBowDraw")]
internal static class DrawEitrPatch
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo getter = AccessTools.Method(typeof(ItemDrop.ItemData), "GetDrawEitrDrain");
		MethodInfo helper = AccessTools.Method(typeof(DrawEitrPatch), "ReduceDraw");
		foreach (CodeInstruction instruction in instructions)
		{
			yield return instruction;
			if (instruction.Calls(getter))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, helper);
			}
		}
	}

	private static float ReduceDraw(float cost, Player player)
	{
		return cost * FoodRules.Multiplier(RootsModule.Percent(player, "eitr cost"));
	}
}
