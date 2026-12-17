using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.CommunityPatch
{
	[HarmonyPatch]
	internal static class BaseLoopTimings
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> AllInOne_Batches()
		{
			foreach (string name in new[] { "CustomFixedUpdate", "CustomUpdate", "UpdateAI" })
			{
				var method = QueryHooks.Unique(typeof(MonoUpdatersExtra), name);
				if (method?.GetParameters() is { Length: >= 3 } args && args[2].ParameterType == typeof(string))
					yield return method;
			}
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First)]
		private static void AllInOne_BeginBatch(string __2, out FrameTrace.Scope __state)
		{
			__state = !PerformanceMetrics.Enabled ? default : __2 switch
			{
				"MonoUpdaters.FixedUpdate.BaseAI" => FrameTrace.Measure(Phase.BaseAI),
				"MonoUpdaters.FixedUpdate.Character" => FrameTrace.Measure(Phase.CharacterFixed),
				"MonoUpdaters.FixedUpdate.ZSyncTransform" => FrameTrace.Measure(Phase.SyncFixed),
				"MonoUpdaters.FixedUpdate.EffectArea" => FrameTrace.Measure(Phase.EffectAreaFixed),
				"MonoUpdaters.Update.InstanceRenderer" => FrameTrace.Measure(Phase.InstanceDraw),
				"MonoUpdaters.Update.LightFlicker" => FrameTrace.Measure(Phase.Lights),
				_ => default
			};
		}

		[HarmonyPostfix, HarmonyPriority(Priority.Last)]
		private static void AllInOne_EndBatch(FrameTrace.Scope __state) => __state.Dispose();
	}

	// Time whole batches once, never install per-character timers.
	[HarmonyPatch]
	internal static class LoopTimings
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(WearNTearUpdater), "UpdateWearNTear")]
		private static void AllInOne_BeginWear(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.BuildingWear);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(WearNTearUpdater), "UpdateWearNTear")]
		private static void AllInOne_EndWear(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(MonoUpdaters), "FixedUpdate")]
		private static void AllInOne_BeginMonoFixed(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.MonoFixed);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(MonoUpdaters), "FixedUpdate")]
		private static void AllInOne_EndMonoFixed(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(MonoUpdaters), "Update")]
		private static void AllInOne_BeginMonoUpdate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.MonoUpdate);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(MonoUpdaters), "Update")]
		private static void AllInOne_EndMonoUpdate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(MonoUpdaters), "LateUpdate")]
		private static void AllInOne_BeginMonoLate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.MonoLate);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(MonoUpdaters), "LateUpdate")]
		private static void AllInOne_EndMonoLate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "Update")]
		private static void AllInOne_BeginZoneUpdate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.ZoneUpdate);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "Update")]
		private static void AllInOne_EndZoneUpdate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZNet), "Update")]
		private static void AllInOne_BeginNetUpdate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.NetUpdate);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZNet), "Update")]
		private static void AllInOne_EndNetUpdate(FrameTrace.Scope __state) => __state.Dispose();
	}
}

namespace AllInOne.CommunityPatch.Client
{
	[HarmonyPatch]
	internal static class ClientLoopTimings
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ClutterSystem), "LateUpdate")]
		private static void AllInOne_BeginClutterLate(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.ClutterLate);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ClutterSystem), "LateUpdate")]
		private static void AllInOne_EndClutterLate(FrameTrace.Scope __state) => __state.Dispose();

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Player), "AutoPickup")]
		private static void AllInOne_BeginAutoPickup(out FrameTrace.Scope __state) => __state = FrameTrace.Measure(Phase.AutoPickup);

		[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Player), "AutoPickup")]
		private static void AllInOne_EndAutoPickup(FrameTrace.Scope __state) => __state.Dispose();
	}
}
