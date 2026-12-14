using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Use the game's own chunk list and leave its connection table, serialization and
// compression intact. Only change the seven per-object copies for incremental saves.
[HarmonyPatch(typeof(ZDOExtraData), "PrepareSave")]
internal static class ChunkSnapshot
{
	[ThreadStatic] private static HashSet<ZDOID> included;

	[HarmonyPriority(Priority.Last)]
	private static void Prefix(MethodBase __originalMethod, out HashSet<ZDOID> __state)
	{
		__state = included;
		included = null;
		if (!Performance.WorldSave.Active() || ZDOMan.instance == null) return;
		var chunks = ZDOMan.instance.m_saveData?.m_objectsByChunk;
		if (chunks == null || chunks.Count == 0) return;
		var patches = Harmony.GetPatchInfo(__originalMethod);
		if (patches != null)
		{
			foreach (var owner in patches.Owners)
				if (owner != AllInOnePlugin.PluginGuid) return;
		}
		var ids = new HashSet<ZDOID>();
		foreach (var chunk in chunks)
		{
			if (chunk?.Item2 == null) return;
			foreach (var data in chunk.Item2)
			{
				if (data == null) return;
				ids.Add(data.m_uid);
			}
		}
		if (ids.Count > 0) included = ids;
	}

	private static void Finalizer(HashSet<ZDOID> __state) => included = __state;

	private static Dictionary<ZDOID, BinarySearchDictionary<int, T>> Copy<T>(
		Dictionary<ZDOID, BinarySearchDictionary<int, T>> source)
	{
		if (included == null) return ZDOHelper.Clone(source);
		var output = new Dictionary<ZDOID, BinarySearchDictionary<int, T>>(Math.Min(source.Count, included.Count));
		if (included.Count < source.Count)
		{
			foreach (var id in included)
				if (source.TryGetValue(id, out var fields)) output.Add(id, (BinarySearchDictionary<int, T>)fields.Clone());
		}
		else
		{
			foreach (var pair in source)
				if (included.Contains(pair.Key)) output.Add(pair.Key, (BinarySearchDictionary<int, T>)pair.Value.Clone());
		}
		return output;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var changes = new List<(CodeInstruction Op, MethodInfo Copy)>();
		foreach (var op in code)
		{
			if (op.operand is not MethodInfo { IsGenericMethod: true, Name: "Clone" } call ||
				call.DeclaringType != typeof(ZDOHelper) || call.GetGenericArguments().Length != 1) continue;
			var copy = AccessTools.Method(typeof(ChunkSnapshot), nameof(Copy)).MakeGenericMethod(call.GetGenericArguments());
			if (call.ReturnType == copy.ReturnType && call.GetParameters().Length == 1 &&
				call.GetParameters()[0].ParameterType == copy.ReturnType) changes.Add((op, copy));
		}
		if (changes.Count == 7)
			foreach (var change in changes) change.Op.operand = change.Copy;
		return code;
	}
}
