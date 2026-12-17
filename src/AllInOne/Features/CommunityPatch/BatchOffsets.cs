using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

// Parallel lists follow the append/clear lifecycle of a cell's hidden
// renderers. Do not keep an extra renderer reference per material group.
internal sealed class BatchIndex<T>
{
	private readonly Dictionary<T, int> last = new();
	private readonly List<int> previous = new();

	internal int Last(T owner) => last.TryGetValue(owner, out int index) ? index : -1;
	internal int Previous(int index) => previous[index];
	internal void Add(T owner)
	{
		previous.Add(Last(owner));
		last[owner] = previous.Count - 1;
	}

	internal void Clear()
	{
		last.Clear();
		previous.Clear();
	}
}

// The mesh, material and renderers stay on the caller. Each worker reads the
// same UV snapshot and writes a disjoint interval in the upload buffer.
internal sealed class BatchOffsets
{
	private readonly struct Span(int end, Vector2 offset)
	{
		internal readonly int End = end;
		internal readonly Vector2 Offset = offset;
	}

	private readonly List<Span> spans = new();
	private Vector2[] upload = Array.Empty<Vector2>();
	private bool failed;
	internal void Clear() => spans.Clear();
	internal void Add(int vertexCount, Vector2 delta) =>
		spans.Add(new Span(vertexCount + (spans.Count == 0 ? 0 : spans[spans.Count - 1].End), delta));

	internal Vector2[] Apply(List<Vector2> source, out bool parallel)
	{
		int count = source.Count;
		if (upload.Length < count) upload = new Vector2[Math.Max(count, Math.Min(60000, upload.Length * 2))];
		parallel = false;
		if (!failed && count >= 32768 && CpuWork.TryEnter())
		{
			try
			{
				ParallelApply(source);
				parallel = true;
				return upload;
			}
			catch (Exception)
			{
				failed = true;
				CpuWork.ReportFailure("BuildingBatch.Combine");
			}
			finally { CpuWork.Leave(); }
		}
		Write(source, 0, count);
		return upload;
	}

	private void ParallelApply(List<Vector2> source)
	{
		int jobs = CpuWork.Limit;
		CpuWork.Run(jobs, i => Write(source, i * source.Count / jobs, (i + 1) * source.Count / jobs));
	}

	private void Write(List<Vector2> source, int start, int end)
	{
		foreach (var span in spans)
		{
			if (span.End <= start) continue;
			int limit = Math.Min(span.End, end);
			var delta = span.Offset;
			for (; start < limit; start++) upload[start] = source[start] + delta;
			if (start == end) break;
		}
	}
}
