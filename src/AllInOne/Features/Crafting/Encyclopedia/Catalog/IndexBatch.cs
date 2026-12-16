using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VNEI.Logic;

// Unity prefab access must stay on the main thread. A step is indivisible, so
// even when one prefab exceeds the target we still make progress each frame.
internal sealed class IndexBatch : IDisposable
{
	private readonly IEnumerator<byte> steps;

	internal IndexBatch(IEnumerable<byte> steps) => this.steps = steps.GetEnumerator();

	internal bool Advance(long deadline)
	{
		do
		{
			if (!steps.MoveNext()) return true;
		} while (Stopwatch.GetTimestamp() < deadline);
		return false;
	}

	public void Dispose() => steps.Dispose();
}
