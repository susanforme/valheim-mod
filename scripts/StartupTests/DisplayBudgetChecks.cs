using AllInOne.CommunityPatch.Client;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class DisplayBudgetChecks
{
    internal static void Run()
    {
        int previousFrame = Time.frameCount;
        long? previousClock = Stopwatch.Now;
        bool dedicated = Settings.Dedicated;
        static void Check(bool value, string name)
        {
            if (!value) throw new Exception("Display budget: " + name);
        }

        FrameBudget.Reset();
        DisplayWork.Reset();
        try
        {
            Settings.Dedicated = false;
            Stopwatch.Now = FrameBudget.Ticks(100);
            var tiles = new TileBudget();
            int? wait = null;
            for (int i = 0; i <= 4; i++)
            {
                int now = Time.frameCount = 120 + i;
                FrameBudget.Advance(now, 16, 1, false);
                using (var visual = FrameBudget.Enter())
                {
                    long deadline = DisplayWork.Deadline(visual);
                    Check(deadline == visual.Start + FrameBudget.Ticks(1), "local cap missed tighter dynamic budget");
                    if (i == 0)
                    {
                        Check(DisplayWork.GrassSlots(visual, deadline, 8) == 8, "forced grass count");
                        Check(DisplayWork.GrassGenerated(8, deadline) == 7, "grass slot accounting");
                        Check(DisplayWork.GrassGenerated(1, deadline) == 0, "ordinary grass generates one");
                        Check(DisplayWork.AllowLod(deadline, true), "first distant tile");
                    }
                    Stopwatch.Now += FrameBudget.Ticks(2);
                    Check(DisplayWork.MayStart(deadline, true) && !DisplayWork.MayStart(deadline, false),
                        "single mandatory building group, no second group");
                    if (i == 0) Check(DisplayWork.GrassGenerated(7, deadline) == 0, "grass ran past deadline");
                }
                using (var later = FrameBudget.Enter())
                {
                    long deadline = DisplayWork.Deadline(later);
                    int slots = DisplayWork.GrassSlots(later, deadline, 8);
                    Check(slots == (i == 4 ? 1 : 0), "grass starvation protection");
                    Check(DisplayWork.AllowLod(deadline, true) == (i == 4), "LOD starvation protection");
                    if (slots > 0) Check(DisplayWork.GrassGenerated(slots, deadline) == 0, "grass guarantee exceeded");
                    Check(!DisplayWork.AllowLod(deadline, false), "LOD guarantee exceeded");
                }
                int reads = Stopwatch.Reads;
                Check(!DisplayWork.WaitForPaint(now, true, true, ref wait), "near paint delayed");
                Check(!DisplayWork.WaitForPaint(now, false, false, ref wait), "collision delayed");
                Check(Stopwatch.Reads == reads, "non-optional terrain queried clock");
                Check(DisplayWork.WaitForPaint(now, true, false, ref wait) == (i < 4), "paint retry window");
                if (i == 4)
                    Check(tiles.Allow(now, 1, false, ref wait) && wait == null, "paint retry did not clear wait");
            }
            Settings.Dedicated = true;
            Check(!DisplayWork.WaitForPaint(Time.frameCount, true, false, ref wait) && wait == null,
                "headless server used client display budget");
            Settings.Dedicated = false;
            FrameBudget.Advance(++Time.frameCount, 16, 0, false);
            Check(!DisplayWork.WaitForPaint(Time.frameCount, true, false, ref wait) && wait == null,
                "disabled budget delayed paint");
            Console.WriteLine("Shared visual deadlines, grass/LOD progress, collision and server bypass passed.");
        }
        finally
        {
            FrameBudget.Reset();
            DisplayWork.Reset();
            Time.frameCount = previousFrame;
            Stopwatch.Now = previousClock;
            Settings.Dedicated = dedicated;
        }
    }
}
