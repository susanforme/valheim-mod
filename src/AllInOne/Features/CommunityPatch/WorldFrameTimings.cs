using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch
{
	[HarmonyPatch]
	internal static class WorldFrameTimings
	{
		internal static bool ItemsPatched { get; private set; }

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

		// Instrument just the network prefab loop inside SpawnLocation.
		[HarmonyTranspiler, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
		private static IEnumerable<CodeInstruction> Items(IEnumerable<CodeInstruction> instructions)
		{
			var code = new List<CodeInstruction>(instructions);
			System.Func<GameObject, Vector3, Quaternion, GameObject> instantiate = Object.Instantiate<GameObject>;
			ItemsPatched = QueryHooks.Replace(code, instantiate.Method, typeof(WorldFrameTimings), nameof(Instantiate));
			return code;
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

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNetScene), "CreateObject")]
		private static void StartObject(out long __state) => __state = FrameTrace.Begin();

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNetScene), "CreateObject")]
		private static void EndObject(long __state, ZDO zdo, GameObject __result)
		{
			if (objectPhase is not (Phase.NearObject or Phase.DistantObject) ||
				!FrameTrace.Record(objectPhase, __state) || zdo == null) return;
			var zone = zdo.GetSector();
			FrameTrace.Peak(objectPhase, __result ? __result.name : null, zone.x, zone.y);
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
