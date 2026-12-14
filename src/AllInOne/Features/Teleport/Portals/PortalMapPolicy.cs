// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using UnityEngine;

namespace AllInOne;

internal sealed class PortalMapEntry
{
	internal ZDOID Id;

	internal Vector3 Position;

	internal Quaternion Rotation;

	internal int Prefab;

	internal string Tag;

	internal string Author;
}

internal static class PortalMapPolicy
{
	internal const int MaxPortals = 8192;

	internal static float SourceRange(float activationRange)
	{
		if (Vehicles.VehicleModule.IsEnabled) activationRange = Vehicles.VehicleModule.PortalTargetDetectionRadius.Value;
		if (!WorldRange.Finite(activationRange))
		{
			return 3f;
		}
		return Math.Max(3f, Math.Min(8f, activationRange));
	}

	internal static bool Matches(string session, int serial, bool waiting, string receivedSession, int receivedSerial)
	{
		if (waiting && !string.IsNullOrEmpty(session) && session == receivedSession)
		{
			return serial == receivedSerial;
		}
		return false;
	}
}
