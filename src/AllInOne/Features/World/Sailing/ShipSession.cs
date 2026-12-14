using UnityEngine;
using LongshipUpgrades;

namespace AllInOne.Sailing;

// Ownership changes, upgrades and dismantling must cross world boundaries together.
internal static class ShipSession
{
	private static ZNet world;
	private static float nextPoll;

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || net.HaveStopped)
		{
			if (!ReferenceEquals(world, null)) Reset();
			return;
		}
		if (!ReferenceEquals(world, net))
		{
			Reset();
			world = net;
		}
		float now = Time.unscaledTime;
		if (now >= nextPoll)
		{
			nextPoll = now + .3f;
			ShipAuthority.Poll(now);
			ShipMapChannel.Poll();
			BoatDismantle.Poll(now);
			SailingAuthority.Poll(now);
		}
		// Apply a granted upgrade as soon as ownership arrives.
		if (!Settings.Dedicated) ShipAuthority.Complete(now);
	}

	internal static void Reset()
	{
		world = null;
		nextPoll = 0;
		ShipAuthority.Reset();
		ShipMapChannel.Reset();
		BoatDismantle.Reset();
		SailingAuthority.Reset();
		if (Settings.Dedicated) return;
		RowVisuals.Reset();
		SailingModule.ResetClient();
	}
}
