using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// A component keeps its Transform for its entire lifetime. Only cache the
// reference in a method-local variable. Every position/rotation read is live,
// including after movement, reparenting or a nested AI call.
[HarmonyPatch]
internal static class LocalTransforms
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		foreach (var type in new[] { typeof(Character), typeof(BaseAI), typeof(MonsterAI), typeof(WearNTear) })
		foreach (var method in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance |
			BindingFlags.Public | BindingFlags.NonPublic))
		{
			bool match = type == typeof(Character) ? method.Name is "UpdateWalking" or "UpdateSwimming" or
				"UpdateFlying" or "UpdateLava" or "UpdateGroundContact" or "UpdateGroundTilt" or "UpdateContinousEffects"
				: type == typeof(BaseAI) ? method.Name is "MoveTo" or "MoveAndAvoid" or "RandomMovement" or
					"RandomMovementArroundPoint" or "FindEnemy" or "Flee" or "HaveFriendInRange" or "HaveHurtFriendInRange"
				: type == typeof(MonsterAI) ? method.Name is "UpdateAI" or "UpdateSleep"
				: method.Name is "UpdateWear" or "UpdateBiome" or "SetHealthVisual";
			if (match && method.GetMethodBody() is { InitLocals: true }) yield return method;
		}
	}

	private static Transform Own(Component self, ref Transform cache) => cache ??= self.transform;

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
	{
		var code = new List<CodeInstruction>(instructions);
		var get = typeof(Component).GetProperty(nameof(Component.transform)).GetMethod;
		var read = QueryHooks.Unique(typeof(LocalTransforms), nameof(Own));
		LocalBuilder cache = null;
		for (int i = code.Count - 1; i > 0; i--)
		{
			if (code[i - 1].opcode != OpCodes.Ldarg_0 || !code[i].Calls(get) ||
				code[i].labels.Count != 0 || code[i].blocks.Count != 0) continue;
			cache ??= generator.DeclareLocal(typeof(Transform));
			code[i].opcode = OpCodes.Call;
			code[i].operand = read;
			code.Insert(i, new CodeInstruction(OpCodes.Ldloca, cache));
		}
		return code;
	}
}
