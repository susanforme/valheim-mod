using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// MWL ships empty markers for optional Praetoris traders. Only prune the
// unresolved marker on Jötunn's scene clone, before recursive mock resolution.
[HarmonyPatch(typeof(Jotunn.PrefabExtension), nameof(Jotunn.PrefabExtension.FixReferences), typeof(GameObject), typeof(bool))]
internal static class OptionalPortTrader
{
	[HarmonyPrefix]
	private static void AllInOne_ResolvePortMarker(GameObject __0, bool __1)
	{
		if (!__1 || !__0 || __0.name is not ("MWL_Port1" or "MWL_Port2" or "MWL_Port3" or "MWL_Port4" or "MWL_Port5" or "MWL_Port6")
			|| !__0.scene.IsValid() || Jotunn.Managers.PrefabManager.Cache.GetPrefab<GameObject>("PraetorisBountyNPC")) return;
		const string markerName = "JVLmock_PraetorisBountyNPC";
		var marker = __0.transform.Find(markerName) ?? __0.transform.Find("Blueprint/" + markerName);
		if (marker && marker.childCount == 0 && marker.GetComponents<Component>().Length == 1)
			UnityEngine.Object.DestroyImmediate(marker.gameObject);
	}
}

// Only the two scene creation loops treat a missing prefab as already handled.
// Do not claim the ZDO, mark it Created, or suppress any explicit destruction RPC.
[HarmonyPatch(typeof(ZNetScene))]
internal static class SceneCreation
{
	private static CreationBudget batch;
	private static int? createdFrame;
	internal static bool CreatedThisFrame => createdFrame == Time.frameCount;
	internal static bool InBatch => batch.Active;
	// Divisor runs only after the game has rebuilt the temporary near list.
	internal static bool NearListReady => batch.NearListReady;
	private static bool nearLimit, distantLimit, predictNear, predictDistant;
	private static ScenePacingHint hint;
	private static bool intervalPatched, scanCompatible;
	private static DistantTurn distantTurn;
	private static bool admitDistant, forcedDistant;
	private static readonly PrefabCosts costs = new();
	private static readonly HashSet<int> missing = new();

