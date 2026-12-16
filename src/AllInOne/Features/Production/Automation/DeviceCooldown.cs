using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AllInOne.Stations;

internal static partial class DeviceSupply
{
	// Gameplay throttle, independent of profiling. Different components on one
	// device share the same timer. Unloaded objects must not stay alive for it.
	private static ConditionalWeakTable<GameObject, Stopwatch> cooldowns = new();

	internal static void ResetCooldowns() => cooldowns = new();

	internal static bool Owns(ZNetView view) => view && view.IsValid() && view.IsOwner();

	internal static bool CanRun(ZNetView view) => Settings.StationRules && Owns(view) && !StationState.Paused(view.GetZDO());

	// Called only after device and ownership checks. A fermenter waits for more
	// than 1000 whole ms from the end of a scan, even when no input was found.
	// Other devices start at entry and can run again at exactly 1000 ms.
	internal static void SupplyWhenDue<T>(T station, Action<T> scan) where T : Component
	{
		var timer = cooldowns.GetValue(station.gameObject, static _ => new Stopwatch());
		bool afterScan = station is Fermenter;
		if (timer.IsRunning && timer.ElapsedMilliseconds < (afterScan ? 1001 : 1000)) return;

		if (!afterScan) timer.Restart();
		scan(station);
		if (afterScan) timer.Restart();
	}
}
