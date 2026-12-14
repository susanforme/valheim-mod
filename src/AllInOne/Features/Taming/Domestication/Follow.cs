// Adapted from Meldurson, LetMeTameYou 0.1.1.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.Domestication;

[HarmonyPatch(typeof(BaseAI), "Follow")]
internal static class InterceptFollow
{
	private static float ModifyFollowDist(float originalDistance, BaseAI baseAI)
	{
		if (!TameModule.Active || !baseAI.m_character || !baseAI.m_character.IsTamed()) return originalDistance;
		string key = baseAI.name.Replace("(Clone)", "");
		if (TameModule.Rules.TryGetValue(key, out var value))
		{
			return originalDistance * value.size * TameModule.followDistMulti.Value * value.followDistMulti * 0.734f;
		}
		return originalDistance * TameModule.followDistMulti.Value;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = instructions.ToList();
		MethodInfo methodInfo = AccessTools.Method(typeof(InterceptFollow), "ModifyFollowDist");
		if (methodInfo == null)
		{
			return list;
		}
		List<int> list2 = new List<int>();
		for (int i = 0; i < list.Count; i++)
		{
			if (IsDistanceComparison(list[i].opcode))
			{
				list2.Add(i);
			}
		}
		if (list2.Count != 1)
		{
			return list;
		}
		int num = list2[0];
		CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Ldarg_0);
		codeInstruction.MoveLabelsFrom(list[num]);
		codeInstruction.MoveBlocksFrom(list[num]);
		list.Insert(num, codeInstruction);
		list.Insert(num + 1, new CodeInstruction(OpCodes.Call, methodInfo));

		return list;
	}
	private static bool IsDistanceComparison(OpCode opcode)
	{
		return opcode == OpCodes.Blt || opcode == OpCodes.Blt_S || opcode == OpCodes.Blt_Un || opcode == OpCodes.Blt_Un_S || opcode == OpCodes.Bge || opcode == OpCodes.Bge_S || opcode == OpCodes.Bge_Un || opcode == OpCodes.Bge_Un_S;
	}
}
