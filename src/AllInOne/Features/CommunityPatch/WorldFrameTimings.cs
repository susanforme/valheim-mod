using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Stopwatch = System.Diagnostics.Stopwatch;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch
{
	// This charge is needed even when all diagnostic hooks are detached.
	[HarmonyPatch]
	internal static class SpawnZoneBudget
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
		private static void AllInOne_StartZone(out FrameTrace.Budgeted __state) => __state = new(Phase.SpawnZone);

		[HarmonyFinalizer, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
		private static void AllInOne_EndZone(FrameTrace.Budgeted __state, Vector2s zoneID, ZoneSystem.SpawnMode mode)
		{
			if (__state.Finish()) FrameTrace.Peak(Phase.SpawnZone, null, zoneID.x, zoneID.y, WorldFrameTimings.Mode(mode));
		}
	}

	[HarmonyPatch]
	internal static class WorldFrameTimings
	{
		internal static bool ItemsPatched { get; private set; }
		internal static bool ProxyPatched { get; private set; }

		private static void Zone(Phase phase, long start, Vector2s zone, ZoneSystem.SpawnMode mode)
		{
			if (FrameTrace.Record(phase, start))
				FrameTrace.Peak(phase, null, zone.x, zone.y, Mode(mode));
		}

		internal static string Mode(ZoneSystem.SpawnMode mode) => mode switch
		{
			ZoneSystem.SpawnMode.Full => nameof(ZoneSystem.SpawnMode.Full),
			ZoneSystem.SpawnMode.Ghost => nameof(ZoneSystem.SpawnMode.Ghost),
			_ => nameof(ZoneSystem.SpawnMode.Client)
		};

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
		private static void AllInOne_StartLocations(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
		private static void AllInOne_EndLocations(long __state, Vector2s zoneID, ZoneSystem.SpawnMode mode) =>
			Zone(Phase.PlaceLocations, __state, zoneID, mode);

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
		private static void AllInOne_StartVegetation(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
		private static void AllInOne_EndVegetation(long __state, Vector2s zoneID, ZoneSystem.SpawnMode mode) =>
			Zone(Phase.PlaceVegetation, __state, zoneID, mode);

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static void AllInOne_StartLocation(out (long, CreationTrace) __state) => __state = (FrameTrace.Begin(), Current);

		[HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static void AllInOne_RestoreTrace((long, CreationTrace) __state) => Current = __state.Item2;

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static void AllInOne_EndLocation((long, CreationTrace) __state, ZoneSystem.ZoneLocation location, Vector3 pos, ZoneSystem.SpawnMode mode)
		{
			var phase = mode == ZoneSystem.SpawnMode.Client ? Phase.SpawnProxyLocation : Phase.SpawnLocation;
			if (!FrameTrace.Record(phase, __state.Item1)) return;
			var zone = ZoneSystem.GetZone(pos);
			FrameTrace.Peak(phase, location?.m_prefabName ?? location?.m_name, zone.x, zone.y, Mode(mode));
		}

		// Keep the authoritative loop separate from the client clone and its
		// activation. The other SetActive calls toggle children on the template.
		[HarmonyTranspiler, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static IEnumerable<CodeInstruction> AllInOne_Items(IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase original)
		{
			var code = new List<CodeInstruction>(instructions);
			System.Func<GameObject, Vector3, Quaternion, GameObject> instantiate = Object.Instantiate<GameObject>;
			ItemsPatched = QueryHooks.Replace(code, instantiate.Method, typeof(WorldFrameTimings), nameof(Instantiate));
			// The reference package lacks SoftReferenceUtility. Keep the original
			// call in place and time it only when the client sequence matches.
			ProxyPatched = false;
			var args = original.GetParameters();
			if (original.IsStatic || args.Length == 0 || args[0].ParameterType != typeof(ZoneSystem.ZoneLocation)) return code;
			int index = code.FindIndex(op => op.operand is MethodInfo { Name: "Instantiate" } method &&
				method.DeclaringType?.FullName == "SoftReferenceableAssets.SoftReferenceUtility");
			if (index < 0 || index + 4 >= code.Count || code[index].labels.Count > 0 ||
				!code[index + 1].IsStloc() || !code[index + 2].IsLdloc() ||
				code[index + 3].opcode != OpCodes.Ldc_I4_1 ||
				!code[index + 4].Calls(typeof(GameObject).GetMethod(nameof(GameObject.SetActive), new[] { typeof(bool) })))
				return code;
			code[index + 4].opcode = OpCodes.Call;
			code[index + 4].operand = QueryHooks.Unique(typeof(WorldFrameTimings), nameof(ActivateProxy));
			var start = generator.DeclareLocal(typeof(CreationTrace));
			code.InsertRange(index + 1, new[] {
				new CodeInstruction(OpCodes.Ldloc, start), new CodeInstruction(OpCodes.Ldarg_1),
				new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(WorldFrameTimings), nameof(EndClone)))
			});
			code.InsertRange(index, new[] {
				new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(WorldFrameTimings), nameof(BeginClone))),
				new CodeInstruction(OpCodes.Stloc, start)
			});
			ProxyPatched = true;
			return code;
		}

		private static CreationTrace BeginClone()
		{
			var previous = Current;
			Current = CreationTrace.Begin();
			return previous;
		}

		private static void EndClone(CreationTrace previous, ZoneSystem.ZoneLocation location)
		{
			var trace = Current;
			Current = previous;
			if (trace.Session == 0) return;
			long end = Stopwatch.GetTimestamp();
			trace.Instantiate = end - trace.Start;
			trace.SetWindow(trace.Start, end);
			if (trace.Finish(Phase.ProxyInstantiate, trace.Instantiate))
			{
				if (location.m_prefab.IsLoaded && location.m_prefab.Asset)
					Inspect(location.m_prefab.Asset, location.m_prefabName ?? location.m_name);
				FrameTrace.Peak(Phase.ProxyInstantiate, location.m_prefabName ?? location.m_name,
					mode: LocationWarmup.Status(location.m_prefab));
			}
		}

		private static void ActivateProxy(GameObject instance, bool active)
		{
			using var timer = FrameTrace.Measure(Phase.ProxyActivate);
			instance.SetActive(active);
		}

		private static GameObject Instantiate(GameObject prefab, Vector3 pos, Quaternion rot)
		{
			long start = FrameTrace.Begin();
			var result = Object.Instantiate(prefab, pos, rot);
			if (FrameTrace.Record(Phase.LocationInstantiate, start) && prefab)
				FrameTrace.Peak(Phase.LocationInstantiate, prefab.name);
			return result;
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "CreateDestroyObjects")]
		private static void AllInOne_StartScene(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.CreateDestroyObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateDestroyObjects")]
		private static void AllInOne_EndScene(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
		private static void AllInOne_StartCreate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.CreateObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
		private static void AllInOne_EndCreate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
		private static void AllInOne_StartRemove(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.RemoveObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
		private static void AllInOne_EndRemove(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPatch(typeof(EffectList), "Create")]
		private static void AllInOne_StartEffect(out long __state) =>
			__state = System.Environment.CurrentManagedThreadId == StreamingDiagnostics.MainThread ? FrameTrace.Begin() : 0;

		[HarmonyPostfix, HarmonyPatch(typeof(EffectList), "Create")]
		private static void AllInOne_EndEffect(long __state, GameObject[] __result)
		{
			if (!FrameTrace.Record(Phase.EffectCreate, __state) || __result == null || __result.Length == 0 ||
				Stopwatch.GetTimestamp() - __state < FrameBudget.Ticks(4)) return;
			if (__result[0]) FrameTrace.Peak(Phase.EffectCreate, __result[0].name);
		}

		[HarmonyPrefix, HarmonyPatch(typeof(HeightmapBuilder), "RequestTerrainSync")]
		private static void AllInOne_StartSync(out long __state) =>
			__state = System.Environment.CurrentManagedThreadId == StreamingDiagnostics.MainThread ? FrameTrace.Begin() : 0;

		[HarmonyPostfix, HarmonyPatch(typeof(HeightmapBuilder), "RequestTerrainSync")]
		private static void AllInOne_EndSync(long __state) => FrameTrace.Record(Phase.TerrainSync, __state);

		private static Phase objectPhase;

		private static void StartList(Phase phase, out (Phase Previous, long Start) state)
		{
			if (!PerformanceMetrics.Enabled) { state = default; return; }
			state = (objectPhase, FrameTrace.Begin());
			objectPhase = phase;
		}

		private static void EndList(Phase phase, List<ZDO> objects, (Phase Previous, long Start) state)
		{
			if (state.Start == 0) return;
			objectPhase = state.Previous;
			if (!PerformanceMetrics.Enabled || objects == null) return;
			FrameTrace.Record(phase, state.Start);
			int pending = 0;
			foreach (var data in objects) if (data != null && !data.Created) pending++;
			FrameTrace.Backlog(phase, pending);
		}

		[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
		private static void AllInOne_BeginNear(out (Phase, long) __state) => StartList(Phase.NearObject, out __state);

		[HarmonyFinalizer, HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
		private static void AllInOne_EndNear(List<ZDO> __0, (Phase, long) __state) => EndList(Phase.CreateObjectsSorted, __0, __state);

		[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "CreateDistantObjects")]
		private static void AllInOne_BeginFar(out (Phase, long) __state) => StartList(Phase.DistantObject, out __state);

		[HarmonyFinalizer, HarmonyPatch(typeof(ZNetScene), "CreateDistantObjects")]
		private static void AllInOne_EndFar(List<ZDO> __0, (Phase, long) __state) => EndList(Phase.CreateDistantObjects, __0, __state);

		internal static bool ObjectPatched { get; private set; }
		internal static CreationTrace Current;

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "CreateObject")]
		private static void AllInOne_BeginObject(out CreationTrace __state)
		{
			__state = Current;
			Current = objectPhase is Phase.NearObject or Phase.DistantObject ? CreationTrace.Begin() : default;
		}

		[HarmonyFinalizer, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateObject")]
		private static void AllInOne_EndObject(CreationTrace __state, ZDO zdo, GameObject __result, System.Exception __exception)
		{
			var trace = Current;
			Current = __state;
			if (__exception != null || zdo == null || !trace.Finish(objectPhase)) return;
			var zone = zdo.GetSector();
			FrameTrace.Peak(objectPhase, __result ? __result.name : null, zone.x, zone.y);
		}

		[HarmonyTranspiler, HarmonyPatch(typeof(ZNetScene), "CreateObject")]
		private static IEnumerable<CodeInstruction> AllInOne_ObjectCalls(IEnumerable<CodeInstruction> instructions)
		{
			var original = new List<CodeInstruction>(instructions);
			var code = original.ConvertAll(op => new CodeInstruction(op));
			var lookup = typeof(ZNetScene).GetMethod("GetPrefab", new[] { typeof(int) });
			System.Func<GameObject, Vector3, Quaternion, GameObject> create = Object.Instantiate<GameObject>;
			ObjectPatched = QueryHooks.Replace(code, lookup, typeof(WorldFrameTimings), nameof(Lookup)) &&
				QueryHooks.Replace(code, create.Method, typeof(WorldFrameTimings), nameof(Clone));
			return ObjectPatched ? code : original;
		}

		private static GameObject Lookup(ZNetScene scene, int id)
		{
			if (Current.Session == 0) return scene.GetPrefab(id);
			Current.Hash = id;
			long start = Stopwatch.GetTimestamp();
			var result = scene.GetPrefab(id);
			Current.Lookup += Stopwatch.GetTimestamp() - start;
			return result;
		}

		private static readonly HashSet<string> inspected = new();
		private static readonly List<MonoBehaviour> scripts = new();
		private static readonly Queue<(GameObject Prefab, string Name)> pending = new();
		private static int session;

		private static void ResetInspections()
		{
			inspected.Clear();
			scripts.Clear();
			pending.Clear();
			session = PerformanceMetrics.Session;
		}

		internal static void Reset()
		{
			ResetInspections();
			Current = default;
			objectPhase = default;
			ItemsPatched = ProxyPatched = ObjectPatched = false;
		}

		// Keep hierarchy walks and log formatting outside the creation budget.
		// Retain only prefab templates, never the scene instances or their ZDOs.
		private static void Inspect(GameObject prefab, string name)
		{
			if (!PerformanceMetrics.Enabled) return;
			if (session != PerformanceMetrics.Session) ResetInspections();
			if (inspected.Count < 24 && inspected.Add(name)) pending.Enqueue((prefab, name));
		}

		internal static void InspectNext()
		{
			if (session != PerformanceMetrics.Session) ResetInspections();
			if (!PerformanceMetrics.Enabled || pending.Count == 0 || FrameBudget.RemainingMs <= 0) return;
			var (prefab, name) = pending.Dequeue();
			if (!prefab) return;
			using var timer = FrameTrace.Measure(Phase.PrefabInspect);
			try
			{
				prefab.GetComponentsInChildren(true, scripts);
				var types = new HashSet<string>();
				foreach (var script in scripts)
					if (script && types.Count < 32) types.Add(script.GetType().FullName);
				AllInOnePlugin.Log.LogDebug(string.Format("Frame {0} prefab {1} has {2} direct children and {3} scripts including inactive children. Up to 32 script types follow {4}", Time.frameCount, name,
					prefab.transform.childCount, scripts.Count, string.Join(", ", types)));
			}
			catch (System.Exception e) { AllInOnePlugin.Log.LogDebug(e.GetType().FullName); }
			finally { scripts.Clear(); }
		}

		private static GameObject Clone(GameObject prefab, Vector3 position, Quaternion rotation)
		{
			if (Current.Session == 0) return Object.Instantiate(prefab, position, rotation);
			long start = Stopwatch.GetTimestamp();
			var result = Object.Instantiate(prefab, position, rotation);
			long end = Stopwatch.GetTimestamp();
			Current.Instantiate += end - start;
			if (Current.Session == PerformanceMetrics.Session)
			{
				Current.SetWindow(start, end);
				string name = StreamingStats.First(objectPhase, Current.Hash) ? prefab.name : null;
				var inspect = StreamingStats.Clone(objectPhase, Current.Hash, name, end - start,
					Current.BeforeAwake, Current.AfterAwake);
				if (inspect != null) Inspect(prefab, inspect);
			}
			return result;
		}
	}

	[HarmonyPatch]
	internal static class SceneAwakeTimings
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> AllInOne_Components()
		{
			foreach (var type in new[] { typeof(ZNetView), typeof(TreeBase), typeof(Piece), typeof(WearNTear), typeof(StaticPhysics) })
				if (QueryHooks.Unique(type, "Awake") is { } method) yield return method;
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First)]
		private static void AllInOne_BeginAwake(out long __state) =>
			__state = WorldFrameTimings.Current.Session == 0 ? 0 : Stopwatch.GetTimestamp();

		[HarmonyPostfix, HarmonyPriority(Priority.Last)]
		private static void AllInOne_EndAwake(Component __instance, long __state)
		{
			if (__state == 0) return;
			long end = Stopwatch.GetTimestamp();
			long ticks = end - __state;
			ref var trace = ref WorldFrameTimings.Current;
			if (trace.FirstAwake == 0 || __state < trace.FirstAwake) trace.FirstAwake = __state;
			trace.LastAwake = end;
			switch (__instance)
			{
				case ZNetView: trace.View += ticks; break;
				case TreeBase: trace.Tree += ticks; break;
				case Piece: trace.Piece += ticks; break;
				case WearNTear: trace.Wear += ticks; break;
				case StaticPhysics: trace.Physics += ticks; break;
			}
		}
	}
}

namespace AllInOne.CommunityPatch.Client
{
	[HarmonyPatch]
	internal static class CloneCallbacks
	{
		[HarmonyPrefix, HarmonyPatch(typeof(RenderGroupSubscriber), "OnEnable")]
		private static void AllInOne_RenderEnable(out FrameTrace.Scope __state) =>
			__state = FrameTrace.Measure(Phase.RenderEnable);

		[HarmonyPostfix, HarmonyPatch(typeof(RenderGroupSubscriber), "OnEnable")]
		private static void AllInOne_RenderEnabled(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPatch(typeof(Location), "Awake")]
		private static void AllInOne_LocationAwake(out FrameTrace.Scope __state) =>
			__state = FrameTrace.Measure(Phase.LocationAwake);

		[HarmonyPostfix, HarmonyPatch(typeof(Location), "Awake")]
		private static void AllInOne_LocationReady(FrameTrace.Scope __state) => __state.Dispose();
	}

	[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
	internal static class CameraTiming
	{
		[HarmonyPriority(Priority.First)]
		private static void Prefix(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.UpdateCamera);

		[HarmonyPriority(Priority.Last)]
		private static void Postfix(FrameTrace.Scope __state) => __state.Dispose();
	}
}
