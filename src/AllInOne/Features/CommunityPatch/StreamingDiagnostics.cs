using System;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// The log-level callback can run on a file watcher. Only the main thread
// installs/removes detours, and only on a change of the local debug flag.
internal static class StreamingDiagnostics
{
	private static Harmony hooks;
	internal static int MainThread { get; private set; }
	internal static volatile bool Refresh;

	internal static void Poll()
	{
		if (Refresh)
		{
			Refresh = false;
			Sync(AllInOnePlugin.Log.DebugEnabled);
		}
		if (hooks != null) WorldFrameTimings.InspectNext();
	}

	internal static bool Owns(Type type) => type == typeof(WorldFrameTimings) ||
		type == typeof(SceneAwakeTimings) || type == typeof(Client.CloneCallbacks);

	internal static void Sync(bool debug)
	{
		if (debug == (hooks != null)) return;
		if (!debug)
		{
			try { hooks.UnpatchSelf(); }
			catch (Exception error) { QueryHooks.Warn(typeof(ZNetScene), "CreateObject", error.GetType().Name); }
			hooks = null;
			WorldFrameTimings.Reset();
			return;
		}
		MainThread = Environment.CurrentManagedThreadId;
		hooks = new Harmony(QueryHooks.TimingOwner);
		void Attach(Type type)
		{
			try { hooks.CreateClassProcessor(type).Patch(); }
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogWarning(Loc.T("AllInOnePlugin.Patch_failed") + type.Name + " - " + error);
			}
		}
		Attach(typeof(WorldFrameTimings));
		Attach(typeof(SceneAwakeTimings));
		if (!Settings.Dedicated) Attach(typeof(Client.CloneCallbacks));
		PartyLookup.Trace(hooks);
		foreach (var type in new[] { typeof(ZNetView), typeof(Piece), typeof(TreeBase), typeof(WearNTear),
			typeof(StaticPhysics), typeof(Location), typeof(RenderGroupSubscriber) })
			AllInOnePlugin.Log.Debug?.Write(Loc.T("CommunityPatch.perf.hooks",
				QueryHooks.Describe(type, type == typeof(RenderGroupSubscriber) ? "OnEnable" : "Awake")));
	}
}
