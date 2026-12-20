using UnityEngine;

namespace Common;

public static class GameObjectExtensions
{
	public static RectTransform RectTransform(this GameObject go)
	{
		return go.transform as RectTransform;
	}

	public static T RequireComponent<T>(this GameObject go) where T : Component
	{
		T component = go.GetComponent<T>();
		if (!(component == null))
		{
			return component;
		}
		return go.AddComponent<T>();
	}
}
