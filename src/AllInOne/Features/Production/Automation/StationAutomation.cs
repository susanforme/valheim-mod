using System;
using UnityEngine;

namespace AllInOne;

internal static partial class Production
{
	// Check after ownership validation at the end of the frame. The player
	// may have stopped this station since its Update queued the operation.
	internal static bool CanRunDeferred(Component station, ZDO record)
	{
		if (!StationState.Paused(record)) return !LineDispatch.Reserved(record);
		// Output already withheld from vanilla must still reach the world.
		if (station is Smelter smelter) SmelterHold.Release(smelter);
		return false;
	}

	// A station has one update hook and one queue entry. ResourceTurn
	// validates ownership and prioritizes player interactions before commit.
	internal static void Schedule<T>(T station, bool sharedEnabled, Action<T> shared, Action<T> device)
		where T : Component
	{
		if (!Settings.Ready) return;
		if (Settings.StationRules) ResourceTurn.Defer(station, device);
		else if (sharedEnabled) ResourceTurn.Defer(station, shared);
	}
}
