using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaLog
{
	private static readonly Dictionary<string, float> last = new Dictionary<string, float>();

	internal static void Info(string text)
	{
		Host.Log.LogInfo("IT sea: " + text);
	}

	internal static void Warn(string text)
	{
		Host.Log.LogWarning("IT sea: " + text);
	}

	internal static void Error(string text)
	{
		Host.Log.LogError("IT sea: " + text);
	}

	internal static void Limited(string key, string text)
	{
		if (!last.TryGetValue(key, out var value) || !(Time.realtimeSinceStartup - value < 10f))
		{
			last[key] = Time.realtimeSinceStartup;
			Warn(text);
		}
	}
}
