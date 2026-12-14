using System;
using System.Collections.Generic;

namespace AllInOne;

// One owner thread. Manual operations run normally; only automatic work waits for
// the end of this update. Never retain an inventory snapshot across that boundary.
internal sealed class ResourceBatch<TTarget, TKey> where TTarget : class
{
	private readonly HashSet<TKey> manual = new();
	private readonly HashSet<(TTarget, Delegate)> pending = new();
	private List<Work> queued = new(), running = new();
	private bool draining;

	private readonly struct Work(TTarget target, Delegate operation, Action<TTarget, Delegate> invoke)
	{
		public void Run(Predicate<TTarget> active)
		{
			if (active == null || active(target)) invoke(target, operation);
		}
	}

	internal void Manual(TKey key) => manual.Add(key);
	internal bool CanAutomate(TKey key) => !manual.Contains(key);

	internal void Defer<T>(T target, Action<T> operation) where T : TTarget
	{
		if (!pending.Add((target, operation))) return;
		queued.Add(new Work(target, operation, static (value, action) => ((Action<T>)action)((T)value)));
	}

	internal void Flush(Action<Exception> failed, Predicate<TTarget> active = null)
	{
		if (draining) return;
		if (queued.Count == 0) { manual.Clear(); return; }
		draining = true;
		(running, queued) = (queued, running);
		pending.Clear();
		try
		{
			for (int i = 0; i < running.Count; i++)
			{
				try { running[i].Run(active); }
				catch (Exception ex) { failed(ex); }
			}
		}
		finally
		{
			running.Clear();
			manual.Clear();
			draining = false;
		}
	}

	internal void Reset()
	{
		manual.Clear();
		queued.Clear();
		running.Clear();
		pending.Clear();
	}
}

internal static class ResourcePolicy
{
	internal static float Range(float configured, float shared)
	{
		float metres = configured == 0 ? shared : configured;
		return metres > 0 && metres <= 200 ? metres : 0;
	}

	internal static bool Reserve(bool? configured, bool shared) => configured ?? shared;
}
