using UnityEngine;

namespace AllInOne.CommunityPatch;

static class AdaptiveBudgetChecks
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static bool Near(double actual, double expected) => Math.Abs(actual - expected) < .001;

    internal static void Run()
    {
        var intervals = new FrameIntervals();
        for (int i = 0; i < 98; ++i) intervals.Add(.005f, false);
        intervals.Add(.025f, true);
        intervals.Add(.09473f, false);
        intervals.Add(float.NaN, true);
        Check(intervals.Count == 100 && intervals.P99 == 25 && Near(intervals.Peak, 94.73) &&
            intervals.Long == 1 && intervals.OverBudget == 1, "frame statistics rank or threshold");
        intervals.Clear();
        Check(intervals.Count == 0 && intervals.P99 == 0 && intervals.Long == 0 && intervals.Peak == 0 &&
            intervals.OverBudget == 0, "frame statistics survived a session reset");
        int initial = Time.frameCount;
        var clock = Stopwatch.Now;
        try
        {
            FrameBudget.Reset();
            long ms = FrameBudget.Ticks(1);
            Stopwatch.Now = ms;
            Time.frameCount = 100;
            Check(double.IsPositiveInfinity(FrameBudget.RemainingMs), "loading should retain module limits");
            FrameBudget.Advance(Time.frameCount, 5, 4, false);
            Check(Near(FrameBudget.RemainingMs, .8), "200 FPS allowance");
            Check(Near(FrameBudget.CreationMs(false, 4), .8) && Near(FrameBudget.CreationMs(true, 4), 1.5)
                && Near(FrameBudget.RemainingMs, .8), "creation headroom must not increase display or unloading time");
            using (var slice = FrameBudget.Enter())
            {
                Stopwatch.Now += ms / 4;
                FrameBudget.Advance(Time.frameCount, 50, 4, false);
                Check(Near(FrameBudget.RemainingMs, .55), "two listen-server roles must share an allowance");
                Check(Near(FrameBudget.CreationMs(true, 1), .75), "catch-up must respect the ceiling and previous work");
                using var nested = FrameBudget.Enter();
                Check(nested.Deadline(4) == ms + FrameBudget.Ticks(.8), "module limit ignored earlier work");
                Stopwatch.Now += ms;
            }
            Check(FrameBudget.RemainingMs == 0, "unfinished work must not receive another slice");
            Check(FrameBudget.CreationMs(true, 4) == 0, "catch-up restarted an exhausted budget");
            FrameBudget.Advance(++Time.frameCount, 40, 4, false);
            double reduced = FrameBudget.RemainingMs;
            Check(reduced > 0 && reduced < .5 && FrameBudget.Busy, "reduce on a hitch");
            FrameBudget.Advance(++Time.frameCount, 5, 4, false);
            Check(FrameBudget.RemainingMs > reduced && FrameBudget.RemainingMs < .6, "recover gradually");
            for (int i = 0; i < 300; ++i) FrameBudget.Advance(++Time.frameCount, 5, 4, false);
            Check(Near(FrameBudget.RemainingMs, .8) && !FrameBudget.Busy, "return to steady cadence");
            int before = Stopwatch.Reads;
            using (new FrameTrace.Budgeted(Phase.SpawnZone))
            {
                using (new FrameTrace.SpawnTimer(Phase.UpdateSpawning))
                    Stopwatch.Now += ms / 4;
                Stopwatch.Now += ms / 4;
            }
            Check(!PerformanceMetrics.Enabled && Stopwatch.Reads == before + 4 &&
                Near(FrameBudget.RemainingMs, .3), "shared timing must work without diagnostics");
            FrameBudget.Advance(++Time.frameCount, 5, .35, false);
            Check(Near(FrameBudget.RemainingMs, .35), "server config change");
            FrameBudget.Advance(++Time.frameCount, 5, 0, false);
            int reads = Stopwatch.Reads;
            new FrameTrace.Budgeted(Phase.SpawnZone).Dispose();
            new FrameTrace.SpawnTimer(Phase.UpdateSpawning).Dispose();
            Check(!FrameBudget.Adaptive && double.IsPositiveInfinity(FrameBudget.RemainingMs) &&
                Stopwatch.Reads == reads, "disabled pacing read a clock");
            FrameBudget.Advance(++Time.frameCount, 33, 4, true);
            Check(Near(FrameBudget.RemainingMs, 4), "dedicated server ceiling");
            FrameBudget.Reset();
            FrameBudget.Advance(++Time.frameCount, 5, 4, true);
            Check(Near(FrameBudget.RemainingMs, 1000d / 60 * .16), "server is independent of display");
            FrameBudget.Advance(++Time.frameCount, double.NaN, 4, true);
            Check(double.IsFinite(FrameBudget.RemainingMs), "invalid interval poisoned pacing");
            FrameBudget.Reset();
            Check(double.IsPositiveInfinity(FrameBudget.RemainingMs), "budget leaked across sessions");
        }
        finally
        {
            FrameBudget.Reset();
            Time.frameCount = initial;
            Stopwatch.Now = clock;
        }
    }
}
