using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// Match CraftingStation.HaveBuildStationInRange: horizontal distance and
// a strict boundary. Do not extend a player's access through a chain of benches.
internal sealed class BaseCoverage(Vector3 origin)
{
	private readonly List<(Vector3 Center, float Range)> benches = new();
	internal bool Inside => benches.Count != 0;
	// Conservative horizontal search bound only. Always test each candidate with Contains.
	internal float Reach { get; private set; }

	internal static bool Covers(Vector3 center, Vector3 point, float range)
	{
		float x = point.x - center.x, z = point.z - center.z;
		return x * x + z * z < range * range;
	}

	internal void Add(Vector3 center, float range)
	{
		if (!(range > 0) || float.IsInfinity(range) || !Covers(center, origin, range)) return;
		benches.Add((center, range));
		Reach = System.Math.Max(Reach, 2 * range);
	}

	internal bool Contains(Vector3 point)
	{
		foreach (var bench in benches)
			if (Covers(bench.Center, point, bench.Range)) return true;
		return false;
	}
}
