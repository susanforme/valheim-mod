using System;
using AllInOne.Display;

static class HudChecks
{
    internal static void Run()
    {
        static void Check(bool value, string reason)
        {
            if (!value) throw new Exception(reason);
        }

        var steam = new SteamSamples();
        steam.Add(0, 0, 0);
        steam.Add(-1, 1, 1);
        Check(steam.Ping == -1 && steam.Loss == -1, "Failed Steam samples must not appear as data");
        steam.Add(50, 1, -1);
        steam.Add(70, 0, float.NaN);
        Check(steam.Ping == 60 && steam.Loss == -1, "Missing delivery reports must not suppress ping");
        steam.Add(90, 0, 0.95f);
        steam.Add(30, 0.3f, 1f);
        Check(steam.Ping == 60 && steam.Loss == 25, "Expected mean outgoing loss of 2.5%");

        var party = new PartyCounters();
        Check(party.Sample(100, 90) == -1, "No baseline");
        Check(party.Sample(200, 91) == 10, "Expected loss of 1% over interval");
        Check(party.Sample(200, 91) == -1, "Idle connection");
        Check(party.Sample(5, 0) == -1, "New session");
        Check(party.Sample(6, 2) == -1, "Delayed report must not exceed 100%");
        Check(party.Sample(8, 4) == 1000 && party.Sample(99, 4) == 0, "Boundary values");

        var history = new LossHistory();
        int last = LossHistory.Capacity - 1;
        history.Push(10);
        Check(history[last] == 10 && history[last - 1] == -1, "New data must be on the right");
        for (int i = 0; i <= last; i++) history.Push(i);
        Check(history[0] == 0 && history[last] == last, "Chart rollover");
        history.Clear();
        Check(history[0] == -1 && history[last] == -1, "Stale history");
        for (int i = 0; i <= last; i++) Check(history.Push(0), "Changed columns need redrawing");
        Check(!history.Push(0) && history.Push(-1) && history[last] == -1, "Unchanged chart or gap");

        int Exercise(int count)
        {
            int result = 0;
            for (int i = 0; i < count; i++)
            {
                var peers = new SteamSamples();
                peers.Add(i, 0.8f, 0.98f);
                if (history.Push(peers.Loss)) result++;
                result += peers.Ping + party.Sample((ulong)i * 100, (ulong)i);
            }
            return result;
        }
        Exercise(10000);
        long start = GC.GetAllocatedBytesForCurrentThread();
        int checksum = Exercise(100000);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Check(bytes == 0 && checksum != 0, "Unexpected allocation in sampling math");
        Console.WriteLine($"Steam, Party and 30-column history passed ({bytes} managed bytes for 100,000 pure samples).");
    }
}
