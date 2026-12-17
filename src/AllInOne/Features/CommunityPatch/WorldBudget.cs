using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class WorldBudget
{
	private static int immediate, placing;
	private static GhostPacing ghosts;
	private static LocationProxy current;
	private sealed class Waiting { internal int? First; }
	private static ConditionalWeakTable<LocationProxy, Waiting> pending = new();
	private static FrameBudget locations;
	private static ProxyPacing proxies;
	private static float lastSweep, nextPrune;
	private static int? houseWaiting;
	internal static bool HouseDue => houseWaiting.HasValue && unchecked((uint)(Time.frameCount - houseWaiting.Value)) <= 1;

	internal static bool BeginFrame()
	{
		var world = ZNet.instance;
		bool playing = world && !world.HaveStopped && ScenePacing.Limited;
		FrameBudget.Advance(Time.frameCount, Time.unscaledDeltaTime * 1000d,
			playing ? Rules.AdaptiveCeiling : 0, Settings.Dedicated);
		return playing;
	}

	internal static void Reset()
	{
		ghosts = default;
		current = null;
		pending = new();
		locations = default;
		proxies = default;
		houseWaiting = null;
		FrameBudget.Reset();
		SceneCleanup.Reset();
		LocationWarmup.Reset();
		Client.DisplayWork.Reset();
		immediate = placing = 0;
		lastSweep = float.NegativeInfinity;
		nextPrune = 0;
		deferred = empty = -1;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "CreateGhostZones")]
	private static bool AllInOne_Background(out long __state, ref bool __result)
	{
		__state = 0;
		if (!Rules.Generation.Active()) return true;
		// A multiplayer tick may visit multiple peers. Give them the same decision.
		int frame = Time.frameCount;
		if (ghosts.Delay(frame, Time.unscaledDeltaTime * 1000f > Rules.Zones,
			FrameBudget.RemainingMs <= 0 || locations.Exhausted(frame, Stopwatch.GetTimestamp(), Rules.Locations)))
		{
			__result = false;
			return false;
		}
		__state = Stopwatch.GetTimestamp();
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "CreateGhostZones")]
	private static void AllInOne_Cost(long __state)
	{
		if (__state != 0 && Stopwatch.GetTimestamp() - __state > FrameBudget.Ticks(Rules.Zones))
			ghosts.Cooldown(Rules.Cooldown);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(LocationProxy), "SetLocation")]
	private static void AllInOne_Enter(bool spawnNow, out bool __state)
	{
		__state = spawnNow;
		if (spawnNow) ++immediate;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(LocationProxy), "SetLocation")]
	private static void AllInOne_Exit(bool __state)
	{
		if (__state && immediate > 0) --immediate;
	}

	private static void BeginLocation()
	{
		long ticks = Stopwatch.GetTimestamp();
		locations.Begin(Time.frameCount, ticks);
		FrameBudget.Shared.Begin(Time.frameCount, ticks);
	}

	private static void EndLocation()
	{
		long ticks = Stopwatch.GetTimestamp();
		locations.End(Time.frameCount, ticks);
		FrameBudget.EndShared(Time.frameCount, ticks);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
	private static void AllInOne_BeginPlacement(ZoneSystem.SpawnMode mode, out bool __state)
	{
		__state = Settings.Ready && Rules.Locations > 0;
		if (!__state) return;
		if (mode == ZoneSystem.SpawnMode.Full) ++placing;
		BeginLocation();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
	private static void AllInOne_EndPlacement(ZoneSystem.SpawnMode mode, bool __state)
	{
		if (!__state) return;
		if (mode == ZoneSystem.SpawnMode.Full && placing > 0) --placing;
		EndLocation();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void AllInOne_Begin(ZoneSystem __instance, int hash, Vector3 __2, out bool __state)
	{
		__state = Settings.Ready && Rules.Locations > 0;
		if (!__state) return;
		BeginLocation();
		var location = __instance.GetLocation(hash);
		if (!LocationWarmup.Large(location)) return;
		proxies.Charge(Time.frameCount);
		if (!Settings.Dedicated && LocationLead.HeavyHouse(location.m_prefabName ?? location.m_name))
			LocationWarmup.Remember(__instance, __2, hash);
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void AllInOne_End(bool __state)
	{
		if (__state) EndLocation();
	}

	// ShouldDelay receives only a prefab hash. Different instances of the same
	// prefab must not inherit each other's wait time, even on a nested spawn.
	[HarmonyPrefix, HarmonyPatch(typeof(LocationProxy), "SpawnLocation")]
	private static void AllInOne_Push(LocationProxy __instance, out LocationProxy __state)
	{
		__state = current;
		current = __instance;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(LocationProxy), "SpawnLocation")]
	private static void AllInOne_Pop(LocationProxy __state) => current = __state;

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "ShouldDelayProxyLocationSpawning")]
	private static void AllInOne_Delay(ZoneSystem __instance, int hash, ref bool __result)
	{
		// Only defer the proxy. LocationProxy marks its own ZDO as loading and
		// retries on Update. Never interrupt the authoritative object loop or
		// delay explicit SetLocation calls made outside a full world placement.
		if (__result || !current || !ScenePacing.Limited || Rules.Locations <= 0 || (immediate > 0 && placing == 0)) return;
		var location = __instance.GetLocation(hash);
		if (location == null) return;
		int frame = Time.frameCount;
		var wait = pending.GetOrCreateValue(current);
		bool house = LocationLead.HeavyHouse(location.m_prefabName ?? location.m_name);
		__result = proxies.Delay(frame, immediate > 0, placing > 0, LocationWarmup.Large(location),
			FrameBudget.RemainingMs <= 0 || locations.Exhausted(frame, Stopwatch.GetTimestamp(), Rules.Locations), ref wait.First,
			house && (SceneCreation.InBatch || SceneCreation.CreatedThisFrame),
			house && (Time.unscaledDeltaTime > 1f / 60f || FrameBudget.Busy || TerrainRebuilds.RebuiltThisFrame));
		if (!__result) pending.Remove(current);
		else if (house)
		{
			houseWaiting = frame;
			if (PerformanceMetrics.Enabled) StreamingStats.House();
		}
	}

	internal static bool Sweep()
	{
		if (!Settings.Ready) return true;
		float now = Time.unscaledTime;
		// Zone unloads may bypass Container.OnDestroyed on every peer, including the server.
		if (now >= nextPrune)
		{
			nextPrune = now + 10;
			ContainerScanner.Prune();
		}
		if (Rules.Sweep == 0) return true;
		if (now - lastSweep < Rules.Sweep * 0.001f) return false;
		lastSweep = now;
		return true;
	}

	private static float deferred = -1, empty = -1, poll;

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Game), "CollectResourcesCheckPeriodic")]
	private static bool AllInOne_DeferCollection(Game __instance)
	{
		if (!Settings.Dedicated || !Rules.Unload.Active() || !ZNet.instance ||
			(DateTime.Now - __instance.m_lastCollectResources).TotalSeconds < 3599) return true;
		if (deferred >= 0) return false;
		if (ZNet.instance.m_peers.Count == 0) return true;
		poll = deferred = Time.realtimeSinceStartup;
		return false;
	}

	// Called by the existing dedicated server loop. No additional Game.Update patch.
	internal static void Poll()
	{
		if (deferred < 0 || Time.realtimeSinceStartup < poll) return;
		float now = Time.realtimeSinceStartup;
		poll = now + 1;
		var game = Game.instance;
		if (!game || game.m_shuttingDown || !ZNet.instance ||
			(DateTime.Now - game.m_lastCollectResources).TotalSeconds < 3599)
		{
			deferred = empty = -1;
			return;
		}
		if (ZNet.instance.m_peers.Count != 0) empty = -1;
		else if (empty < 0) empty = now;
		float limit = Rules.MaxDelay * 3600;
		if (Rules.Unload.Active() && (empty < 0 || now - empty < 120) && now - deferred < limit) return;
		deferred = empty = -1;
		game.CollectResources(displayMessage: true);
	}
}
