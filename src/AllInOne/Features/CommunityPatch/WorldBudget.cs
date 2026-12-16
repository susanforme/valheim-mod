using System;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class WorldBudget
{
	private static int decision, skipped, cooldown, immediate, placing;
	private static bool defer;
	private static FrameBudget locations;
	private static float lastSweep, nextPrune;

	internal static void Reset()
	{
		decision = -1;
		locations = FrameBudget.Shared = default;
		Client.DisplayWork.Reset();
		skipped = cooldown = immediate = placing = 0;
		lastSweep = float.NegativeInfinity;
		nextPrune = 0;
		deferred = empty = -1;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "CreateGhostZones")]
	private static bool Background(out long __state, ref bool __result)
	{
		__state = 0;
		if (!Settings.Ready) return true;
		// A multiplayer tick may visit multiple peers. Give them the same decision.
		if (decision != Time.frameCount)
		{
			decision = Time.frameCount;
			defer = skipped < 10 && (cooldown > 0 || Time.unscaledDeltaTime * 1000f > Rules.Zones.Value ||
				Rules.Locations.Value > 0 && locations.Exhausted(decision, Stopwatch.GetTimestamp(), Rules.Locations.Value));
			skipped = defer ? skipped + 1 : 0;
			if (cooldown > 0) --cooldown;
		}
		if (defer) { __result = false; return false; }
		__state = Stopwatch.GetTimestamp();
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "CreateGhostZones")]
	private static void Cost(long __state)
	{
		if (__state != 0 && Stopwatch.GetTimestamp() - __state > FrameBudget.Ticks(Rules.Zones.Value))
			cooldown = Rules.Cooldown.Value;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(LocationProxy), "SetLocation")]
	private static void Enter(bool spawnNow, out bool __state)
	{
		__state = spawnNow;
		if (spawnNow) ++immediate;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(LocationProxy), "SetLocation")]
	private static void Exit(bool __state)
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
		FrameBudget.Shared.End(Time.frameCount, ticks);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
	private static void BeginPlacement(ZoneSystem.SpawnMode mode, out bool __state)
	{
		__state = Settings.Ready && Rules.Locations.Value > 0;
		if (!__state) return;
		if (mode == ZoneSystem.SpawnMode.Full) ++placing;
		BeginLocation();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
	private static void EndPlacement(ZoneSystem.SpawnMode mode, bool __state)
	{
		if (!__state) return;
		if (mode == ZoneSystem.SpawnMode.Full && placing > 0) --placing;
		EndLocation();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void Begin(out bool __state)
	{
		__state = Settings.Ready && Rules.Locations.Value > 0;
		if (__state) BeginLocation();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void End(bool __state)
	{
		if (__state) EndLocation();
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "ShouldDelayProxyLocationSpawning")]
	private static void Delay(ZoneSystem __instance, int hash, ref bool __result)
	{
		// Only defer the proxy. LocationProxy marks its own ZDO as loading and
		// retries on Update. Never interrupt the authoritative object loop or
		// delay explicit SetLocation calls made outside a full world placement.
		if (__result || !Settings.Ready || (immediate > 0 && placing == 0) ||
			Rules.Locations.Value <= 0 || !locations.Exhausted(Time.frameCount, Stopwatch.GetTimestamp(), Rules.Locations.Value)) return;
		if (!Settings.Dedicated && (!Player.m_localPlayer || Player.m_localPlayer.IsTeleporting())) return;
		if (__instance.GetLocation(hash) != null) __result = true;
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
		if (Rules.Sweep.Value == 0) return true;
		if (now - lastSweep < Rules.Sweep.Value * 0.001f) return false;
		lastSweep = now;
		return true;
	}

	private static float deferred = -1, empty = -1, poll;

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Game), "CollectResourcesCheckPeriodic")]
	private static bool Cleanup(Game __instance)
	{
		if (!Settings.Dedicated || !Rules.Unload.Value || !ZNet.instance ||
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
		float limit = Rules.MaxDelay.Value * 3600;
		if (Rules.Unload.Value && (empty < 0 || now - empty < 120) && (limit == 0 || now - deferred < limit)) return;
		deferred = empty = -1;
		game.CollectResources(displayMessage: true);
	}
}
