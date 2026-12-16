using AllInOne;

internal static class PendingRequestTests
{
	private static void Check(bool ok, string message)
	{
		if (!ok) throw new InvalidOperationException(message);
	}

	internal static void Run()
	{
		var sender = new RequestSequence();
		var peer = new RequestSequence();
		Check(sender.TryIssue(out int first) && first == 1 && peer.TryAccept(first), "First request");
		Check(!peer.TryAccept(first) && !peer.TryAccept(0) && !peer.TryAccept(-1) &&
			peer.TryAccept(3) && !peer.TryAccept(2), "Reject replay and invalid IDs, permit gaps");
		Check(peer.TryAccept(int.MaxValue) && !peer.TryIssue(out _), "Do not wrap into cancellation IDs");
		peer.Reset();
		Check(peer.TryAccept(1) && sender.TryIssue(out int second) && second == 2, "Independent channels");

		var attempts = 0;
		PendingRequests<int, float> tickets = null;
		tickets = new(static (_, until, now) => until < now, (key, _) =>
		{
			Check(!tickets.Entries.ContainsKey(key), "Remove ticket before sending release");
			attempts++;
			tickets.Entries[key] = 20;
			Check(tickets.Sweep(12) == 0, "Nested poll must not consume a replacement");
		});
		tickets.Entries.Add(1, 10);
		Check(tickets.Sweep(10) == 0 && tickets.Sweep(11) == 1 && attempts == 1, "Strict expiry boundary");
		Check(tickets.TryTake(1, out var renewed) && renewed == 20 && !tickets.TryTake(1, out _),
			"Grant is consumed exactly once");
		var leases = new PendingRequests<int, (int Stamp, float Until)>(static (_, lease, now) => lease.Until <= now);
		leases.Entries[1] = (1, 10);
		leases.Entries[2] = (2, 11);
		Check(leases.Sweep(10) == 1 && leases.Entries[2].Stamp == 2, "Inclusive expiry boundary");
		leases.Entries.Clear();
		Check(!leases.TryTake(2, out _), "Old session cannot complete a pending operation");

		PendingRequests<int, int> routes = null;
		routes = new((id, token, _) =>
		{
			routes.Entries[id] = token + 1;
			return true;
		});
		routes.Entries.Add(1, 3);
		Check(routes.Sweep(0) == 0 && routes.Entries[1] == 4, "Do not delete replacement after synchronous RPC");
		var fail = true;
		var work = new PendingRequests<int, int>((_, _, _) => fail ? throw new IOException() : true);
		work.Entries.Add(1, 1);
		try { work.Sweep(1); }
		catch (IOException) { fail = false; }
		Check(!fail && work.Sweep(2) == 1, "Poll resumes after failed dispatch");

		leases.Entries[1] = (3, 20);
		leases.Sweep(10);
		long before = GC.GetAllocatedBytesForCurrentThread();
		for (int i = 0; i < 10000; ++i) leases.Sweep(10);
		Check(before == GC.GetAllocatedBytesForCurrentThread(), "Steady-state polling allocated");
		Console.WriteLine("Request sequencing, expiry, release, replacement, session cleanup and allocation tests passed.");
	}
}