	// Keep the original null return and ownership handling. Replace only the
	// exact warning sequence, before it allocates a message on every retry.
	[HarmonyTranspiler, HarmonyPatch("CreateObject")]
	private static IEnumerable<CodeInstruction> AllInOne_MissingPrefab(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		int i = code.FindIndex(c => c.opcode == OpCodes.Ldstr && Equals(c.operand, "Missing prefab hash: "));
		if (i < 0 || i + 4 >= code.Count || code[i + 1].opcode != OpCodes.Ldloc_0 ||
			code[i + 2].operand is not MethodInfo { Name: "StringFromHash" } ||
			code[i + 3].operand is not MethodInfo { Name: "Concat" } ||
			code[i + 4].operand is not MethodInfo { Name: "LogWarning", DeclaringType: var owner } ||
			owner != typeof(ZLog)) return code;
		for (int j = i + 1; j <= i + 4; j++)
			if (code[j].labels.Count != 0 || code[j].blocks.Count != 0) return code;
		code[i].opcode = OpCodes.Ldarg_1;
		code[i].operand = null;
		code.RemoveRange(i + 1, 4);
		code.Insert(i + 1, new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SceneCreation), nameof(ReportMissing))));
		return code;
	}

	private static void ReportMissing(ZDO zdo)
	{
		int hash = zdo.GetPrefab();
		if (missing.Add(hash))
			AllInOnePlugin.Log.LogWarning($"Missing prefab hash: {hash} ({hash.StringFromHash()}) ZDO={zdo.m_uid} position={zdo.GetPosition()} (once per scene)");
	}

	internal static void Reset()
	{
		batch = default;
		createdFrame = null;
		missing.Clear();
		SmokeValidation.Reset();
		hint = default;
		scanCompatible = false;
		distantTurn = default;
		admitDistant = forcedDistant = false;
		costs.Reset();
	}

	internal static void Report()
	{
		scanCompatible = QueryHooks.Exclusive(typeof(ZNetScene).GetMethod("GetPrefab", new[] { typeof(int) })) &&
			QueryHooks.Compatible(typeof(ZNetScene), "CreateObjectsSorted");
		if (AllInOnePlugin.Log.DebugEnabled)
			AllInOnePlugin.Log.LogDebug(string.Format("Scene hooks {0}",
				$"Near={nearLimit} Distant={distantLimit} PredictNear={predictNear} PredictDistant={predictDistant} LocationInstantiate={WorldFrameTimings.ItemsPatched} " +
				$"ProxyInstantiate={WorldFrameTimings.ProxyPatched} SectorTracking={SectorChanges.Tracking} " +
				$"SceneQueries={SectorChanges.CanQuery} TraderRooms={SectorChanges.Rooms} AI={AiPerception.Compatible} " +
				$"VertexColors={TerrainMeshJobs.ColorsCompatible} MeshBake={TerrainMeshJobs.BakeCompatible} " +
				$"SceneCatchUp={intervalPatched} CreationTrace={WorldFrameTimings.ObjectPatched}"));
	}

	[HarmonyTranspiler, HarmonyPatch("Update")]
	private static IEnumerable<CodeInstruction> AllInOne_SceneInterval(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		intervalPatched = false;
		var timer = typeof(ZNetScene).GetField("m_createDestroyTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		var pass = QueryHooks.Unique(typeof(ZNetScene), "CreateDestroyObjects");
		int index = code.FindIndex(op => op.opcode == OpCodes.Ldc_R4 && Equals(op.operand, ScenePacingHint.Normal));
		if (index < 1 || index + 1 >= code.Count || timer == null || !code[index - 1].LoadsField(timer) ||
			code[index + 1].opcode.FlowControl != FlowControl.Cond_Branch ||
			pass == null || code.FindAll(op => op.Calls(pass)).Count != 1) return code;
		code[index].opcode = OpCodes.Call;
		code[index].operand = QueryHooks.Unique(typeof(SceneCreation), nameof(Interval));
		intervalPatched = true;
		return code;
	}

	private static float Interval()
	{
		if (!hint.Ready) return ScenePacingHint.Normal;
		if (!ScenePacing.Limited || Rules.Creation <= 0 || !FrameBudget.Adaptive)
		{
			hint = default;
			return ScenePacingHint.Normal;
		}
		float interval = hint.Interval(Time.unscaledDeltaTime * 1000d);
		return interval < ScenePacingHint.Normal && FrameBudget.RemainingMs > 0 ? interval : ScenePacingHint.Normal;
	}

	[HarmonyPrefix, HarmonyPatch("CreateObjects")]
	private static void AllInOne_StartBatch(out CreationBudget __state)
	{
		__state = batch;
		batch = default;
		if (!ScenePacing.Limited || Rules.Creation <= 0)
		{
			costs.Reset();
			distantTurn = default;
			hint = default;
			return;
		}
		batch = new CreationBudget(Rules.Creation, Rules.CreationLimit);
		if (batch.Waiting && FrameBudget.Adaptive && nearLimit && distantLimit)
			batch.PassStart = Stopwatch.GetTimestamp();
	}

	[HarmonyFinalizer, HarmonyPatch("CreateObjects")]
	private static void AllInOne_FinishBatch(CreationBudget __state, Exception __exception)
	{
		long end = batch.Started ? Stopwatch.GetTimestamp() : 0;
		if (batch.Started) FrameBudget.EndShared(Time.frameCount, end);
		if (__exception == null && batch.PassStart > 0)
			hint.Complete(batch.Candidates, batch.Created, end - batch.PassStart);
		else hint = default;
		batch = __state;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch("CreateObject")]
	private static void AllInOne_StartObject(ZDO zdo, out long __state)
	{
		__state = 0;
		if (!batch.Active) return;
		createdFrame = Time.frameCount;
		if (FrameBudget.Adaptive && (predictNear || predictDistant)) __state = Stopwatch.GetTimestamp();
		if (batch.Waiting)
		{
			long start = __state != 0 ? __state : Stopwatch.GetTimestamp();
			bool catchUp = batch.PassStart > 0 && batch.Candidates >= ScenePacingHint.Threshold &&
				hint.Fits(Time.unscaledDeltaTime * 1000d);
			batch.Start(start, FrameBudget.CreationMs(catchUp, Rules.AdaptiveCeiling));
			FrameBudget.Shared.Begin(Time.frameCount, start);
		}
		// Preserve the game's type/distance ordering. Finish the critical run
		// even when expensive, without raising the original count ceiling.
		batch.Protected = zdo != null && Critical(zdo);
	}

	[HarmonyPostfix, HarmonyPatch("CreateObject")]
	private static void AllInOne_TrackCost(ZDO zdo, GameObject __result, long __state)
	{
		if (__state != 0 && zdo != null && __result)
			costs.Observe(zdo.GetPrefab(), Stopwatch.GetTimestamp() - __state);
	}

	private static bool Critical(ZDO zdo) => zdo.Type is ZDO.ObjectType.Prioritized or ZDO.ObjectType.Terrain ||
		zdo.m_tempSortValue <= 16f * 16f;

	private static bool DelayNear(ZDO zdo)
	{
		if (!batch.Started || !FrameBudget.Adaptive || Critical(zdo) || !costs.Delay(zdo.GetPrefab(), false, true, 0, FrameBudget.RemainingMs, false))
			return false;
		if (PerformanceMetrics.Enabled) StreamingStats.Deferred(false);
		return true;
	}

	private static bool DelayDistant(ZDO zdo)
	{
		if (!batch.Active || !FrameBudget.Adaptive) return false;
		bool forced = forcedDistant;
		forcedDistant = false;
		bool delay = costs.Delay(zdo.GetPrefab(), true, batch.Started, Time.unscaledDeltaTime * 1000d,
			FrameBudget.RemainingMs, forced, FrameBudget.Busy || WorldBudget.HouseDue, TerrainRebuilds.RebuiltThisFrame);
		if (PerformanceMetrics.Enabled)
		{
			if (delay) StreamingStats.Deferred(true);
			if (costs.YieldedToTerrain) FrameTrace.DeferDistantForTerrain();
			if (forced) StreamingStats.Forced();
		}
		return delay;
	}

	private static int Limit(int original)
	{
		++batch.Created;
		return batch.Quota(original, false);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch("CreateDistantObjects")]
	private static void AllInOne_DistantStart(List<ZDO> __0, int __1, int __2)
	{
		forcedDistant = admitDistant = distantTurn.Take(batch.Active && distantLimit && __0.Count > 0, __2, __1, batch.Quota(__1, true));
	}

	private static int LimitDistant(int original)
	{
		if (!admitDistant) return batch.Quota(original, true);
		admitDistant = false;
		return original;
	}

	// Lower the quota only after a successful creation, using the game's own
	// loop exits. Returning null from CreateObject would delete valid server ZDOs.
	private static bool ApplyLimit(List<CodeInstruction> code, bool distant, ILGenerator generator)
	{
		ref bool predicted = ref (distant ? ref predictDistant : ref predictNear);
		predicted = false;
		int write = code.FindIndex(op => op.opcode == OpCodes.Stind_I4);
		if (write < 3 || write + 5 >= code.Count || code.FindLastIndex(op => op.opcode == OpCodes.Stind_I4) != write ||
			code[write - 2].opcode != OpCodes.Ldc_I4_1 || code[write - 1].opcode != OpCodes.Add ||
			code[write + 1].opcode != OpCodes.Ldarg_3 || code[write + 2].opcode != OpCodes.Ldind_I4 ||
			code[write + 3].opcode != (distant ? OpCodes.Ldarg_2 : OpCodes.Ldloc_1) ||
			!Compare(code[write + 4], distant) || code[write + 5].opcode.FlowControl != FlowControl.Branch) return false;
		if (distant && (code[0].opcode != OpCodes.Ldarg_3 || code[1].opcode != OpCodes.Ldind_I4 ||
			code[2].opcode != OpCodes.Ldarg_2 || !Compare(code[3], true))) return false;
		// Branch to the original successful-loop exit, inside the same try.
		// Never replace CreateObject or run its invalid-prefab destruction path.
		var create = QueryHooks.Unique(typeof(ZNetScene), "CreateObject");
		int call = create == null ? -1 : code.FindIndex(op => op.Calls(create));
		if (call >= 2 && call < write && code.FindLastIndex(op => op.Calls(create)) == call &&
			code[call - 2].opcode == OpCodes.Ldarg_0 && code[call - 1].IsLdloc() &&
			code.GetRange(call - 2, 3).TrueForAll(op => op.labels.Count == 0 && op.blocks.Count == 0) &&
			(code[write + 5].opcode == OpCodes.Leave || code[write + 5].opcode == OpCodes.Leave_S))
		{
			var exit = generator.DefineLabel();
			code[write + 5].labels.Add(exit);
			code.InsertRange(call - 2, new[] {
				new CodeInstruction(code[call - 1]),
				new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SceneCreation), distant ? nameof(DelayDistant) : nameof(DelayNear))),
				new CodeInstruction(OpCodes.Brtrue, exit)
			});
			predicted = true;
			write += 3;
		}
		var limit = QueryHooks.Unique(typeof(SceneCreation), distant ? nameof(LimitDistant) : nameof(Limit));
		code.Insert(write + 4, new CodeInstruction(OpCodes.Call, limit));
		if (distant) code.Insert(3, new CodeInstruction(OpCodes.Call, limit));
		return true;

		static bool Compare(CodeInstruction op, bool inclusive) =>
			op.labels.Count == 0 && op.blocks.Count == 0 && (inclusive
				? op.opcode == OpCodes.Ble || op.opcode == OpCodes.Ble_S
				: op.opcode == OpCodes.Blt || op.opcode == OpCodes.Blt_S);
	}

	private static bool Created(ZDO data)
	{
		if (data.Created) return true;
		if (!Performance.Preserve.Value || !ZNet.instance || !ZNet.instance.IsServer() || !data.Persistent) return false;
		int prefab = data.GetPrefab();
		return prefab != 0 && !ZNetScene.instance.GetPrefab(prefab);
	}

	private static int Divisor(int candidates)
	{
		batch.NearListReady = true;
		batch.Candidates = candidates;
		return 100;
	}

	private static bool NearCreated(ZDO data, ref NearPrefabScan scan) =>
		scanCompatible && batch.Active ? scan.Skip(data) : Created(data);

	[HarmonyTranspiler, HarmonyPatch("CreateObjectsSorted")]
	private static IEnumerable<CodeInstruction> AllInOne_Near(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		if (original.GetMethodBody()?.InitLocals != true || !QueryHooks.WithCache<NearPrefabScan>(code, generator,
			QueryHooks.Unique(typeof(ZDO), "get_Created"), QueryHooks.Unique(typeof(SceneCreation), nameof(NearCreated)), 1))
			code = new List<CodeInstruction>(Protect(code));
		nearLimit = ApplyLimit(code, false, generator);
		for (int i = 1; i + 1 < code.Count; ++i)
		{
			if (!code[i].LoadsConstant(100) || code[i + 1].opcode != OpCodes.Div ||
				code[i - 1].operand is not System.Reflection.MethodInfo { Name: "get_Count" } ||
				code[i].labels.Count != 0 || code[i].blocks.Count != 0) continue;
			code[i].opcode = OpCodes.Call;
			code[i].operand = QueryHooks.Unique(typeof(SceneCreation), nameof(Divisor));
			code.Insert(i, new CodeInstruction(OpCodes.Dup));
			break;
		}
		return code;
	}

	[HarmonyTranspiler, HarmonyPatch("CreateDistantObjects")]
	private static IEnumerable<CodeInstruction> AllInOne_Distant(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
	{
		var code = new List<CodeInstruction>(Protect(instructions));
		distantLimit = ApplyLimit(code, true, generator);
		return code;
	}

	private static IEnumerable<CodeInstruction> Protect(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(QueryHooks.Unique(typeof(ZDO), "get_Created"), QueryHooks.Unique(typeof(SceneCreation), nameof(Created)));
}

// Preserve unresolved location records separately. The game continues to parse its own
// file format. Associate each immutable snapshot with the game's actual save clone so
// background saving never touches Unity objects or a new world's records.
[HarmonyPatch(typeof(ZoneSystem))]
internal static class LocationRecords
{
	private readonly struct Record(int hash, Vector3 position, bool placed)
	{
		internal void Write(ZPackage package)
		{
			package.Write(hash);
			package.Write(position);
			package.Write(placed);
		}
	}

	private static readonly ConditionalWeakTable<ZoneSystem, List<Record>> Missing = new();
	private static readonly ConditionalWeakTable<List<ZoneSystem.LocationInstance>, Record[]> Snapshots = new();

	[HarmonyPrefix, HarmonyPatch("Load")]
	private static void AllInOne_Begin(ZoneSystem __instance) => Missing.Remove(__instance);

	private static ZoneSystem.ZoneLocation Resolve(ZoneSystem world, int hash, Vector3 position, bool placed)
	{
		var result = world.GetLocation(hash);
		if (result == null && Performance.Preserve.Value)
			Missing.GetOrCreateValue(world).Add(new Record(hash, position, placed));
		return result;
	}

	[HarmonyTranspiler, HarmonyPatch("Load")]
	private static IEnumerable<CodeInstruction> AllInOne_Capture(IEnumerable<CodeInstruction> instructions)
	{
		// Capture the exact Vector3 and bool just read by the vanilla record loop.
		var code = new List<CodeInstruction>(instructions);
		var find = AccessTools.Method(typeof(ZoneSystem), "GetLocation", new[] { typeof(int) });
		for (int i = 8; i < code.Count; ++i)
		{
			if (!code[i].Calls(find) || !code[i - 3].IsStloc() || !code[i - 6].IsStloc() ||
				!code[i - 4].Calls(AccessTools.Method(typeof(ZPackage), "ReadBool")) ||
				!code[i - 7].Calls(AccessTools.Method(typeof(ZPackage), "ReadVector3"))) continue;
			if (code[i - 6].operand is not LocalBuilder { LocalType: var p } pos || p != typeof(Vector3) ||
				code[i - 3].operand is not LocalBuilder { LocalType: var b } flag || b != typeof(bool)) continue;
			var position = new CodeInstruction(OpCodes.Ldloc, pos);
			var placed = new CodeInstruction(OpCodes.Ldloc, flag);
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(LocationRecords), nameof(Resolve));
			code.Insert(i, position.MoveLabelsFrom(code[i]));
			code.Insert(i + 1, placed);
			break;
		}
		return code;
	}

	[HarmonyPostfix, HarmonyPatch("PrepareSave")]
	private static void AllInOne_Snapshot(ZoneSystem __instance)
	{
		var clone = __instance.m_tempLocationsSaveClone;
		if (clone == null || !Missing.TryGetValue(__instance, out var records) || records.Count == 0) return;
		Snapshots.Remove(clone);
		Snapshots.Add(clone, records.ToArray());
	}

	private static void CountAndMissing(ZPackage package, List<ZoneSystem.LocationInstance> clone)
	{
		Snapshots.TryGetValue(clone, out var records);
		package.Write(checked(clone.Count + (records?.Length ?? 0)));
		if (records != null)
			foreach (var record in records) record.Write(package);
	}

	[HarmonyTranspiler, HarmonyPatch("Save")]
	private static IEnumerable<CodeInstruction> AllInOne_Append(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var list = AccessTools.Field(typeof(ZoneSystem), "m_tempLocationsSaveClone");
		var count = AccessTools.PropertyGetter(typeof(List<ZoneSystem.LocationInstance>), "Count");
		var write = AccessTools.Method(typeof(ZPackage), "Write", new[] { typeof(int) });
		for (int i = 2; i < code.Count; i++)
		{
			if (!code[i - 2].LoadsField(list) || !code[i - 1].Calls(count) || !code[i].Calls(write)) continue;
			code[i - 1].opcode = OpCodes.Nop;
			code[i - 1].operand = null;
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(LocationRecords), nameof(CountAndMissing));
			break;
		}
		return code;
	}
}
