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
		chunks = chunkHook && common && Safe(typeof(ZDOMan), "LoadChunks", 1314) &&
			Safe(typeof(ZDO), "GetPosition", 7) && Safe(typeof(ZDOMan), "InitialAddToSector", 24);
		foreach (var method in Harmony.GetAllPatchedMethods())
			if (method.DeclaringType == typeof(Utils) && method.Name == "AddItemToList" &&
				!QueryHooks.Exclusive(method)) chunks = false;
		files = chunks && Safe(typeof(SaveFileHelper), "CreateZPackageForReading", 29) &&
			Safe(typeof(SaveFileHelper), "OpenFileForReading", 34);
		if (!chunks) QueryHooks.Warn(typeof(ZDOMan), "LoadChunks");
		else if (!files) QueryHooks.Warn(typeof(SaveFileHelper), "OpenFileForReading");
	}

	private static bool Safe(Type type, string name, int length)
	{
		var method = QueryHooks.Unique(type, name);
		return method?.GetMethodBody()?.GetILAsByteArray().Length == length && QueryHooks.Exclusive(method);
	}

	[HarmonyPrefix, HarmonyPatch("LoadChunks")]
	private static void BeginChunks(ZDOMan __instance, out Scope __state)
	{
		__state = current;
		current = chunks && Rules.WorldLoading.Active() ? new Scope(__instance) : null;
	}

	[HarmonyFinalizer, HarmonyPatch("LoadChunks")]
	private static void EndChunks(Scope __state)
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

	[HarmonyTranspiler, HarmonyPatch("LoadChunks")]
	private static IEnumerable<CodeInstruction> ChunkCode(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		chunkHook = false;
		var body = original.GetMethodBody();
		if (body?.GetILAsByteArray().Length != 1314 ||
			body.LocalVariables.Count < 4 || body.LocalVariables[3].LocalType != typeof(List<ZDO>)) return code;
		var enumerate = typeof(List<ZDO>).GetMethod("GetEnumerator", Type.EmptyTypes);
		int first = code.FindIndex(op => op.Calls(enumerate));
		int second = code.FindLastIndex(op => op.Calls(enumerate));
		var add = QueryHooks.Unique(typeof(ZDOMan), "InitialAddToSector");
		if (add == null) return code;
		int insert = code.FindIndex(op => op.Calls(add));
		if (first < 1 || second <= first || code[first - 1].opcode != OpCodes.Ldloc_3 ||
			code[second - 1].opcode != OpCodes.Ldloc_3 || code.FindAll(op => op.Calls(enumerate)).Count != 2 ||
			insert != second + 11 ||
			code[insert - 1].operand is not MethodInfo { Name: "GetSectorIndex" }) return code;
		if (!QueryHooks.Replace(code, QueryHooks.Unique(typeof(SaveFileHelper), "CreateZPackageForReading"),
			typeof(WorldLoading), nameof(Open))) return code;
		code[first].opcode = code[second].opcode = OpCodes.Call;
		code[first].operand = QueryHooks.Unique(typeof(WorldLoading), nameof(Index));
		code[second].operand = QueryHooks.Unique(typeof(WorldLoading), nameof(Register));
		chunkHook = true;
		return code;
	}
}
