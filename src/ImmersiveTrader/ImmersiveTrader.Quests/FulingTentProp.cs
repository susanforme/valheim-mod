using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class FulingTentProp
{
	private static readonly string[] Parts = new string[28]
	{
		"goblin_pole_small|-0.879 0.533 3.460|0.08 0.703 0.08 0.703|1 1 1", "goblin_pole_small|0.921 0.533 4.890|0.06 0.527 -0.096 -0.843|1 1 1", "goblin_roof_45d|-2.000 2.963 0.000|0 0.707 0 -0.707|1 1 1", "goblin_roof_45d|0.000 3.213 -2.190|0 1 0 0|1 1 1", "goblin_roof_45d|0.000 3.478 2.445|0.169 0 0 -0.986|1 1 1", "goblin_roof_45d|2.000 3.083 0.000|0 0.704 0 0.71|1 1 1", "goblin_roof_45d_corner|-2.039 2.983 2.000|0 0 0 1|1 1 1", "goblin_roof_45d_corner|-2.000 3.048 -2.000|0 0.71 0 -0.704|1 1 1", "goblin_roof_45d_corner|2.000 3.063 -2.000|0 1 0 0|1 1 1", "goblin_roof_45d_corner|2.000 2.933 2.000|0 0.707 0 0.707|1 1 1",
		"goblin_roof_cap|0.000 3.733 0.000|0 0.707 0 -0.707|1 1 1", "goblin_woodwall_1m|-2.470 1.343 -1.290|0 0.924 0 -0.383|1 1 1", "goblin_woodwall_1m|-2.353 1.381 1.401|-0.073 0.377 -0.086 -0.919|1 1 1", "goblin_woodwall_1m|-1.809 1.343 -1.970|0.13 -0.883 0.212 0.398|1 1 1", "goblin_woodwall_1m|-1.683 1.253 2.031|0.17 -0.395 0.066 0.901|1 1 1", "goblin_woodwall_1m|-1.179 1.343 -2.640|-0.047 0.885 -0.24 -0.397|1 1 1", "goblin_woodwall_1m|-1.003 1.381 2.691|0.163 -0.392 0.039 0.904|1 1 1", "goblin_woodwall_1m|1.524 1.381 -2.701|-0.026 -0.909 0.145 -0.39|1 1 1", "goblin_woodwall_1m|1.581 1.381 2.714|0.084 0.385 -0.026 0.919|1 1 1", "goblin_woodwall_1m|2.204 1.381 -2.041|0.052 0.914 -0.101 0.389|1 1 1",
		"goblin_woodwall_1m|2.211 1.381 2.043|0 0.383 0 0.924|1 1 1", "goblin_woodwall_1m|2.681 -0.037 -1.570|0.052 0.914 -0.101 0.389|1 1 1", "goblin_woodwall_1m|2.872 1.173 1.363|0.123 0.374 -0.032 0.919|1 1 1", "goblin_woodwall_1m|2.874 1.381 -1.411|0.137 0.902 -0.078 0.401|1 1 1", "goblin_woodwall_2m|-2.809 1.033 0.000|-0.052 0.705 -0.052 -0.705|1 1 1", "goblin_woodwall_2m|0.191 1.163 -3.000|0.143 0 0 -0.99|1 1 1", "goblin_woodwall_2m|3.191 0.953 0.000|-0.052 -0.705 -0.052 0.705|1 1 1", "wood_wall_log|4.081 1.205 2.280|0 0.834 0 -0.552|1 1 1"
	};

	private const float BonfireDistance = 6.5f;

	private static readonly List<GameObject> Spawned = new List<GameObject>();

	private const float LowerPiece = 0.6f;

	private const float RoofCover = 0.35f;

	internal static GameObject Spawn(Vector3 position, float yaw)
	{
		if (ZNetScene.instance == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject("RnR Fuling tent");
		gameObject.transform.position = position;
		gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
		ZNetView.m_forceDisableInit = true;
		try
		{
			string[] parts = Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				string[] array = parts[i].Split('|');
				GameObject prefab = ZNetScene.instance.GetPrefab(array[0]);
				if (!(prefab == null))
				{
					float[] array2 = N(array[1]);
					float[] array3 = N(array[2]);
					float[] array4 = N(array[3]);
					GameObject gameObject2 = Object.Instantiate(prefab, gameObject.transform, worldPositionStays: false);
					gameObject2.transform.localPosition = new Vector3(array2[0], array2[1], array2[2]);
					gameObject2.transform.localRotation = new Quaternion(array3[0], array3[1], array3[2], array3[3]);
					gameObject2.transform.localScale = new Vector3(array4[0], array4[1], array4[2]);
					FulingTentPart fulingTentPart = gameObject2.AddComponent<FulingTentPart>();
					fulingTentPart.At = gameObject2.transform.localPosition;
					if (array[0].StartsWith("goblin_woodwall"))
					{
						fulingTentPart.Along = Vector3.right;
						fulingTentPart.Half = (array[0].EndsWith("_2m") ? 1f : 0.5f);
					}
					else if (array[0] == "wood_wall_log")
					{
						fulingTentPart.Along = Vector3.forward;
						fulingTentPart.Half = 1f;
					}
				}
			}
			GameObject prefab2 = ZNetScene.instance.GetPrefab("bonfire");
			if (prefab2 != null)
			{
				GameObject gameObject3 = Object.Instantiate(prefab2, gameObject.transform, worldPositionStays: false);
				gameObject3.name = "bonfire";
				gameObject3.transform.localPosition = new Vector3(0f, 0f, 6.5f);
				gameObject3.transform.localRotation = Quaternion.identity;
				Vector3 position2 = new Vector3(position.x, position.y, position.z) + gameObject.transform.rotation * new Vector3(0f, 0f, 6.5f);
				gameObject3.transform.position = position2;
				Burn(gameObject3);
			}
		}
		finally
		{
			ZNetView.m_forceDisableInit = false;
		}
		WearNTear[] componentsInChildren = gameObject.GetComponentsInChildren<WearNTear>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		Destructible[] componentsInChildren2 = gameObject.GetComponentsInChildren<Destructible>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Piece[] componentsInChildren3 = gameObject.GetComponentsInChildren<Piece>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren3[i]);
		}
		ZNetView[] componentsInChildren4 = gameObject.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren4[i]);
		}
		if (!Snap(gameObject, position))
		{
			Object.Destroy(gameObject);
			return null;
		}
		Spawned.Add(gameObject);
		return gameObject;
	}

	internal static bool Snap(GameObject root, Vector3 position)
	{
		if (root == null || ZoneSystem.instance == null)
		{
			return false;
		}
		int num = 0;
		for (int i = -3; i <= 3; i++)
		{
			for (int j = -3; j <= 3; j++)
			{
				if (ZoneSystem.instance.GetGroundHeight(position + root.transform.rotation * new Vector3((float)i * 1.1f, 0f, (float)j * 1.1f), out var _))
				{
					num++;
				}
			}
		}
		if (num < 30)
		{
			return false;
		}
		FulingTentPart[] componentsInChildren = root.GetComponentsInChildren<FulingTentPart>(includeInactive: true);
		FulingTentPart[] array = componentsInChildren;
		foreach (FulingTentPart fulingTentPart in array)
		{
			fulingTentPart.transform.localPosition = fulingTentPart.At;
		}
		List<FulingTentPart> list = new List<FulingTentPart>();
		List<float> bottom = new List<float>();
		List<float> under = new List<float>();
		array = componentsInChildren;
		foreach (FulingTentPart fulingTentPart2 in array)
		{
			if (fulingTentPart2.Half <= 0f)
			{
				continue;
			}
			float num2 = float.MaxValue;
			Renderer[] componentsInChildren2 = fulingTentPart2.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren2)
			{
				if (!(renderer is ParticleSystemRenderer) && renderer.bounds.size.sqrMagnitude > 0f)
				{
					num2 = Mathf.Min(num2, renderer.bounds.min.y);
				}
			}
			if (num2 == float.MaxValue)
			{
				continue;
			}
			Vector3 vector = fulingTentPart2.transform.rotation * fulingTentPart2.Along * fulingTentPart2.Half;
			float num3 = float.MaxValue;
			for (int m = -1; m <= 1; m++)
			{
				if (!ZoneSystem.instance.GetGroundHeight(fulingTentPart2.transform.position + vector * m, out var height2))
				{
					return false;
				}
				num3 = Mathf.Min(num3, height2);
			}
			list.Add(fulingTentPart2);
			bottom.Add(num2);
			under.Add(num3);
		}
		if (list.Count > 0)
		{
			float usual = Middle(bottom);
			List<int> list2 = (from index in Enumerable.Range(0, list.Count)
				where bottom[index] >= usual - 0.6f
				select index).ToList();
			float lift = Middle(list2.Select((int index) => under[index] - bottom[index]).ToList());
			float num4 = list2.Max((int index) => bottom[index] + lift - under[index]);
			if (num4 > 0.35f)
			{
				lift -= num4 - 0.35f;
			}
			array = componentsInChildren;
			for (int k = 0; k < array.Length; k++)
			{
				array[k].transform.position += Vector3.up * lift;
			}
			foreach (int item in list2)
			{
				float num5 = bottom[item] + lift - under[item];
				if (num5 > 0f)
				{
					list[item].transform.position += Vector3.down * num5;
				}
			}
		}
		Transform transform = root.transform.Find("bonfire");
		if (transform != null && ZoneSystem.instance.GetGroundHeight(transform.position, out var height3))
		{
			transform.position = new Vector3(transform.position.x, height3, transform.position.z);
		}
		return true;
	}

	private static float Middle(List<float> values)
	{
		List<float> list = values.OrderBy((float v) => v).ToList();
		return list[list.Count / 2];
	}

	internal static void Remove(GameObject root)
	{
		if ((bool)root)
		{
			Object.Destroy(root);
		}
		Spawned.Remove(root);
	}

	internal static void RemoveAll()
	{
		foreach (GameObject item in Spawned)
		{
			if ((bool)item)
			{
				Object.Destroy(item);
			}
		}
		Spawned.Clear();
	}

	private static void Burn(GameObject go)
	{
		Fireplace component = go.GetComponent<Fireplace>();
		if (!(component != null))
		{
			return;
		}
		GameObject[] array = new GameObject[3] { component.m_enabledObject, component.m_enabledObjectHigh, component.m_fullObject };
		foreach (GameObject gameObject in array)
		{
			if ((bool)gameObject)
			{
				gameObject.SetActive(value: true);
			}
		}
		if ((bool)component.m_enabledObjectLow)
		{
			component.m_enabledObjectLow.SetActive(value: false);
		}
		if ((bool)component.m_emptyObject)
		{
			component.m_emptyObject.SetActive(value: false);
		}
		if ((bool)component.m_playerBaseObject)
		{
			component.m_playerBaseObject.SetActive(value: false);
		}
		Object.DestroyImmediate(component);
	}

	private static float[] N(string s)
	{
		return (from x in s.Split(' ')
			select float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
	}
}
