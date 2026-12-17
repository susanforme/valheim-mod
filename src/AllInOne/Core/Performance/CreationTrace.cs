using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AllInOne;

// One snapshot per near/distant peak. Never mix the most expensive Awake
// from one prefab with the Instantiate duration of another in the same pass.
internal struct CreationTrace
{
	internal long FirstAwake, LastAwake, BeforeAwake, AfterAwake;
	internal long Start, Lookup, Instantiate, View, Tree, Piece, Wear, Physics;
	internal int Session, Hash;
	private ulong cycles;
	private static bool supported = Environment.OSVersion.Platform == PlatformID.Win32NT;

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentThread();

	[DllImport("kernel32.dll")]
	private static extern bool QueryThreadCycleTime(IntPtr thread, out ulong value);

	internal static ulong ReadCycles()
	{
		if (!supported) return 0;
		try
		{
			if (QueryThreadCycleTime(GetCurrentThread(), out var value)) return value;
		}
		catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { }
		supported = false;
		return 0;
	}

	internal static CreationTrace Begin()
	{
		int session = PerformanceMetrics.Session;
		if (session == 0) return default;
		return new CreationTrace { Session = session, cycles = ReadCycles(), Start = Stopwatch.GetTimestamp() };
	}

	internal void SetWindow(long start, long end)
	{
		bool timed = FirstAwake >= start && LastAwake >= FirstAwake && LastAwake <= end;
		BeforeAwake = timed ? FirstAwake - start : -1;
		AfterAwake = timed ? end - LastAwake : -1;
	}

	internal bool Finish(Phase phase, long elapsed = -1)
	{
		if (Session == 0 || Session != PerformanceMetrics.Session || !FrameTrace.Record(phase, Start, elapsed)) return false;
		ulong end = cycles == 0 ? 0 : ReadCycles();
		cycles = end > cycles ? end - cycles : 0;
		FrameTrace.Creation(phase, this);
		return true;
	}

	internal readonly void Append(StringBuilder text, Phase phase, double ms)
	{
		if (Session == 0) return;
		text.Append(Loc.T("CommunityPatch.perf.creation", phase, Lookup * ms, Instantiate * ms,
			View * ms, Tree * ms, Piece * ms, Wear * ms, Physics * ms));
		if (cycles != 0) text.Append(Loc.T("CommunityPatch.perf.cycles", cycles));
		if (FirstAwake > 0 && BeforeAwake >= 0)
			text.Append(Loc.T("CommunityPatch.perf.cloneWindow", phase, BeforeAwake * ms, AfterAwake * ms));
	}
}
