using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using HarmonyLib;
using Sectors = System.Collections.Generic.Dictionary<uint, System.Collections.Generic.List<ZDO>>;

namespace AllInOne.CommunityPatch;

// Keep ZPackage decoding, ID allocation, duplicate handling, dirty flags and
// connections on the original thread. Read only positions after filtering.
[HarmonyPatch(typeof(ZDOMan))]
internal static class WorldLoading
{
	private sealed class Scope(ZDOMan manager)
	{
		internal readonly ZDOMan Manager = manager;
		internal byte[] First, Second;
		internal Task<Sectors> Work;
		internal List<ZDO> Source;

		internal Sectors Finish()
		{
			if (Work == null) return null;
			try { return Work.GetAwaiter().GetResult(); }
			catch (Exception)
			{
				CpuWork.ReportFailure("ZDOMan.LoadChunks");
				return null;
			}
			finally
			{
				Work = null;
				CpuWork.Leave();
			}
		}
	}

	[ThreadStatic] private static Scope current;
	private static bool chunkHook, chunks, files;
	private static readonly List<ZDO> Empty = new();

	internal static void Reset()
	{
		chunks = files = false;
		current?.Finish();
		current = null;
	}

	internal static void Check()
	{
		Reset();
		if (CpuWork.Limit < 2) return;
		bool common = Safe(typeof(ZoneSystem), "GetSectorIndex", 54) &&
			QueryHooks.Exclusive(typeof(ZoneSystem).GetMethod("SectorToIndex", new[] { typeof(int), typeof(int) })) &&
			QueryHooks.Exclusive(typeof(Utils).GetMethod("FloorToInt", new[] { typeof(float) }));
		chunks = chunkHook && common && QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZDOMan), "LoadChunks")) &&
			Safe(typeof(ZDO), "GetPosition", 7) && Safe(typeof(ZDOMan), "InitialAddToSector", 24);
		foreach (var method in Harmony.GetAllPatchedMethods())
			if (method.DeclaringType == typeof(Utils) && method.Name == "AddItemToList" &&
				!QueryHooks.Exclusive(method)) chunks = false;
		files = chunks && Safe(typeof(SaveFileHelper), "CreateZPackageForReading", 29) &&
			Safe(typeof(SaveFileHelper), "OpenFileForReading", 34);
		if (!chunks) QueryHooks.Warn(typeof(ZDOMan), "LoadChunks");
		else if (!files) QueryHooks.Warn(typeof(SaveFileHelper), "OpenFileForReading");
		else AllInOnePlugin.Log.LogInfo("ZDOMan.LoadChunks verified for sector indexing and local read-ahead.");
	}

	private static bool Safe(Type type, string name, int length)
	{
		var method = QueryHooks.Unique(type, name);
		return method?.GetMethodBody()?.GetILAsByteArray().Length == length && QueryHooks.Exclusive(method);
	}

	[HarmonyPrefix, HarmonyPatch("LoadChunks")]
	private static void AllInOne_BeginChunks(ZDOMan __instance, out Scope __state)
	{
		__state = current;
		current = chunks && Rules.WorldLoading.Active() ? new Scope(__instance) : null;
	}

	[HarmonyFinalizer, HarmonyPatch("LoadChunks")]
	private static void AllInOne_EndChunks(Scope __state)
	{
		current?.Finish();
		current = __state;
	}

	private static SaveFileHelper.SaveReader Open(string path, FileHelpers.FileSource source)
	{
		var original = SaveFileHelper.CreateZPackageForReading(path, source);
		var scope = current;
		if (scope == null || !files || source != FileHelpers.FileSource.Local) return original;
		try
		{
			var stream = original.m_reader.BaseStream;
			if (stream is not BufferedStream || !stream.CanSeek || stream.Length < 2 * ChunkReadAhead.Block) return original;
			scope.First ??= new byte[ChunkReadAhead.Block];
			scope.Second ??= new byte[ChunkReadAhead.Block];
			var ahead = new ChunkReadAhead(original.m_reader, scope.First, scope.Second);
			var reader = new BinaryReader(new BufferedStream(ahead, 65536));
			var wrapped = new SaveFileHelper.SaveReader(reader, original.Pkg);
			wrapped.Pkg.SetReader(reader);
			return wrapped;
		}
		catch (Exception)
		{
			files = false;
			CpuWork.ReportFailure("SaveFileHelper.OpenFileForReading");
			return original;
		}
	}

	// SaveChunks emits consecutive objects from a sector. Copy whole runs into
	// private lists, preserving order even if a sector occurs in several chunks.
	private static Sectors Calculate(List<ZDO> records)
	{
		var result = new Sectors();
		int start = 0;
		uint sector = ZoneSystem.GetSectorIndex(records[0].m_position).Sector;
		for (int i = 1; i <= records.Count; ++i)
		{
			uint next = i == records.Count ? uint.MaxValue : ZoneSystem.GetSectorIndex(records[i].m_position).Sector;
			if (next == sector) continue;
			if (result.TryGetValue(sector, out var list))
			{
				for (int j = start; j < i; ++j) list.Add(records[j]);
			}
			else result.Add(sector, records.GetRange(start, i - start));
			sector = next;
			start = i;
		}
		return result;
	}

	// Do not schedule the batch path for sparse or shuffled input.
	private static bool Grouped(List<ZDO> records)
	{
		int matches = 0;
		for (int i = 0; i < 64; ++i)
		{
			int at = i * (records.Count / 64);
			if (ZoneSystem.GetSectorIndex(records[at].m_position) ==
				ZoneSystem.GetSectorIndex(records[at + 1].m_position)) matches++;
		}
		return matches >= 48;
	}

	private static List<ZDO>.Enumerator Index(List<ZDO> records)
	{
		var scope = current;
		if (scope != null && records.Count >= 32768 && Grouped(records) && CpuWork.TryEnter())
		{
			try
			{
				scope.Source = records;
				scope.Work = Task.Run(() => Calculate(records));
			}
			catch (Exception)
			{
				CpuWork.Leave();
				CpuWork.ReportFailure("ZDOMan.LoadChunks");
			}
		}
		return records.GetEnumerator();
	}

	private static List<ZDO>.Enumerator Register(List<ZDO> records)
	{
		var scope = current;
		var groups = scope?.Finish();
		if (groups == null || scope.Source != records) return records.GetEnumerator();
		var sectors = scope.Manager.m_objectsBySector;
		int count = 0;
		foreach (var pair in groups)
		{
			if (pair.Key >= sectors.Length || sectors[pair.Key] != null) return records.GetEnumerator();
			count += pair.Value.Count;
		}
		if (count != records.Count) return records.GetEnumerator();

		// InitialAddToSector only initializes and appends to these lists. Commit
		// after validating every destination, then invalidate the same query caches.
		foreach (var pair in groups) sectors[pair.Key] = pair.Value;
		System.Threading.Interlocked.Add(ref SectorChanges.Version, count);
		return Empty.GetEnumerator();
	}

	// Both builds enumerate the same list twice. Compiler-generated local
	// numbers and logging elsewhere in LoadChunks differ between platforms.
	// Do not skip a loop whose body, branch targets or input have changed.
	private static bool RegistrationLoop(List<CodeInstruction> code, int start, bool sectors)
	{
		if (start < 1 || start + 20 >= code.Count) return false;
		CodeInstruction At(int offset) => code[start + offset];
		bool Jump(int offset, OpCode shortOp, OpCode longOp, int target) =>
			(At(offset).opcode == shortOp || At(offset).opcode == longOp) &&
			At(offset).operand is Label label && At(target).labels.Contains(label);
		bool Address(int i) => (At(i).opcode == OpCodes.Ldloca_S || At(i).opcode == OpCodes.Ldloca) &&
			Equals(At(i).operand, At(1).operand);
		bool Item(int i) => At(i).IsLdloc() && Equals(At(i).operand, At(5).operand);
		var iterator = typeof(List<ZDO>.Enumerator);
		if (!At(1).IsStloc() || !Jump(2, OpCodes.Br_S, OpCodes.Br, 12) || !Address(3) ||
			!At(4).Calls(iterator.GetProperty("Current").GetGetMethod()) || !At(5).IsStloc() ||
			At(6).opcode != OpCodes.Ldarg_0 || !Address(12) || !At(13).Calls(iterator.GetMethod("MoveNext")) ||
			!Jump(14, OpCodes.Brtrue_S, OpCodes.Brtrue, 3) || !Jump(15, OpCodes.Leave_S, OpCodes.Leave, 20) ||
			!Address(16) || At(17).opcode != OpCodes.Constrained || !Equals(At(17).operand, iterator) ||
			!At(18).Calls(typeof(IDisposable).GetMethod("Dispose")) || At(19).opcode != OpCodes.Endfinally) return false;

		if (sectors)
			return Item(7) && Item(8) &&
				QueryHooks.Unique(typeof(ZDO), "GetPosition") is { } position && At(9).Calls(position) &&
				QueryHooks.Unique(typeof(ZoneSystem), "GetSectorIndex") is { } sector && At(10).Calls(sector) &&
				QueryHooks.Unique(typeof(ZDOMan), "InitialAddToSector") is { } add && At(11).Calls(add);

		// WorldLoad's duplicate-key guard may have run before this transpiler.
		return At(7).opcode == OpCodes.Ldfld && At(7).operand is FieldInfo { Name: "m_objectsByID" } dictionary &&
			dictionary.DeclaringType == typeof(ZDOMan) && Item(8) && At(9).opcode == OpCodes.Ldfld &&
			At(9).operand is FieldInfo { Name: "m_uid" } uid && uid.DeclaringType == typeof(ZDO) && Item(10) &&
			(At(11).Calls(typeof(Dictionary<ZDOID, ZDO>).GetMethod("Add")) ||
			 At(11).Calls(QueryHooks.Unique(typeof(WorldLoad), "Insert")));
	}

	private static bool TimingOnly(List<CodeInstruction> code, int start, int end)
	{
		// The background index reads positions until the second enumeration.
		// A write or an unfamiliar call between loops could invalidate that index.
		for (int i = start; i < end; i++)
		{
			var op = code[i];
			if (op.opcode == OpCodes.Nop || op.opcode == OpCodes.Ldstr) continue;
			if (op.operand is LocalVariableInfo local &&
				(local.LocalType == typeof(long) || local.LocalType == typeof(System.Diagnostics.Stopwatch)) &&
				(op.IsLdloc() || op.IsStloc() || op.opcode == OpCodes.Ldloca_S || op.opcode == OpCodes.Ldloca)) continue;
			if (op.operand is not MethodInfo call || !op.Calls(call)) return false;
			if (call.DeclaringType == typeof(System.Diagnostics.Stopwatch) && call.Name is "Restart" or "get_ElapsedMilliseconds" ||
				call.DeclaringType == typeof(long) && call.Name == "ToString" ||
				call.DeclaringType == typeof(string) && call.Name == "Concat" ||
				call.DeclaringType == typeof(ZLog) && call.Name == "Log") continue;
			return false;
		}
		return true;
	}

	[HarmonyTranspiler, HarmonyPatch("LoadChunks")]
	private static IEnumerable<CodeInstruction> AllInOne_ChunkCode(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		chunkHook = false;
		var body = original.GetMethodBody();
		if (body == null || body.LocalVariables.Count < 4 || body.LocalVariables[3].LocalType != typeof(List<ZDO>)) return code;
		var enumerate = typeof(List<ZDO>).GetMethod("GetEnumerator", Type.EmptyTypes);
		int first = code.FindIndex(op => op.Calls(enumerate));
		int second = code.FindLastIndex(op => op.Calls(enumerate));
		if (first < 1 || second < first + 21 || code[first - 1].opcode != OpCodes.Ldloc_3 ||
			code[second - 1].opcode != OpCodes.Ldloc_3 || code.FindAll(op => op.Calls(enumerate)).Count != 2 ||
			!RegistrationLoop(code, first, false) || !RegistrationLoop(code, second, true) ||
			!TimingOnly(code, first + 20, second - 1)) return code;
		if (!QueryHooks.Replace(code, QueryHooks.Unique(typeof(SaveFileHelper), "CreateZPackageForReading"),
			typeof(WorldLoading), nameof(Open))) return code;
		code[first].opcode = code[second].opcode = OpCodes.Call;
		code[first].operand = QueryHooks.Unique(typeof(WorldLoading), nameof(Index));
		code[second].operand = QueryHooks.Unique(typeof(WorldLoading), nameof(Register));
		chunkHook = true;
		return code;
	}
}
