using System.Diagnostics;

namespace ValheimCN;

internal static class PerfMeter
{
	private const double WindowSeconds = 10.0;

	private const double ReportUpdateTotalMs = 50.0;

	private const double ReportTranslateTotalMs = 200.0;

	private const double ReportMaxFrameMs = 8.0;

	private static long _winStart = Stopwatch.GetTimestamp();

	private static long _updateTicks;

	private static long _maxFrameTicks;

	private static int _frames;

	private static int _trCalls;

	private static long _trTicks;

	internal const int KindUGui = 0;

	internal const int KindImguiGlobal = 1;

	internal const int KindImguiValue = 2;

	private const int KindCount = 3;

	private static readonly int[] _trKindCalls = new int[3];

	private static readonly long[] _trKindTicks = new long[3];

	internal static long Now => Stopwatch.GetTimestamp();

	internal static void AddTranslate(long startTicks)
	{
		AddTranslate(startTicks, 0);
	}

	internal static void AddTranslate(long startTicks, int kind)
	{
		long num = Stopwatch.GetTimestamp() - startTicks;
		_trCalls++;
		_trTicks += num;
		if (kind >= 0 && kind < 3)
		{
			_trKindCalls[kind]++;
			_trKindTicks[kind] += num;
		}
	}

	internal static void EndFrame(long startTicks)
	{
		long num = Stopwatch.GetTimestamp() - startTicks;
		_updateTicks += num;
		if (num > _maxFrameTicks)
		{
			_maxFrameTicks = num;
		}
		_frames++;
		if (!(Ticks2Ms(Stopwatch.GetTimestamp() - _winStart) < 10000.0))
		{
			double num2 = Ticks2Ms(_updateTicks);
			double num3 = Ticks2Ms(_maxFrameTicks);
			double num4 = Ticks2Ms(_trTicks);
			if (num2 > 50.0 || num3 > 8.0 || num4 > 200.0)
			{
				ValheimCNPlugin.Log(string.Format("[性能] 近{0:F0}s：帧 {1}（Update 合计 {2:F1}ms / 峰值 {3:F2}ms）；翻译 {4} 次合计 {5:F1}ms（uGUI {6} 次/{7:F0}ms｜IMGUI 全局 {8} 次/{9:F0}ms｜值域 {10} 次/{11:F0}ms）", new object[12]
				{
					10.0,
					_frames,
					num2,
					num3,
					_trCalls,
					num4,
					_trKindCalls[0],
					Ticks2Ms(_trKindTicks[0]),
					_trKindCalls[1],
					Ticks2Ms(_trKindTicks[1]),
					_trKindCalls[2],
					Ticks2Ms(_trKindTicks[2])
				}));
			}
			_winStart = Stopwatch.GetTimestamp();
			_updateTicks = 0L;
			_maxFrameTicks = 0L;
			_frames = 0;
			_trCalls = 0;
			_trTicks = 0L;
			for (int i = 0; i < 3; i++)
			{
				_trKindCalls[i] = 0;
				_trKindTicks[i] = 0L;
			}
		}
	}

	private static double Ticks2Ms(long ticks)
	{
		return (double)ticks * 1000.0 / (double)Stopwatch.Frequency;
	}
}
