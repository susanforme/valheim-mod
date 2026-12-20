using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using UnityEngine;

namespace Common;

public static class ConfigChangeDebouncer
{
	private static readonly Dictionary<object, Action> pendingActions = new Dictionary<object, Action>();

	private static readonly Dictionary<object, float> fireAt = new Dictionary<object, float>();

	private static readonly HashSet<object> running = new HashSet<object>();

	public static void Schedule(object key, Action action)
	{
		float num = ((ModContext.ConfigApplyDelay != null) ? ModContext.ConfigApplyDelay.Value : 0f);
		if (num <= 0f)
		{
			action();
			return;
		}
		ThreadingHelper instance = ThreadingHelper.Instance;
		if (!(instance == null))
		{
			pendingActions[key] = action;
			fireAt[key] = Time.realtimeSinceStartup + num;
			if (!running.Contains(key))
			{
				running.Add(key);
				instance.StartCoroutine(Run(key));
			}
		}
	}

	private static IEnumerator Run(object key)
	{
		float value;
		while (fireAt.TryGetValue(key, out value) && Time.realtimeSinceStartup < value)
		{
			yield return null;
		}
		pendingActions.TryGetValue(key, out var value2);
		pendingActions.Remove(key);
		fireAt.Remove(key);
		running.Remove(key);
		value2?.Invoke();
	}
}
