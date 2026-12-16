using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class CampFootprint : MonoBehaviour
{
	[HarmonyPatch(typeof(ClutterSystem), "GetGroundInfo")]
	internal static class NoGrassPatch
	{
		private static void Postfix(Vector3 p, ref bool __result)
		{
			if (__result && Covers(p.x, p.z))
			{
				__result = false;
			}
		}
	}

	private const float Cell = 0.5f;

	private static readonly Dictionary<long, int> Covered = new Dictionary<long, int>();

	private readonly HashSet<long> _mine = new HashSet<long>();

	private Vector3 _centre;

	private float _radius;

	private static long Key(int x, int z)
	{
		return ((long)x << 32) | (uint)z;
	}

	internal static bool Covers(float x, float z)
	{
		if (Covered.Count > 0)
		{
			return Covered.ContainsKey(Key(Mathf.FloorToInt(x / 0.5f), Mathf.FloorToInt(z / 0.5f)));
		}
		return false;
	}

	internal void Take(GameObject built, string traderId)
	{
		Forget();
		Bounds bounds = default;
		bool flag = false;
		Collider[] componentsInChildren = built.GetComponentsInChildren<Collider>(includeInactive: false);
		foreach (Collider collider in componentsInChildren)
		{
			if (collider == null || !collider.enabled || collider.isTrigger)
			{
				continue;
			}
			Bounds bounds2 = collider.bounds;
			if (bounds2.size.x > 150f || bounds2.size.z > 150f)
			{
				continue;
			}
			if (!flag)
			{
				bounds = bounds2;
				flag = true;
			}
			else
			{
				bounds.Encapsulate(bounds2);
			}
			int num = Mathf.FloorToInt(bounds2.min.x / 0.5f);
			int num2 = Mathf.FloorToInt(bounds2.max.x / 0.5f);
			int num3 = Mathf.FloorToInt(bounds2.min.z / 0.5f);
			int num4 = Mathf.FloorToInt(bounds2.max.z / 0.5f);
			for (int j = num; j <= num2; j++)
			{
				for (int k = num3; k <= num4; k++)
				{
					Ray ray = new Ray(new Vector3(((float)j + 0.5f) * 0.5f, bounds2.max.y + 1f, ((float)k + 0.5f) * 0.5f), Vector3.down);
					if (!collider.Raycast(ray, out var _, bounds2.size.y + 2f))
					{
						continue;
					}
					for (int l = -1; l <= 1; l++)
					{
						for (int m = -1; m <= 1; m++)
						{
							_mine.Add(Key(j + l, k + m));
						}
					}
				}
			}
		}
		if (!flag)
		{
			return;
		}
		foreach (long item in _mine)
		{
			Covered[item] = ((!Covered.TryGetValue(item, out var value)) ? 1 : (value + 1));
		}
		_centre = bounds.center;
		_radius = new Vector2(bounds.extents.x, bounds.extents.z).magnitude + 2f;
		Regrow();
		Plugin.Log.LogDebug($"Camp {traderId}: no grass under the buildings ({(float)_mine.Count * 0.5f * 0.5f:0} m2).");
	}

	private void Forget()
	{
		if (_mine.Count == 0)
		{
			return;
		}
		foreach (long item in _mine)
		{
			if (Covered.TryGetValue(item, out var value))
			{
				if (value <= 1)
				{
					Covered.Remove(item);
				}
				else
				{
					Covered[item] = value - 1;
				}
			}
		}
		_mine.Clear();
		Regrow();
	}

	private void Regrow()
	{
		try
		{
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(_centre, _radius);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug("The grass could not be drawn anew: " + ex.Message);
		}
	}

	private void OnDestroy()
	{
		Forget();
	}
}
