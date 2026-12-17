using UnityEngine;

namespace UnityEngine
{
    static class Application
    {
        internal static bool isFocused;
        internal static int targetFrameRate = -1;
    }

    static class QualitySettings { internal static int vSyncCount = 1; }

    struct FrameTiming
    {
        internal ulong frameStartTimestamp;
        internal double cpuFrameTime, cpuMainThreadFrameTime, cpuRenderThreadFrameTime;
        internal double cpuMainThreadPresentWaitTime, gpuFrameTime;
    }

    static class FrameTimingManager
    {
        internal static int Requests;
        internal static bool Enabled;
        internal static FrameTiming Current;
        internal static bool IsFeatureEnabled() => Enabled;
        internal static void CaptureFrameTimings() => ++Requests;
        internal static uint GetLatestTimings(uint count, FrameTiming[] data)
        {
            data[0] = Current;
            return 1;
        }
    }
}

namespace AllInOne
{
    static class RenderTimingChecks
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        internal static void Run()
        {
            var log = AllInOnePlugin.Log;
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            int before = log.DebugCount;
            Time.unscaledDeltaTime = .25f;
            Application.isFocused = true;
            Settings.Dedicated = true;
            RenderTimings.Poll(true);
            Settings.Dedicated = false;
            RenderTimings.Poll(false);
            Check(log.DebugCount == before, "sampling on server or while loading");
            void Advance(int frames)
            {
                for (int i = 0; i < frames; ++i)
                {
                    ++Time.frameCount;
                    RenderTimings.Poll(true);
                    RenderTimings.Poll(true);
                }
            }
            Advance(41);
            Check(FrameTimingManager.Requests == 0 && log.DebugCount == before + 3 &&
                log.Debug[^2].Contains(Loc.T("CommunityPatch.perf.noGpuTime")), "unsupported GPU timing");
            Application.isFocused = false;
            Advance(50);
            Check(log.DebugCount == before + 4, "background frame averages");
            Application.isFocused = FrameTimingManager.Enabled = true;
            FrameTimingManager.Current = new FrameTiming { frameStartTimestamp = 1, cpuFrameTime = 11,
                cpuMainThreadFrameTime = 8, cpuRenderThreadFrameTime = 7, cpuMainThreadPresentWaitTime = 1, gpuFrameTime = 91 };
            Advance(9);
            FrameTimingManager.Current.frameStartTimestamp++;
            FrameTimingManager.Current.gpuFrameTime = 0;
            Advance(8);
            FrameTimingManager.Current.frameStartTimestamp++;
            FrameTimingManager.Current.gpuFrameTime = 6;
            var samples = new FrameTrace.Sample[Enum.GetValues<Phase>().Length];
            samples[(int)Phase.MonoFixed].Total = Stopwatch.Frequency / 25;
            samples[(int)Phase.BaseAI].Total = Stopwatch.Frequency / 5;
            samples[(int)Phase.InstanceDraw].Total = Stopwatch.Frequency / 10;
            RenderTimings.Accumulate(Time.frameCount, samples);
            Advance(24);
            Check(FrameTimingManager.Requests == 5 && log.Debug[^2].Contains(Loc.T("CommunityPatch.perf.gpuTime", 1, 6d)) &&
                log.Debug[^2].Contains(Loc.T("CommunityPatch.perf.cpuTimes", 2, 11d, 8d, 7d, 1d)) &&
                log.Debug.Last().Contains("MonoFixed=" + 1d.ToString("F3")) &&
                log.Debug.Last().Contains("BaseAI=" + 5d.ToString("F3")) &&
                log.Debug.Last().Contains("InstanceDraw=" + 2.5d.ToString("F3")), "stale, zero or repeated timings counted");
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
            int messages = log.DebugCount;
            Advance(42);
            Check(log.DebugCount == messages && FrameTimingManager.Requests == 5, "sampling after stopping debug");
            Time.frameCount = 0;
            Time.unscaledDeltaTime = 0;
            Application.isFocused = FrameTimingManager.Enabled = false;
        }
    }
}
