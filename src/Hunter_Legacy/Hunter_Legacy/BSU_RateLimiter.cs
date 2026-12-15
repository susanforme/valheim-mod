using System.Collections.Generic;
using UnityEngine;

namespace Hunter_Legacy;

internal static class BSU_RateLimiter
{
	private static readonly Dictionary<string, float> _lastStart = new Dictionary<string, float>();
	private static readonly Dictionary<string, float> _lockUntil = new Dictionary<string, float>();
	private static string Key(Humanoid h, string prefab)
	{
		return string.Format("{0}:{1}", h ? h.GetInstanceID() : 0, prefab ?? "");
	}

	public static bool IsLocked(Humanoid h, string prefab)
	{
		string key = Key(h, prefab);
		if (_lockUntil.TryGetValue(key, out var value))
		{
			return Time.time < value;
		}
		return false;
	}

	public static float GetLastStart(Humanoid h, string prefab)
	{
		string key = Key(h, prefab);
		if (!_lastStart.TryGetValue(key, out var value))
		{
			return -999f;
		}
		return value;
	}

	public static void MarkStartedAndLock(Humanoid h, string prefab, float cooldown)
	{
		string key = Key(h, prefab);
		float time = Time.time;
		_lastStart[key] = time;
		_lockUntil[key] = time + Mathf.Max(0.1f, cooldown);
	}
}
