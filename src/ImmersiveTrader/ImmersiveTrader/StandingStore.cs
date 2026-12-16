using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal sealed class StandingStore
{
	internal readonly object Sync = new object();

	internal Dictionary<string, Standing> Table = new Dictionary<string, Standing>(StringComparer.Ordinal);

	private readonly Func<string> path;

	private readonly int maximum;

	private bool loaded;

	internal Action<int, bool>? OnLoaded;

	internal StandingStore(Func<string> path, int maximum)
	{
		this.path = path;
		this.maximum = maximum;
	}

	internal void Reload()
	{
		lock (Sync)
		{
			Table = new Dictionary<string, Standing>(StringComparer.Ordinal);
			loaded = false;
		}
	}

	internal void EnsureLoaded()
	{
		lock (Sync)
		{
			if (loaded) return;
			string[] lines = StateFile.ReadLines(path());
			Table = StandingMerge.Parse(lines, maximum);
			loaded = true;
			OnLoaded?.Invoke(lines.Length, !WorldStore.Ready());
		}
	}

	internal void Write(string key, int epoch, int points)
	{
		lock (Sync)
		{
			EnsureLoaded();
			Table.TryGetValue(key, out Standing value);
			if (value == null || value.Epoch != epoch || value.Points != points)
			{
				string text = path();
				if ((value?.Epoch ?? 0) != epoch && epoch > 0)
				{
					StateFile.Append(text, StandingMerge.EpochLine(key, epoch));
				}
				StateFile.Append(text, StandingMerge.Line(key, points));
				Table[key] = new Standing
				{
					Epoch = epoch,
					Points = points
				};
			}
		}
	}

	internal bool HoldsNothing()
	{
		lock (Sync)
		{
			EnsureLoaded();
			return !Table.Values.Any((Standing s) => s.Points > 0);
		}
	}
}
