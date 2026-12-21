using System;
using System.Linq;
using AllInOne.Networking;

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException(message);
}

HudChecks.Run();
RemoteChecks.Run();

foreach (int peers in new[] { 1, 5, 10, 11, 12, 14, 15, 20, 64 })
foreach (int fps in new[] { 15, 30, 45, 60, 120 })
foreach (int cap in new[] { 0, 3 })
{
	var schedule = new SendSchedule();
	var visits = new int[peers];
	for (int frame = 0; frame < fps * 60; frame++)
	{
		int count = schedule.Take(peers, 1f / fps, 0.05f, cap, out int first);
		Require(first >= 0 && first < peers && count >= 0 && count <= peers, "Duplicate or invalid peer");
		Require(cap == 0 || count <= cap, "Frame cap exceeded");
		for (int i = 0; i < count; i++) visits[(first + i) % peers]++;
	}
	double rate = peers <= 10 ? 30 : peers >= 15 ? 20 : 300.0 / peers;
	double expected = Math.Min(rate, fps * (cap == 0 ? 1 : Math.Min(1, (double)cap / peers)));
	Require(visits.Max() - visits.Min() <= 1, "Unfair rotation");
	Require(Math.Abs(visits.Sum() - expected * peers * 60) <= 1, $"Wrong send rate at {peers} peers, {fps} FPS, cap {cap}");
}

var changing = new SendSchedule();
Require(changing.Take(30, 10, 0.05f, 4, out _) == 4, "Unbounded catch-up after a stall");
Require(changing.Take(30, 0.0001f, 0.05f, 4, out _) == 0, "Backlog carried over");
Require(changing.Take(3, 0.05f, 0.05f, 0, out int start) == 3 && start < 3, "Invalid cursor after disconnect");
Require(changing.Take(0, 1, 0.05f, 0, out _) == 0, "Empty session");
Require(changing.Take(8, 0.01f, 0.05f, 0, out start) == 2 && start == 0, "Session did not reset");
Console.WriteLine("Network schedule passed 90 rate and fairness cases plus stall, disconnect and session reset checks.");
