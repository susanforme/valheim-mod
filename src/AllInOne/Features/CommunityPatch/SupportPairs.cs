using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(WearNTear), "UpdateSupport")]
internal static class SupportPairs
{
	private static bool patched, compatible;
	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		compatible = patched && QueryHooks.Compatible(typeof(WearNTear), "UpdateSupport") &&
			// The built-in blueprint prefix returns zero for plan pieces.
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(WearNTear), "GetSupport"), "AllInOne.Planning") &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(WearNTear), "FindSupportPoint")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(WearNTear), "GetMaxSupport")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(WearNTear), "GetMaterialProperties"));
		if (!compatible) QueryHooks.Warn(typeof(WearNTear), "UpdateSupport");
	}

	private static bool Enabled() => compatible && Rules.SupportPairs.Active();

	private static float Evaluate(Vector3 center, float current)
	{
		var points = WearNTear.s_tempSupportPoints;
		if (points.Count < 2) return current;
		using var sample = PerformanceMetrics.Measure(WorkKind.Support);
		float result = Best(points, WearNTear.s_tempSupportPointValues, center, current, out int angles);
		if (!PerformanceMetrics.Enabled) return result;
		int pairs = points.Count * (points.Count - 1) / 2;
		PerformanceMetrics.Count(WorkKind.Support, pairs, pairs - angles);
		return result;
	}

	// The maximum over every possible partner bounds this entire row. Keep
	// the game's comparison, arithmetic and pair order, including equal values.
	internal static float Best(List<Vector3> points, List<float> values, Vector3 center, float best, out int angles)
	{
		bool measure = PerformanceMetrics.Enabled;
		angles = 0;
		int n = points.Count;
		float highest = float.NegativeInfinity;
		for (int i = 0; i < n; ++i)
		{
			float v = values[i];
			if (float.IsNaN(v)) { highest = v; break; }
			if (v > highest) highest = v;
		}
		for (int i = 0; i < n - 1; ++i)
		{
			float left = values[i];
			if ((left + highest) * .5f <= best) continue;
			var a = points[i] - center;
			a.y = 0;
			for (int j = i + 1; j < n; ++j)
			{
				float candidate = (left + values[j]) * .5f;
				if (candidate <= best) continue;
				var b = points[j] - center;
				b.y = 0;
				// An acute/right angle can't reach 100 degrees. Leave the
				// actual boundary to Unity, including zero-length vectors.
				if (Vector3.Dot(a, b) >= 0f) continue;
				if (measure) ++angles;
				if (Vector3.Angle(a, b) >= 100f) best = candidate;
			}
		}
		return best;
	}

	// Only change the final pair loop and the second read of the same neighbour
	// within a contact. No support, transform or ownership state survives a call.
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		patched = false;
		var code = new List<CodeInstruction>(instructions);
		// 1.0.32 caches the neighbouring WearNTear alongside each contact.
		// Preserve both the lookup and insertion before the final pair loop.
		var length = original.GetMethodBody()?.GetILAsByteArray().Length;
		if (length is not (1453 or 1459) || length == 1459 &&
			code.FindAll(op => op.operand is FieldInfo { Name: "m_supportWearNTear" }).Count != 2) return code;
		var get = QueryHooks.Unique(typeof(WearNTear), "GetSupport");
		var com = QueryHooks.Unique(typeof(WearNTear), "GetCOM");
		if (get == null || com == null || code.FindAll(op => op.Calls(get)).Count != 3) return code;
		int init = code.FindIndex(op => op.Calls(com)) + 1;
		int second = code.FindLastIndex(op => op.Calls(get));
		int first = code.FindLastIndex(second - 1, op => op.Calls(get));
		int loop = code.FindIndex(second, op => op.operand is FieldInfo { Name: "s_tempSupportPoints" });
		if (init < 1 || init + 4 >= first || first < 1 || second < 2 || loop < 0 || loop + 3 >= code.Count ||
			!code[init].IsStloc() || code[init].operand is not LocalBuilder { LocalIndex: 5, LocalType: var vector } center ||
			vector != typeof(Vector3) || !code[init + 4].IsStloc() ||
			code[init + 4].operand is not LocalBuilder { LocalIndex: 7, LocalType: var scalar } best || scalar != typeof(float) ||
			!code[first + 1].IsStloc() || code[first + 1].operand is not LocalBuilder { LocalIndex: 26 } value ||
			value.LocalType != typeof(float) || code[first - 1].operand is not LocalBuilder { LocalIndex: 23 } owner ||
			!code[first - 1].IsLdloc() || !code[second - 1].IsLdloc() ||
			code[second - 1].operand != owner || code[second - 2].operand is not FieldInfo { Name: "m_supportValue" } ||
			code[loop + 3].opcode != OpCodes.Ble || code[loop + 3].operand is not Label done ||
			!code.Exists(op => op.operand is MethodInfo m && m.Name == "Angle" && m.DeclaringType == typeof(Vector3))) return code;
		int end = code.FindIndex(loop, op => op.labels.Contains(done));
		if (end <= loop || end + 1 >= code.Count || code[end + 1].operand is not FieldInfo { Name: "m_support" } ||
			!code.GetRange(loop, end - loop).Exists(op => op.opcode == OpCodes.Ldc_R4 && op.operand is 100f)) return code;

		var fast = generator.DeclareLocal(typeof(bool));
		var originalLoop = generator.DefineLabel();
		var begin = new CodeInstruction(OpCodes.Ldloc, fast).MoveLabelsFrom(code[loop]);
		code[loop].labels.Add(originalLoop);
		code.InsertRange(loop, new[]
		{
			begin, new CodeInstruction(OpCodes.Brfalse, originalLoop),
			new CodeInstruction(OpCodes.Ldloc, center), new CodeInstruction(OpCodes.Ldloc, best),
			new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SupportPairs), nameof(Evaluate))),
			new CodeInstruction(OpCodes.Stloc, best), new CodeInstruction(OpCodes.Br, done)
		});
		var reread = generator.DefineLabel();
		var add = generator.DefineLabel();
		code[second - 1].labels.Add(reread);
		code[second + 1].labels.Add(add);
		code.InsertRange(second - 1, new[]
		{
			new CodeInstruction(OpCodes.Ldloc, fast), new CodeInstruction(OpCodes.Brfalse, reread),
			new CodeInstruction(OpCodes.Ldloc, value), new CodeInstruction(OpCodes.Br, add)
		});
		code.Insert(init + 1, new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SupportPairs), nameof(Enabled))));
		code.Insert(init + 2, new CodeInstruction(OpCodes.Stloc, fast));
		patched = true;
		return code;
	}
}
