using System;
using UnityEngine;

namespace AllInOne;

internal static partial class Production
{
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
