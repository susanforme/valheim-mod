using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// This overload tests colliders in the original ray buffer, then indexes a
// separately sorted list of heights. Preserve that unusual rank mapping.
[HarmonyPatch]
internal static class SolidHeights
{
	private static bool patched, compatible;
	private static MethodBase TargetMethod() => typeof(ZoneSystem).GetMethod("GetSolidHeight",
		BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
		new[] { typeof(Vector3), typeof(float), typeof(float).MakeByRefType(), typeof(Transform) }, null);

	internal static void Reset() => compatible = false;
	internal static void Check()
	{
		compatible = patched && QueryHooks.Exclusive(TargetMethod()) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(Utils), "InsertSortNoAlloc"));
		if (!compatible) QueryHooks.Warn(typeof(ZoneSystem), "GetSolidHeight");
	}

	private static bool SkipSort() => compatible && Rules.SolidHeights.Active();

	private static float Read(List<float> sorted, int rank, ZoneSystem zone, int count)
	{
		if (sorted.Count != 0) return sorted[rank];
		using var sample = PerformanceMetrics.Measure(WorkKind.Solid);
		if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Solid, count, rank == count - 1 ? 1 : 0);
		return Select(zone.rayHits, count, rank, sorted);
	}

	internal static float Select(RaycastHit[] hits, int count, int rank, List<float> work)
	{
		if (count == 1) return hits[0].point.y;
		if (rank == count - 1)
		{
			float max = hits[0].point.y;
			for (int i = 1; i < count; i++)
			{
				float y = hits[i].point.y;
				if (y.CompareTo(max) > 0) max = y;
			}
			// Preserve the exact tie order for signed zeros and NaN payloads.
			if (max != 0f && !float.IsNaN(max)) return max;
		}
		// Ignore rigid bodies and parents in the original game loop only.
		// The ordered heights include every hit, even those rejected there.
		for (int i = 0; i < count; i++)
		{
			float height = hits[i].point.y;
			int place = work.BinarySearch(height);
			work.Insert(place < 0 ? ~place : place, height);
		}
		return work[rank];
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		patched = false;
		var code = new List<CodeInstruction>(instructions);
		var body = original.GetMethodBody();
		if (body?.GetILAsByteArray().Length != 291 || body.LocalVariables.Count == 0 ||
			body.LocalVariables[0].LocalType != typeof(int)) return code;
		int clear = code.FindIndex(op => op.operand is MethodInfo m &&
			m.DeclaringType == typeof(List<float>) && m.Name == "Clear");
		int count = code.FindIndex(op => op.operand is MethodInfo m &&
			m.DeclaringType == typeof(List<RaycastHit>) && m.Name == "get_Count");
		int read = code.FindIndex(op => op.operand is MethodInfo m &&
			m.DeclaringType == typeof(List<float>) && m.Name == "get_Item");
		if (clear < 0 || count <= clear || read <= count || code[read].labels.Count != 0 ||
			code[read].blocks.Count != 0 || code[count + 1].opcode != OpCodes.Ldc_I4_1 ||
			!code.GetRange(clear, count - clear).Exists(op => op.operand is MethodInfo m &&
				m.DeclaringType == typeof(Utils) && m.Name == "InsertSortNoAlloc")) return code;

		// Both casts, the ignore checks, Mathf.Max and the no-hit return remain
		// in vanilla IL. Only bypass insertion sorting and supply its count.
		var slow = generator.DefineLabel();
		var ready = generator.DefineLabel();
		code[clear + 1].labels.Add(slow);
		code[count + 1].labels.Add(ready);
		code[read] = new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SolidHeights), nameof(Read)));
		code.InsertRange(read, new[] { new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldloc_0) });
		code.InsertRange(clear + 1, new[]
		{
			new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SolidHeights), nameof(SkipSort))),
			new CodeInstruction(OpCodes.Brfalse, slow),
			new CodeInstruction(OpCodes.Ldloc_0),
			new CodeInstruction(OpCodes.Br, ready)
		});
		patched = true;
		return code;
	}
}
