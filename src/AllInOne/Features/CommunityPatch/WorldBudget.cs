using System;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class WorldBudget
{
	private static int decision, skipped, cooldown, locationFrame, immediate;
	private static bool defer;
	private static long spent;
	private static float lastSweep, nextPrune;

	internal static void Reset()
	{
		decision = locationFrame = -1;
		spent = skipped = cooldown = immediate = 0;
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
			defer = skipped < 10 && (cooldown > 0 || Time.unscaledDeltaTime * 1000f > Rules.Zones.Value);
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
		if (__state != 0 && Stopwatch.GetTimestamp() - __state > Rules.Zones.Value * Stopwatch.Frequency / 1000)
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
		if (__state) --immediate;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void Begin(out long __state) => __state = Stopwatch.GetTimestamp();

	[HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "SpawnProxyLocation")]
	private static void End(long __state)
	{
		if (__state == 0) return;
		if (locationFrame != Time.frameCount) { spent = 0; locationFrame = Time.frameCount; }
		spent += Stopwatch.GetTimestamp() - __state;
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZoneSystem), "ShouldDelayProxyLocationSpawning")]
	private static void Delay(ZoneSystem __instance, int hash, ref bool __result)
	{
		if (__result || immediate > 0 || locationFrame != Time.frameCount || !Settings.Ready) return;
		int budget = Rules.Locations.Value;
		if (budget <= 0 || spent < budget * Stopwatch.Frequency / 1000) return;
		if (!Settings.Dedicated && (!Player.m_localPlayer || Player.m_localPlayer.IsTeleporting())) return;
		if (__instance.GetLocation(hash) != null) __result = true;
	}

	internal static bool Sweep()
	{
		if (!Settings.Ready) return true;
		float now = Time.unscaledTime;
		// Scene unloads bypass Container.OnDestroyed. Compact both ordered registries
		// in one periodic pass, without scanning them for each departing network object.
		if (!Settings.Dedicated && now >= nextPrune)
		{
			nextPrune = now + 10;
			CraftFromContainers.containerList.RemoveAll(static item => !item);
			QuickStackStore.ContainerFinder.AllContainers.RemoveAll(static item => !item);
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
