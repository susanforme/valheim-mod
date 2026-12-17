using System;
using System.Diagnostics;
using UnityEngine;

namespace AllInOne;

// Client diagnostics only. A Unity timing arrives several frames late and
// cannot be assigned to the current frame or added to an inclusive phase.
internal static class RenderTimings
{
	private static readonly FrameTiming[] latest = new FrameTiming[1];
	private static readonly Phase[] phases = { Phase.MonoFixed, Phase.MonoUpdate, Phase.MonoLate,
		Phase.ZoneUpdate, Phase.NetUpdate, Phase.ClutterLate, Phase.AutoPickup, Phase.AllInOneUpdate, Phase.AllInOneLateUpdate,
		Phase.BuildingWear, Phase.BaseAI, Phase.CharacterFixed, Phase.SyncFixed, Phase.EffectAreaFixed, Phase.InstanceDraw, Phase.Lights };
	private static readonly long[] totals = new long[phases.Length];
	private static int collections;
	private static int frames, samples, gpuSamples, lastFrame;
	private static FrameIntervals intervals;
	private static int peakFrame;
	private static double interval, cpu, main, render, wait, gpu;
	private static ulong timestamp;
	private static bool active, focused, supported;

	internal static void Reset()
	{
		active = false;
		timestamp = 0;
		intervals = null;
		ClearWindow();
	}

	private static void ClearWindow()
	{
		Array.Clear(totals, 0, totals.Length);
		frames = samples = gpuSamples = 0;
		intervals?.Clear();
		peakFrame = 0;
		interval = cpu = main = render = wait = gpu = 0;
	}

	// Only read the completed frame. Early FixedUpdate work can already
	// have been recorded for the next one when our Update callback runs.
	internal static void Accumulate(int frame, FrameTrace.Sample[] completed)
	{
		if (!active || !focused || frame != lastFrame) return;
		for (int i = 0; i < phases.Length; ++i) totals[i] += completed[(int)phases[i]].Total;
	}

	internal static void Poll(bool playing)
	{
		if (!playing || Settings.Dedicated || !PerformanceMetrics.Enabled)
		{
			if (active) Reset();
			return;
		}
		int frame = Time.frameCount;
		if (active && lastFrame == frame) return;
		bool foreground = Application.isFocused;
		if (!active || focused != foreground || unchecked(frame - lastFrame) != 1)
		{
			Reset();
			active = true;
			collections = GC.CollectionCount(0);
			focused = foreground;
			lastFrame = frame;
			supported = foreground && FrameTimingManager.IsFeatureEnabled();
			AllInOnePlugin.Log.LogDebug(string.Format("Rendering state  Focused={0}  VSync={1}  Target FPS={2}  Unity timing capture={3}", focused,
				QualitySettings.vSyncCount, Application.targetFrameRate, supported));
			return;
		}
		lastFrame = frame;
		if (!focused) return;
		float seconds = Time.unscaledDeltaTime;
		if (!(seconds > 0 && seconds < float.PositiveInfinity)) return;
		interval += seconds;
		intervals ??= new FrameIntervals();
		if (seconds * 1000d > intervals.Peak) peakFrame = frame - 1;
		intervals.Add(seconds, false);
		// Discard stale data when returning to the foreground. Request one
		// sample every eight frames, reading the previous request first.
		if (++frames % 8 == 0 && supported)
		{
			if (FrameTimingManager.GetLatestTimings(1, latest) != 0)
			{
				var t = latest[0];
				if (frames > 8 && t.frameStartTimestamp > timestamp && t.cpuFrameTime > 0 &&
					t.cpuFrameTime < double.PositiveInfinity)
				{
					++samples;
					cpu += t.cpuFrameTime;
					main += t.cpuMainThreadFrameTime;
					render += t.cpuRenderThreadFrameTime;
					wait += t.cpuMainThreadPresentWaitTime;
					if (t.gpuFrameTime > 0 && t.gpuFrameTime < double.PositiveInfinity)
					{
						++gpuSamples;
						gpu += t.gpuFrameTime;
					}
				}
				timestamp = t.frameStartTimestamp;
			}
			FrameTimingManager.CaptureFrameTimings();
		}
		if (interval < 10) return;
		// Count actual foreground Unity intervals, independent of the GPU
		// timing API, background windows and driver-generated frames.
		var distribution = string.Format("Unity frames {0}–{1} P50/P95/P99 {2:F2}/{3:F2}/{4:F2} ms, peak {5:F2} ms at frame {6}. Frames over 25/50/100 ms {7}/{8}/{9}.", frame - frames, frame - 1,
			intervals.Percentile(50), intervals.Percentile(95), intervals.P99, intervals.Peak,
			peakFrame, intervals.Long, intervals.Over50, intervals.Over100);
		string timings = samples > 0 ? string.Format("CPU samples {0}, average frame interval {1:F2} ms, main thread {2:F2} ms, render thread {3:F2} ms, main thread present wait {4:F2} ms. ", samples,
			cpu / samples, main / samples, render / samples, wait / samples) : "";
		string graphics = gpuSamples > 0 ? string.Format("Valid GPU samples {0}, average {1:F2} ms.", gpuSamples, gpu / gpuSamples)
			: "GPU timing unavailable.";
		AllInOnePlugin.Log.LogDebug(string.Format("Foreground frame rate  Unity averaged {0:F1} FPS, VSync={1}, target FPS={2}. {3}{4}", frames / interval,
			QualitySettings.vSyncCount, Application.targetFrameRate, timings, graphics) + " " + distribution);
		double ms = 1000d / (Stopwatch.Frequency * (double)frames);
		int count = GC.CollectionCount(0);
		AllInOnePlugin.Log.LogDebug(string.Format("{0:HH:mm:ss.fff} over {1} foreground frames, GC0 delta {2}, mean time per frame (ms)  MonoFixed={3:F3}  MonoUpdate={4:F3}  MonoLate={5:F3}  ZoneUpdate={6:F3}  NetUpdate={7:F3}  ClutterLate={8:F3}  AutoPickup={9:F3}  AllInOneUpdate={10:F3}  AllInOneLateUpdate={11:F3}  BuildingWear={12:F3}  BaseAI={13:F3}  CharacterFixed={14:F3}  SyncFixed={15:F3}  EffectAreaFixed={16:F3}  InstanceDraw={17:F3}  Lights={18:F3}", DateTime.Now, frames, count - collections,
			totals[0] * ms, totals[1] * ms, totals[2] * ms, totals[3] * ms, totals[4] * ms,
			totals[5] * ms, totals[6] * ms, totals[7] * ms, totals[8] * ms, totals[9] * ms,
			totals[10] * ms, totals[11] * ms, totals[12] * ms, totals[13] * ms, totals[14] * ms, totals[15] * ms));
		collections = count;
		ClearWindow();
	}
}
