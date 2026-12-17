using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Stopwatch = System.Diagnostics.Stopwatch;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch
{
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

		private static string Mode(ZoneSystem.SpawnMode mode) => mode switch
		{
			ZoneSystem.SpawnMode.Full => nameof(ZoneSystem.SpawnMode.Full),
			ZoneSystem.SpawnMode.Ghost => nameof(ZoneSystem.SpawnMode.Ghost),
			_ => nameof(ZoneSystem.SpawnMode.Client)
		};

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
		private static void StartZone(out FrameTrace.Budgeted __state) => __state = new(Phase.SpawnZone);

		[HarmonyFinalizer, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
		private static void EndZone(FrameTrace.Budgeted __state, Vector2s zoneID, ZoneSystem.SpawnMode mode)
		{
			if (__state.Finish()) FrameTrace.Peak(Phase.SpawnZone, null, zoneID.x, zoneID.y, Mode(mode));
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
		private static void StartLocations(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
		private static void EndLocations(long __state, Vector2s zoneID, ZoneSystem.SpawnMode mode) =>
			Zone(Phase.PlaceLocations, __state, zoneID, mode);

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
		private static void StartVegetation(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
		private static void EndVegetation(long __state, Vector2s zoneID, ZoneSystem.SpawnMode mode) =>
			Zone(Phase.PlaceVegetation, __state, zoneID, mode);

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static void StartLocation(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static void EndLocation(long __state, ZoneSystem.ZoneLocation location, Vector3 pos, ZoneSystem.SpawnMode mode)
		{
			var phase = mode == ZoneSystem.SpawnMode.Client ? Phase.SpawnProxyLocation : Phase.SpawnLocation;
			if (!FrameTrace.Record(phase, __state)) return;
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
			var start = generator.DeclareLocal(typeof(long));
			code.InsertRange(index + 1, new[] {
				new CodeInstruction(OpCodes.Ldloc, start), new CodeInstruction(OpCodes.Ldarg_1),
				new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(WorldFrameTimings), nameof(EndClone)))
			});
			code.InsertRange(index, new[] {
				new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(FrameTrace), nameof(FrameTrace.Begin))),
				new CodeInstruction(OpCodes.Stloc, start)
			});
			ProxyPatched = true;
			return code;
		}

		private static void EndClone(long start, ZoneSystem.ZoneLocation location)
		{
			if (FrameTrace.Record(Phase.ProxyInstantiate, start))
				FrameTrace.Peak(Phase.ProxyInstantiate, location.m_prefabName ?? location.m_name,
					mode: LocationWarmup.Held(location.m_prefab) ? "leased" : "unleased");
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
		private static void StartScene(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.CreateDestroyObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateDestroyObjects")]
		private static void EndScene(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
		private static void StartCreate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.CreateObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
		private static void EndCreate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
		private static void StartRemove(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.RemoveObjects);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
		private static void EndRemove(FrameTrace.Scope __state) => __state.Dispose();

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
		private static void BeginNear(out (Phase, long) __state) => StartList(Phase.NearObject, out __state);

		[HarmonyFinalizer, HarmonyPatch(typeof(ZNetScene), "CreateObjectsSorted")]
		private static void EndNear(List<ZDO> __0, (Phase, long) __state) => EndList(Phase.CreateObjectsSorted, __0, __state);

		[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "CreateDistantObjects")]
		private static void BeginFar(out (Phase, long) __state) => StartList(Phase.DistantObject, out __state);

		[HarmonyFinalizer, HarmonyPatch(typeof(ZNetScene), "CreateDistantObjects")]
		private static void EndFar(List<ZDO> __0, (Phase, long) __state) => EndList(Phase.CreateDistantObjects, __0, __state);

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
			long start = Stopwatch.GetTimestamp();
			var result = scene.GetPrefab(id);
			Current.Lookup += Stopwatch.GetTimestamp() - start;
			return result;
		}

		private static GameObject Clone(GameObject prefab, Vector3 position, Quaternion rotation)
		{
			if (Current.Session == 0) return Object.Instantiate(prefab, position, rotation);
			long start = Stopwatch.GetTimestamp();
			var result = Object.Instantiate(prefab, position, rotation);
			Current.Instantiate += Stopwatch.GetTimestamp() - start;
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
			long ticks = Stopwatch.GetTimestamp() - __state;
			ref var trace = ref WorldFrameTimings.Current;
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
	[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
	internal static class CameraTiming
	{
		[HarmonyPriority(Priority.First)]
		private static void Prefix(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.UpdateCamera);

		[HarmonyPriority(Priority.Last)]
		private static void Postfix(FrameTrace.Scope __state) => __state.Dispose();
	}
}
