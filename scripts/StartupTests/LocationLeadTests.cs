using AllInOne.CommunityPatch;

internal static class LocationLeadTests
{
	internal static void Run()
	{
		var edge = new BoundaryLead();
		if (edge.Approach(-294, 8, -320, 0, 64, out _, out _) ||
			edge.Approach(-294, 8, -320, 0, 64, out _, out _) ||
			!edge.Approach(-293, 8, -320, 0, 64, out int dx, out int dz) || dx != 1 || dz != 0 ||
			edge.Approach(-294, 8, -320, 0, 64, out _, out _) ||
			edge.Approach(10, 10, 0, 0, 64, out _, out _) ||
			!edge.Approach(10, -21, 0, 0, 64, out dx, out dz) || dx != 0 || dz != -1 ||
			edge.Approach(10, -21.1f, 0, 0, 64, out _, out _))
			throw new Exception("Approaching, leaving, stationary and teleport boundary predictions");
		var scan = new LocationLead();
		var visited = new HashSet<(int, int)>();
		int previous = -1;
		while (scan.Next(-17, 5, 4, out int x, out int z))
		{
			int distance = Math.Max(Math.Abs(x + 17), Math.Abs(z - 5));
			if (distance < previous || distance > 4 || !visited.Add((x, z))) throw new Exception("Location scan order");
			previous = distance;
		}
		if (visited.Count != 81 || !scan.Next(-16, 5, 4, out int firstX, out int firstZ) || firstX != -16 || firstZ != 5 ||
			!scan.Next(-16, 5, 0, out _, out _) || scan.Next(-16, 5, 0, out _, out _))
			throw new Exception("Location scan restart");
		var gate = new ProxyPacing();
		int? wait = null;
		foreach (string house in new[] { "WoodHouse2", "WoodHouse6", "WoodHouse7", "WoodHouse9", "WoodHouse13" })
		{
			if (!LocationLead.Large(3, 0, false, house) || LocationLead.Large(3, 0, false, house + "_mod") ||
				!gate.Delay(20, false, false, true, false, ref wait, houseInBatch: true) ||
				!gate.Delay(20, false, false, true, false, ref wait) ||
				gate.Delay(20, true, false, true, true, ref wait) ||
				gate.Delay(21, false, false, true, false, ref wait) || wait != null)
				throw new Exception("House should leave the creation frame without delaying explicit placement");
		}
		if (!LocationLead.Large(0, 5, false) || LocationLead.Large(3, 0, false) ||
			gate.Delay(1, true, false, true, true, ref wait) || !gate.Delay(1, true, true, true, false, ref wait) ||
			!gate.Delay(1, false, false, true, false, ref wait) || gate.Delay(2, false, false, true, false, ref wait))
			throw new Exception("Location proxy retries");
		gate.Charge(2);
		if (!gate.Delay(2, false, false, true, false, ref wait) || gate.Delay(2, false, false, false, false, ref wait) ||
			!gate.Delay(3, false, false, false, true, ref wait) || gate.Delay(3, false, false, true, false, ref wait))
			throw new Exception("Location proxy frame budget");
		int? first = null, second = null;
		for (int frame = 0; frame < 4; frame++)
			if (!gate.Delay(frame, false, false, true, true, ref first) ||
				!gate.Delay(frame, false, false, true, true, ref second))
				throw new Exception("Exhausted proxy ran early");
		if (gate.Delay(4, false, false, true, true, ref first) ||
			!gate.Delay(4, false, false, true, true, ref second) ||
			!gate.Delay(5, true, true, true, true, ref second) ||
			!gate.Delay(5, false, false, true, true, ref second) ||
			gate.Delay(6, false, false, true, true, ref second))
			throw new Exception("Overdue proxy guarantee");
		for (int frame = 30; frame <= 34; frame++)
			if (gate.Delay(frame, false, false, true, false, ref wait, slowFrame: true) != (frame < 34))
				throw new Exception("House starvation on a slow client");
		var ghosts = new GhostPacing();
		for (int i = 0; i <= 10; i++)
			if (ghosts.Delay(i, false, true) != (i < 10) || ghosts.Delay(i, false, false) != (i < 10))
				throw new Exception("Busy world must progress and share one decision for every peer");
		ghosts.Cooldown(1);
		if (!ghosts.Delay(11, false, false) || ghosts.Delay(12, false, false) || ghosts.Delay(12, true, true))
			throw new Exception("Cooldown consumed more than once per tick");
		Console.WriteLine("Location lead scan and proxy retry checks passed.");
	}
}
