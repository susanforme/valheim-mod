using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Patch the concrete Set wrappers, not the shared generic method. Keep the
// game's SetValue, pooled allocation and outer ZDO revision handling intact.
[HarmonyPatch]
internal static class ZdoWrites
{
	internal static readonly (Type Type, string Getter)[] Values =
	{
		(typeof(int), "GetInt"), (typeof(long), "GetLong"), (typeof(float), "GetFloat"), (typeof(string), "GetString"),
		(typeof(UnityEngine.Vector3), "GetVec3"), (typeof(UnityEngine.Quaternion), "GetQuaternion"), (typeof(byte[]), "GetByteArray")
	};
	private static bool compatible;
	private static volatile bool active;

	internal static void Reset() => active = compatible = false;

	internal static void Check()
	{
		Reset();
		var init = QueryHooks.Unique(typeof(ZDOHelper), "Init");
		var set = QueryHooks.Unique(typeof(ZDOHelper), "InitAndSet");
		if (init?.GetMethodBody()?.GetILAsByteArray().Length != 22 ||
			set?.GetMethodBody()?.GetILAsByteArray().Length != 22)
		{
			QueryHooks.Warn("ZDOHelper.InitAndSet");
			return;
		}
		foreach (var method in Harmony.GetAllPatchedMethods())
		{
			if (method.DeclaringType == typeof(ZDOHelper) && method.Name is "Init" or "InitAndSet" &&
				!QueryHooks.Exclusive(method))
			{
				QueryHooks.Warn("ZDOHelper." + method.Name);
				return;
			}
		}
		compatible = true;
	}

	// Called on the main thread so Set never polls Unity objects or ServerSync.
	internal static void Poll() => active = compatible && Rules.ZdoWrites.Active();

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> Targets()
	{
		foreach (var (type, _) in Values)
		{
			var method = typeof(ZDOExtraData).GetMethod("Set", BindingFlags.Public | BindingFlags.NonPublic |
				BindingFlags.Static, null, new[] { typeof(ZDOID), typeof(int), type }, null);
			if (method != null && method.ReturnType == typeof(bool)) yield return method;
		}
	}

	internal static bool Write<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> table, ZDOID id, int key, T value)
	{
		if (active && table.TryGetValue(id, out var fields)) return fields.SetValue(key, value);
		return ZDOHelper.InitAndSet(table, id, key, value);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
		Rewrite(instructions, original, "InitAndSet", typeof(ZdoWrites), nameof(Write));

	// Read and write wrappers have the same six-instruction layout.
	internal static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions,
		MethodBase original, string helper, Type owner, string name)
	{
		var code = new List<CodeInstruction>(instructions);
		if (original.GetMethodBody()?.GetILAsByteArray().Length != 14 || code.Count != 6 ||
			code[4].operand is not MethodInfo { IsGenericMethod: true } call || call.Name != helper ||
			call.DeclaringType != typeof(ZDOHelper) || call.ReturnType != ((MethodInfo)original).ReturnType) return code;
		var type = original.GetParameters()[2].ParameterType;
		var args = call.GetGenericArguments();
		if (args.Length != 1 || args[0] != type) return code;
		var replacement = QueryHooks.Unique(owner, name).MakeGenericMethod(type);
		if (replacement.ReturnType != call.ReturnType) return code;
		var before = call.GetParameters();
		var after = replacement.GetParameters();
		if (before.Length != after.Length) return code;
		for (int i = 0; i < before.Length; i++)
			if (before[i].ParameterType != after[i].ParameterType) return code;
		code[4].operand = replacement;
		return code;
	}
}
