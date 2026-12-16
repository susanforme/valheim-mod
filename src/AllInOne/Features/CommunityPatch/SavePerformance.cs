using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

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
		return included == null ? ZDOHelper.Clone(source) : CopyFields(source, included);
	}

	internal static Dictionary<ZDOID, BinarySearchDictionary<int, T>> CopyFields<T>(
		Dictionary<ZDOID, BinarySearchDictionary<int, T>> source, HashSet<ZDOID> included)
	{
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

	internal static bool HasParallelWork()
	{
		// A large chunk can still have just one substantial field table.
		// A worker queue cannot split that single dictionary.
		int large = 0;
		if (ZDOExtraData.s_ints.Count >= 1024) ++large;
		if (ZDOExtraData.s_floats.Count >= 1024) ++large;
		if (ZDOExtraData.s_longs.Count >= 1024) ++large;
		if (ZDOExtraData.s_strings.Count >= 1024) ++large;
		if (ZDOExtraData.s_vec3.Count >= 1024) ++large;
		if (ZDOExtraData.s_quats.Count >= 1024) ++large;
		if (ZDOExtraData.s_byteArrays.Count >= 1024) ++large;
		return large >= 2;
	}

	// Called after RegenerateConnectionHashData. The original save thread is
	// blocked until all seven independent dictionaries have finished cloning.
	// Do not read the ThreadStatic filter from a pool thread.
	internal static bool TryBatch()
	{
		var ids = included;
		if (ids == null || ids.Count < 4096 || !Rules.SaveJobs.Active() || !HasParallelWork() || !CpuWork.TryEnter()) return false;
		try
		{
			using var sample = PerformanceMetrics.Measure(WorkKind.Save);
			if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Save, ids.Count);
			CloneBatch(ids);
			return true;
		}
		catch (Exception)
		{
			CpuWork.ReportFailure("ZDOExtraData.PrepareSave");
			return false;
		}
		finally { CpuWork.Leave(); }
	}

	internal static void CloneBatch(HashSet<ZDOID> ids)
	{
		Dictionary<ZDOID, BinarySearchDictionary<int, float>> floats = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, Vector3>> vectors = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, Quaternion>> rotations = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, int>> ints = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, long>> longs = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, string>> strings = null;
		Dictionary<ZDOID, BinarySearchDictionary<int, byte[]>> bytes = null;
		CpuWork.Run(7, index =>
		{
			switch (index)
			{
				case 0: ints = CopyFields(ZDOExtraData.s_ints, ids); break;
				case 1: floats = CopyFields(ZDOExtraData.s_floats, ids); break;
				case 2: longs = CopyFields(ZDOExtraData.s_longs, ids); break;
				case 3: strings = CopyFields(ZDOExtraData.s_strings, ids); break;
				case 4: vectors = CopyFields(ZDOExtraData.s_vec3, ids); break;
				case 5: rotations = CopyFields(ZDOExtraData.s_quats, ids); break;
				case 6: bytes = CopyFields(ZDOExtraData.s_byteArrays, ids); break;
			}
		});
		// Publish on the caller only. A failed worker leaves every field untouched.
		ZDOExtraData.s_saveFloats = floats;
		ZDOExtraData.s_saveVec3s = vectors;
		ZDOExtraData.s_saveQuats = rotations;
		ZDOExtraData.s_saveInts = ints;
		ZDOExtraData.s_saveLongs = longs;
		ZDOExtraData.s_saveStrings = strings;
		ZDOExtraData.s_saveByteArrays = bytes;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
	{
		var code = new List<CodeInstruction>(instructions);
		var changes = new List<(CodeInstruction Op, MethodInfo Copy)>();
		foreach (var op in code)
		{
			if (op.operand is not MethodInfo { IsGenericMethod: true, Name: "Clone" } call ||
				call.DeclaringType != typeof(ZDOHelper) || call.GetGenericArguments().Length != 1) continue;
			var copy = QueryHooks.Unique(typeof(ChunkSnapshot), nameof(Copy)).MakeGenericMethod(call.GetGenericArguments());
			if (call.ReturnType == copy.ReturnType && call.GetParameters().Length == 1 &&
				call.GetParameters()[0].ParameterType == copy.ReturnType) changes.Add((op, copy));
		}
		if (changes.Count != 7) return code;
		foreach (var change in changes) change.Op.operand = change.Copy;

		// Never jump over extra instructions, other fields or the connection copy.
		if (code.Count != 26 || code[0].operand is not MethodInfo { Name: "RegenerateConnectionHashData" } ||
			code[22].operand is not FieldInfo { Name: "s_connectionsHashData" }) return code;
		string[] reads = { "s_floats", "s_vec3", "s_quats", "s_ints", "s_longs", "s_strings", "s_byteArrays" };
		string[] writes = { "s_saveFloats", "s_saveVec3s", "s_saveQuats", "s_saveInts", "s_saveLongs", "s_saveStrings", "s_saveByteArrays" };
		const BindingFlags fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
		for (int i = 0; i < changes.Count; i++)
		{
			int at = 1 + 3 * i;
			if (!code[at].LoadsField(typeof(ZDOExtraData).GetField(reads[i], fields)) ||
				code[at + 1] != changes[i].Op ||
				!code[at + 2].StoresField(typeof(ZDOExtraData).GetField(writes[i], fields))) return code;
		}
		var connections = generator.DefineLabel();
		code[22].labels.Add(connections);
		code.Insert(1, new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(ChunkSnapshot), nameof(TryBatch))));
		code.Insert(2, new CodeInstruction(OpCodes.Brtrue, connections));
		return code;
	}
}
