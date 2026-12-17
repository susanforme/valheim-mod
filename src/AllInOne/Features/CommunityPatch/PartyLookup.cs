using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Party.Get does a global scene search on its first call. On Steam that can
// happen seven minutes into play. Let the SDK populate its own singleton in
// the small startup scene, after its own Start has initialized the manager.
internal static class PartyLookup
{
	private static int mainThread;
	private static MethodInfo lookup, state, update;

	internal static void Attach(Harmony harmony)
	{
		Type type = null;
		try
		{
			type = Type.GetType("PlayFab.Party.PlayFabMultiplayerManager, PlayFabParty", false);
			if (type == null) return;
			var start = QueryHooks.Unique(type, "Start");
			var token = QueryHooks.Unique(type, "UpdateEntityToken");
			lookup = QueryHooks.Unique(type, "Get");
			state = QueryHooks.Unique(type, "get_State");
			if (start == null || start.IsStatic || start.GetParameters().Length != 0 ||
				lookup == null || !lookup.IsStatic || lookup.ReturnType != type || lookup.GetParameters().Length != 0 ||
				state == null || state.IsStatic || !state.ReturnType.IsEnum || state.GetParameters().Length != 0 ||
				token == null || token.IsStatic || token.GetParameters().Length != 1 ||
				!QueryHooks.Exclusive(start) || !QueryHooks.Exclusive(lookup)) return;
			mainThread = Thread.CurrentThread.ManagedThreadId;
			harmony.Patch(start, postfix: new HarmonyMethod(typeof(PartyLookup), nameof(AllInOne_Started)));
			update = token;
		}
		catch (Exception error) { QueryHooks.Warn(type ?? typeof(PartyLookup), "Get", error.GetType().Name); }
	}

	internal static void Trace(Harmony harmony)
	{
		if (update == null) return;
		try
		{
			foreach (var method in new[] { lookup, update })
				harmony.Patch(method, prefix: new HarmonyMethod(typeof(PartyLookup), nameof(AllInOne_StartTiming)),
					postfix: new HarmonyMethod(typeof(PartyLookup), nameof(AllInOne_EndTiming)));
		}
		catch (Exception error) { QueryHooks.Warn(lookup.DeclaringType, "Get", error.GetType().Name); }
	}

	[HarmonyPostfix]
	private static void AllInOne_Started(object __instance, bool __runOriginal)
	{
		if (!__runOriginal || ZNet.instance || !Rules.Simulation.Value) return;
		try
		{
			if (state.Invoke(__instance, null)?.ToString() != "Initialized") return;
			var clock = AllInOnePlugin.Log.DebugEnabled ? System.Diagnostics.Stopwatch.StartNew() : null;
			var manager = lookup.Invoke(null, null);
			if (clock != null)
				AllInOnePlugin.Log.Debug?.Write(string.Format("PlayFab manager prefetch took {0:F2} ms, completed {1}.", clock.Elapsed.TotalMilliseconds,
					ReferenceEquals(manager, __instance)));
		}
		catch (Exception error) { QueryHooks.Warn(__instance.GetType(), "Get", error.GetType().Name); }
	}

	// Measure method boundaries only. Never inspect arguments or credentials.
	[HarmonyPrefix]
	private static void AllInOne_StartTiming(MethodBase __originalMethod, out FrameTrace.Scope __state) =>
		__state = PerformanceMetrics.Enabled && Thread.CurrentThread.ManagedThreadId == mainThread
			? FrameTrace.Measure(__originalMethod == lookup ? Phase.PartyLookup : Phase.PartyUpdate) : default;

	[HarmonyPostfix]
	private static void AllInOne_EndTiming(FrameTrace.Scope __state) => __state.Dispose();
}
