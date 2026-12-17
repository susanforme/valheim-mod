using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class ScenePacing
{
	// Mirrors ZNetScene.InLoadingScreen for player sessions. A headless
	// server never has a local player and still uses the synchronized limits.
	internal static bool Limited => Settings.Ready &&
		(Settings.Dedicated || Player.m_localPlayer && !Player.m_localPlayer.IsTeleporting());
}

// Keep an ordered snapshot only for one sweep. On every continuation the
// game's current near/distant lists take precedence over the snapshot.
[HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
internal static class SceneCleanup
{
	private readonly struct Candidate(ZDO data, ZNetView view)
	{
		internal readonly ZDO Data = data;
		internal readonly ZDOID Id = data.m_uid;
		internal readonly ZNetView View = view;
	}

	private static readonly List<Candidate> Stale = new();
	private static int cursor;
	private static byte mark;
	private static ZNetScene scene;
	private static bool draining;

	private static void Clear()
	{
		cursor = 0;
		Stale.Clear();
		scene = null;
	}

	internal static void Reset()
	{
		Clear();
		mark = 0;
		SceneCreation.Reset();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last)]
	internal static bool AllInOne_Remove(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects, bool __runOriginal)
	{
		if (!__runOriginal || draining) return false;
		if (Stale.Count > 0 && !ReferenceEquals(scene, __instance)) Clear();
		bool limited = ScenePacing.Limited;
		bool sweep = WorldBudget.Sweep();
		if (!Rules.Orphans.Active())
		{
			Clear();
			return !limited || sweep;
		}
		// The interval gates full scans only. Drain existing work every scene
		// tick, so a queue cannot be starved by new objects or the sweep delay.
		if (!sweep && limited && cursor == Stale.Count) return false;
		int ms = limited ? Rules.Removal : 0;
		int limit = limited ? Rules.UnloadLimit : 0;
		double remaining = ms > 0 ? FrameBudget.RemainingMs : double.PositiveInfinity;
		var work = ms > 0 ? FrameBudget.Enter() : default;
		draining = true;
		try
		{
			// A sweep can be scheduled on a multiple of 256 frames. Advance the
			// byte each scan rather than indefinitely matching the same old mark.
			unchecked { mark++; }
			foreach (var data in currentNearObjects) if (data != null) data.m_tempRemoveEarmark = mark;
			foreach (var data in currentDistantObjects) if (data != null) data.m_tempRemoveEarmark = mark;
			if (!limited || cursor == Stale.Count)
			{
				Clear();
				scene = __instance;
				foreach (var pair in __instance.m_instances)
					if (pair.Key.TempRemoveEarmark != mark || !pair.Value || !ReferenceEquals(pair.Value.GetZDO(), pair.Key))
						Stale.Add(new Candidate(pair.Key, pair.Value));
			}

			// The native DelayedDestroyCallback runs outside our stopwatch.
			// Spread a normal client sweep over its nominal scene ticks. Keep
			// the full rate when a backlog already exceeds a complete sweep.
			if (limit > 0 && !Settings.Dedicated && Stale.Count <= limit)
			{
				int passes = Math.Max(1, (int)Math.Round(Rules.Sweep / (1000d * ScenePacingHint.Normal)));
				limit = (limit + passes - 1) / passes;
			}

			// A large backlog may coexist with continuous creation. Reserve a
			// small slice for it within the local limit, never a second full budget.
			long deadline = 0;
			if (ms > 0)
			{
				double floor = Stale.Count - cursor >= 256 ? .25 : 0;
				deadline = work.Start + FrameBudget.Ticks(Math.Min(ms, Math.Max(floor, remaining)));
			}
			int queued = 0;
			while (cursor < Stale.Count)
			{
				var candidate = Stale[cursor];
				Stale[cursor++] = default;
				if (!Remove(__instance, candidate, ref queued))
				{
					if (ms > 0 && (cursor & 31) == 0 && !FrameBudget.Available(deadline)) break;
					continue;
				}
				// Always allow one logical removal. Destroy only enqueues Unity's
				// final release, so a separate count cap is still necessary.
				if (limit > 0 && --limit == 0 || ms > 0 && !FrameBudget.Available(deadline)) break;
			}
			if (PerformanceMetrics.Enabled) FrameTrace.SceneRemovals(queued, Stale.Count - cursor);
			if (cursor == Stale.Count) Clear();
			return false;
		}
		finally
		{
			if (ms > 0) work.Dispose();
			draining = false;
		}
	}

	private static bool Remove(ZNetScene world, Candidate candidate, ref int queued)
	{
		var data = candidate.Data;
		if (data.m_uid != candidate.Id || !world.m_instances.TryGetValue(data, out var view) ||
			!ReferenceEquals(view, candidate.View)) return false;
		var linked = view ? view.GetZDO() : null;
		bool attached = ReferenceEquals(linked, data);
		if (attached && data.TempRemoveEarmark == mark) return false;
		world.m_instances.Remove(data);
		if (!attached)
		{
			// An orphan cannot keep a live record permanently marked Created.
			// Never destroy a view that has since been linked to another record.
			if (data.IsValid()) data.Created = false;
			if (view && linked == null)
			{
				UnityEngine.Object.Destroy(view.gameObject);
				queued++;
			}
			return true;
		}
		view.ResetZDO();
		UnityEngine.Object.Destroy(view.gameObject);
		queued++;
		if (data.IsValid() && !data.Persistent && data.IsOwner())
		{
			ZDOMan.instance.DestroyZDO(data);
			SectorChanges.Changed();
		}
		return true;
	}
}
