using System;
using System.Threading;
using System.Threading.Tasks;

namespace AllInOne.CommunityPatch;

// The terrain builder and the save thread must never wait on each other's
// workers. Keep the normal serial path available even during a busy save.
internal static class CpuWork
{
	internal static readonly int Limit = Math.Max(1, Math.Min(4, Environment.ProcessorCount - 1));
	private static int busy;
	internal static bool TryEnter() => Limit > 1 && Interlocked.CompareExchange(ref busy, 1, 0) == 0;
	internal static void Leave() => Volatile.Write(ref busy, 0);

	internal static void ReportFailure(string method) =>
		AllInOnePlugin.Log.LogWarning(string.Format("Parallel processing failed in {0}. Continuing with the original serial calculation.", method));

	internal static void Run(int jobs, Action<int> run) =>
		Parallel.For(0, jobs, new ParallelOptions { MaxDegreeOfParallelism = Limit, TaskScheduler = TaskScheduler.Default }, run);
}
