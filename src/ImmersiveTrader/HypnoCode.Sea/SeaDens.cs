using System;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaDens
{
	internal delegate bool Finder(Vector3 from, Vector3 dir, int island, int tier, out Vector3 middle);

	internal static Finder Find;

	internal static Func<Vector3, Vector3, int, int, bool, ZDOID> Raise;

	internal static Action<Vector3> Clear;

	internal static Func<ZDOID, bool> KeeperDead;

	internal static bool Carried
	{
		get
		{
			if (Find != null && Raise != null)
			{
				return KeeperDead != null;
			}
			return false;
		}
	}

	internal static int MaxTier => 6;

	internal static int Draw(int tier)
	{
		if (tier >= 6)
		{
			return UnityEngine.Random.Range(0, 3) switch
			{
				1 => 6,
				0 => 5,
				_ => 7,
			};
		}
		if (!(UnityEngine.Random.value < 0.5f))
		{
			return 2;
		}
		return 1;
	}
}
