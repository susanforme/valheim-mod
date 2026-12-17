namespace AllInOne.CommunityPatch;

// The normal scan finishes once per zone. A player can turn back after the
// ten-second lease expired. Revisit just the incoming row while approaching it.
internal struct BoundaryLead
{
	private float x, z;
	private bool sampled;

	internal bool Approach(float px, float pz, float centerX, float centerZ, float size, out int dx, out int dz)
	{
		dx = dz = 0;
		if (!sampled)
		{
			sampled = true;
			x = px;
			z = pz;
			return false;
		}
		float vx = px - x, vz = pz - z;
		if (vx * vx + vz * vz < .0625f) return false;
		x = px;
		z = pz;
		if (!(size > 0) || vx * vx + vz * vz > size * size / 4) return false;
		float ax = px - centerX, az = pz - centerZ;
		float threshold = size * .3125f;
		if (ax * vx > 0 && System.Math.Abs(ax) >= threshold) dx = ax > 0 ? 1 : -1;
		if (az * vz > 0 && System.Math.Abs(az) >= threshold) dz = az > 0 ? 1 : -1;
		if (dx != 0 && dz != 0)
		{
			if (System.Math.Abs(ax) >= System.Math.Abs(az)) dz = 0;
			else dx = 0;
		}
		return dx != 0 || dz != 0;
	}
}

// A bounded scan of the near cells and the next ring, nearest first. Each
// player advances independently and gets a fresh pass when changing zones.
internal struct LocationLead
{
	private int x, z, radius, ring, edge;
	private bool started;

	internal bool Next(int centerX, int centerZ, int range, out int zoneX, out int zoneZ)
	{
		zoneX = centerX;
		zoneZ = centerZ;
		if (!started || x != centerX || z != centerZ || radius != range)
		{
			started = true;
			x = centerX;
			z = centerZ;
			radius = range;
			ring = 1;
			edge = 0;
			return true;
		}
		if (ring > range) return false;
		int width = 2 * ring;
		int offset = edge % width - ring;
		switch (edge / width)
		{
			case 0: zoneX += offset; zoneZ -= ring; break;
			case 1: zoneX += ring; zoneZ += offset; break;
			case 2: zoneX -= offset; zoneZ += ring; break;
			default: zoneX -= ring; zoneZ -= offset; break;
		}
		if (++edge == 4 * width) { edge = 0; ring++; }
		return true;
	}

	// The measured proxy cost of these prefabs is not predicted by radius.
	internal static bool HeavyHouse(string prefab) => prefab is "WoodHouse2" or "WoodHouse6" or "WoodHouse7" or "WoodHouse9" or "WoodHouse13";

	internal static bool Large(float exterior, float interior, bool unique, string prefab = null) =>
		unique || interior > 0 || exterior >= 12f || HeavyHouse(prefab);
}

// The proxy has its own retry path and marks the zone as loading until
// instantiation succeeds. Only separate this stage, never split the ZDO loop.
internal struct ProxyPacing
{
	private int? lastHeavyFrame, lastPlacementFrame, guaranteedFrame;
	internal bool Delay(int frame, bool explicitRequest, bool placing, bool large, bool exhausted, ref int? firstWait,
		bool houseInBatch = false, bool slowFrame = false)
	{
		if (explicitRequest && !placing) return false;
		if (placing) lastPlacementFrame = frame;
		// Awake may be followed by Update in this same frame.
		if (large && (placing || houseInBatch)) Charge(frame);
		if (!exhausted && (!large || lastHeavyFrame != frame && !slowFrame))
		{
			firstWait = null;
			return false;
		}
		// Only age a proxy after vanilla declares all its assets ready.
		// One overdue object can progress per frame, even if every frame
		// starts over budget. Never force it inside authoritative placement.
		firstWait ??= frame;
		if (lastPlacementFrame == frame || guaranteedFrame == frame || unchecked((uint)(frame - firstWait.Value)) < 4) return true;
		guaranteedFrame = frame;
		firstWait = null;
		return false;
	}

	internal void Charge(int frame) => lastHeavyFrame = frame;
}

// Each 0.1s world tick asks once for every connected player. Cache the
// decision, not the first player's remaining time or individual zone status.
internal struct GhostPacing
{
	private int? decided;
	private int skipped, cooldown;
	private bool defer;

	internal bool Delay(int frame, bool slow, bool exhausted)
	{
		if (decided == frame) return defer;
		decided = frame;
		defer = skipped < 10 && (cooldown > 0 || slow || exhausted);
		skipped = defer ? skipped + 1 : 0;
		if (cooldown > 0) --cooldown;
		return defer;
	}

	internal void Cooldown(int ticks) => cooldown = ticks;
}
