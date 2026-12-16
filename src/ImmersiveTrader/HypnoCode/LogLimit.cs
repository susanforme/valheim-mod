using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace HypnoCode;

internal static class LogLimit
{
	private sealed class Seen
	{
		public float Next = float.MinValue;

		public int Skipped;
	}

	private const float Every = 10f;

	private static readonly Dictionary<string, Seen> State = new Dictionary<string, Seen>();

	internal static void Warn(ManualLogSource log, string key, string message)
	{
		if (log != null)
		{
			float unscaledTime = Time.unscaledTime;
			if (!State.TryGetValue(key, out var value))
			{
				value = (State[key] = new Seen());
			}
			if (unscaledTime < value.Next)
			{
				value.Skipped++;
				return;
			}
			log.LogWarning((value.Skipped > 0) ? (message + " (and " + value.Skipped + " more times in the last " + 10f.ToString("0") + " s)") : message);
			value.Next = unscaledTime + 10f;
			value.Skipped = 0;
		}
	}
}
