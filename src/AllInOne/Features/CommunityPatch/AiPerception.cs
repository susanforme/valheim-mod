using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Preserve the passive-mob rule, target order and the real hearing/visibility
// calls for every possible match. Only prune after BOTH hard range checks fail.
[HarmonyPatch]
internal static class AiPerception
{
	private static bool patched, compatible;

	private static MethodInfo Sense() => AccessTools.DeclaredMethod(typeof(BaseAI), "CanSenseTarget",
		new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(float),
			typeof(bool), typeof(bool), typeof(Character), typeof(bool), typeof(bool) });

	private static IEnumerable<MethodBase> TargetMethods()
	{
		if (Sense() is { IsStatic: true } method) yield return method;
	}

	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		compatible = patched && QueryHooks.Exclusive(Sense());
		foreach (var method in Helpers())
			compatible &= QueryHooks.Exclusive(method);
		if (!compatible) QueryHooks.Warn(typeof(BaseAI), "CanSenseTarget");
	}

	// Instance CanSenseTarget overloads are callers, never skipped helpers.
	// Their prefixes (including Seasons' frozen-ocean check) still run first.
	internal static IEnumerable<MethodInfo> Helpers()
	{
		foreach (var type in new[] { typeof(BaseAI), typeof(Character), typeof(Player) })
		foreach (var method in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance |
			BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
		{
			if (method.Name is "CanSeeTarget" or "CanHearTarget" or
				"InInterior" or "IsPlayer" or "InDebugFlyMode" or "InGhostMode")
				yield return method;
		}
	}

	// Match Vector3.Distance and the game's strict comparisons (including NaN).
	// Interior hearing can only shorten the original radius. Never memoize a
	// position, line of sight, noise, stealth, hostility or a path across actors.
	internal static bool Outside(Vector3 origin, Vector3 target, float hear, float view)
	{
		float distance = Vector3.Distance(target, origin);
		return distance > hear && distance > view;
	}

	private static bool Skip(Transform me, float hear, float view, Character target) =>
		compatible && Rules.AiPerception.Active() && target && me &&
		Outside(me.position, target.transform.position, hear, view);

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		patched = false;
		var code = new List<CodeInstruction>(instructions);
		if (original.GetMethodBody()?.GetILAsByteArray().Length != 73) return code;
		int hear = code.FindIndex(i => i.operand is MethodInfo m && m.DeclaringType == typeof(BaseAI) &&
			m.IsStatic && m.Name == "CanHearTarget" && m.GetMethodBody()?.GetILAsByteArray().Length == 96);
		int see = code.FindIndex(i => i.operand is MethodInfo m && m.DeclaringType == typeof(BaseAI) &&
			m.IsStatic && m.Name == "CanSeeTarget" && m.GetMethodBody()?.GetILAsByteArray().Length == 240);
		int start = hear - 3;
		if (start < 1 || see != hear + 11 || see + 6 != code.Count || code[start].opcode != OpCodes.Ldarg_0 ||
			code[start + 1].opcode != OpCodes.Ldarg_2 || code[start + 2].opcode != OpCodes.Ldarg_S ||
			code[see - 5].opcode != OpCodes.Ldarg_3 || !Equals(code[start + 2].operand, code[see - 1].operand) ||
			code[code.Count - 2].opcode != OpCodes.Ldc_I4_0 || code[code.Count - 1].opcode != OpCodes.Ret ||
			code.Exists(i => i.blocks.Count != 0)) return code;
		// All branches out of the passive rule must pass the guard. Leave the
		// original helper calls and their arguments untouched for the fallback.
		var no = generator.DefineLabel();
		code[code.Count - 2].labels.Add(no);
		var first = new CodeInstruction(OpCodes.Ldarg_0);
		first.labels.AddRange(code[start].labels);
		code[start].labels.Clear();
		code.InsertRange(start, new[] {
			first, new CodeInstruction(OpCodes.Ldarg_2), new CodeInstruction(OpCodes.Ldarg_3),
			new CodeInstruction(OpCodes.Ldarg_S, code[start + 2].operand),
			new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(AiPerception), nameof(Skip))),
			new CodeInstruction(OpCodes.Brtrue, no)
		});
		patched = true;
		return code;
	}
}
