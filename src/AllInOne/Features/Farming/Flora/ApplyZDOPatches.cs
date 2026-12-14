// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch(typeof(Plant), nameof(Plant.Grow))]
internal static class ApplyZDOPatches
{
	// Forward the actual tree on the evaluation stack instead of assuming a compiler local index.
	private static void Grow(TreeBase tree, Plant plant)
	{
		tree.Grow();
		if (!Settings.Ready || !plant.m_nview || !plant.m_nview.IsValid() || !plant.m_nview.IsOwner() ||
			!plant.m_nview.GetZDO().GetBool(StaticMembers.PlaceAnywhereHash) ||
			!tree.m_nview || !tree.m_nview.IsValid() || !tree.m_nview.IsOwner() ||
			!tree.TryGetComponent<StaticPhysics>(out var physics)) return;
		physics.m_fall = false;
		tree.m_nview.GetZDO().Set(StaticMembers.PlaceAnywhereHash, true);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var grow = AccessTools.Method(typeof(TreeBase), nameof(TreeBase.Grow));
		var forward = AccessTools.Method(typeof(ApplyZDOPatches), nameof(Grow));
		bool matched = false;
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(grow))
			{
				matched = true;
				instruction.opcode = OpCodes.Ldarg_0;
				instruction.operand = null;
				yield return instruction;
				yield return new CodeInstruction(OpCodes.Call, forward);
			}
			else yield return instruction;
		}
		if (!matched) throw new InvalidOperationException("Plant.Grow no longer calls TreeBase.Grow.");
	}
}
