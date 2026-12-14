using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class PebbleClear : MonoBehaviour
{
	[HarmonyPatch(typeof(InstanceRenderer), "AddInstance", new Type[]
	{
		typeof(Vector3),
		typeof(Quaternion),
		typeof(float)
	})]
	private static class InstanceRenderer_AddInstance_Patch
	{
		private static bool Prefix(InstanceRenderer __instance, Vector3 pos)
		{
			return !IsCleared(__instance, pos);
		}
	}

	internal const string PrefabName = "mm_pebble_clear";

	private const string PebbleClutter = "instanced_small_rock1";

	private const string RadiusKey = SaveKeys.HoePebbleRadius;

	private static readonly List<PebbleClear> All = new List<PebbleClear>();

	private static GameObject _prefab;

	private static GameObject _root;

	private Vector3 _center;

	private float _radius;

	private bool _active;

	internal static void Register(ZNetScene scene)
	{
		if (!(scene == null))
		{
			if (_prefab == null)
			{
				_root = new GameObject("MyDirtyHoe_PebbleClear");
				_root.hideFlags = HideFlags.HideInHierarchy;
				UnityEngine.Object.DontDestroyOnLoad(_root);
				_root.SetActive(value: false);
				_prefab = new GameObject("mm_pebble_clear");
				_prefab.transform.SetParent(_root.transform, worldPositionStays: false);
				_prefab.AddComponent<ZNetView>().m_persistent = true;
				_prefab.AddComponent<PebbleClear>();
			}
			int stableHashCode = "mm_pebble_clear".GetStableHashCode();
			if (!scene.m_namedPrefabs.ContainsKey(stableHashCode))
			{
				scene.m_prefabs.Add(_prefab);
				scene.m_namedPrefabs.Add(stableHashCode, _prefab);
			}
		}
	}

	internal static bool Clear(Vector3 center, float radius)
	{
		if (_prefab == null || ZNetScene.instance == null || radius <= 0f)
		{
			return true;
		}
		if (!PrivateArea.CheckAccess(center, 0f, flash: false))
		{
			return false;
		}
		foreach (PebbleClear item in All)
		{
			if (FlatDistance(item._center, center) + radius <= item._radius)
			{
				return true;
			}
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(_prefab, center, Quaternion.identity);
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component == null || !component.IsValid())
		{
			return true;
		}
		component.GetZDO().Set(SaveKeys.HoePebbleRadius, radius);
		gameObject.GetComponent<PebbleClear>().Activate(radius);
		return true;
	}

	internal static int RemoveIn(Vector3 center, float radius, bool square)
	{
		int num = 0;
		for (int num2 = All.Count - 1; num2 >= 0; num2--)
		{
			PebbleClear pebbleClear = All[num2];
			float num3 = Mathf.Abs(pebbleClear._center.x - center.x);
			float num4 = Mathf.Abs(pebbleClear._center.z - center.z);
			if (square ? (new Vector2(Mathf.Max(num3 - radius, 0f), Mathf.Max(num4 - radius, 0f)).magnitude < pebbleClear._radius) : (new Vector2(num3, num4).magnitude < pebbleClear._radius + radius))
			{
				ZNetView component = pebbleClear.GetComponent<ZNetView>();
				if (!(component == null) && component.IsValid())
				{
					if (!component.IsOwner())
					{
						component.ClaimOwnership();
					}
					component.Destroy();
					num++;
				}
			}
		}
		return num;
	}

	private void Awake()
	{
		ZNetView component = GetComponent<ZNetView>();
		if (component != null && component.IsValid())
		{
			Activate(component.GetZDO().GetFloat(SaveKeys.HoePebbleRadius));
		}
	}

	private void Activate(float radius)
	{
		if (!_active && !(radius <= 0f))
		{
			_active = true;
			_center = base.transform.position;
			_radius = radius;
			All.Add(this);
			ResetGrass();
		}
	}

	private void OnDestroy()
	{
		if (_active)
		{
			All.Remove(this);
			ResetGrass();
		}
	}

	private void ResetGrass()
	{
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(_center, _radius);
		}
	}

	private static float FlatDistance(Vector3 a, Vector3 b)
	{
		a.y = b.y;
		return Vector3.Distance(a, b);
	}

	private static bool IsCleared(InstanceRenderer renderer, Vector3 pos)
	{
		if (All.Count == 0)
		{
			return false;
		}
		bool flag = false;
		foreach (PebbleClear item in All)
		{
			if (FlatDistance(item._center, pos) < item._radius)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			return renderer.name.StartsWith("instanced_small_rock1", StringComparison.Ordinal);
		}
		return false;
	}
}
