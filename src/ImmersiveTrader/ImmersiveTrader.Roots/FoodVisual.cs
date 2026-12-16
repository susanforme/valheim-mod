using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class FoodVisual
{
	private sealed class MeshPart
	{
		public Mesh Mesh;

		public Material[] Materials;

		public Matrix4x4 Local;
	}

	private static readonly Dictionary<string, List<MeshPart>> Cache = new Dictionary<string, List<MeshPart>>();

	private static List<MeshPart> Parts(string source)
	{
		if (Cache.TryGetValue(source, out var value))
		{
			return value;
		}
		value = new List<MeshPart>();
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(source) : null);
		if ((bool)gameObject)
		{
			MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if ((bool)component && (bool)meshFilter.sharedMesh && meshFilter.name.IndexOf("snow", StringComparison.OrdinalIgnoreCase) < 0 && Shown(meshFilter.transform, gameObject.transform))
				{
					value.Add(new MeshPart
					{
						Mesh = meshFilter.sharedMesh,
						Materials = component.sharedMaterials,
						Local = gameObject.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix
					});
				}
			}
		}
		if (value.Count > 0)
		{
			Cache[source] = value;
		}
		return value;
	}

	private static bool Shown(Transform t, Transform root)
	{
		while ((bool)t && t != root)
		{
			if (!t.gameObject.activeSelf)
			{
				return false;
			}
			t = t.parent;
		}
		return true;
	}

	internal static GameObject Create(string source, float size, float height, Transform parent, Vector3 position, int layer)
	{
		List<MeshPart> list = Parts(source);
		if (list.Count == 0)
		{
			return null;
		}
		Bounds? bounds = null;
		foreach (MeshPart item in list)
		{
			Bounds bounds2 = item.Mesh.bounds;
			for (int i = 0; i < 8; i++)
			{
				Vector3 point = new Vector3(((i & 1) == 0) ? bounds2.min.x : bounds2.max.x, ((i & 2) == 0) ? bounds2.min.y : bounds2.max.y, ((i & 4) == 0) ? bounds2.min.z : bounds2.max.z);
				Vector3 vector = item.Local.MultiplyPoint3x4(point);
				if (!bounds.HasValue)
				{
					bounds = new Bounds(vector, Vector3.zero);
					continue;
				}
				Bounds value = bounds.Value;
				value.Encapsulate(vector);
				bounds = value;
			}
		}
		Bounds value2 = bounds.Value;
		float num = Mathf.Max(value2.size.x, value2.size.z);
		if (Mathf.Max(num, value2.size.y) < 0.0001f)
		{
			return null;
		}
		float num2 = Mathf.Min((num > 0.0001f) ? (size / num) : float.MaxValue, (value2.size.y > 0.0001f) ? (height / value2.size.y) : float.MaxValue);
		GameObject gameObject = new GameObject("RNR food " + source);
		gameObject.layer = layer;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		GameObject gameObject2 = new GameObject("model");
		gameObject2.layer = layer;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localScale = Vector3.one * num2;
		gameObject2.transform.localPosition = (0f - num2) * new Vector3(value2.center.x, value2.min.y, value2.center.z);
		foreach (MeshPart item2 in list)
		{
			GameObject gameObject3 = new GameObject("part");
			gameObject3.layer = layer;
			gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = item2.Local.GetColumn(3);
			gameObject3.transform.localRotation = item2.Local.rotation;
			gameObject3.transform.localScale = item2.Local.lossyScale;
			gameObject3.AddComponent<MeshFilter>().sharedMesh = item2.Mesh;
			gameObject3.AddComponent<MeshRenderer>().sharedMaterials = item2.Materials;
		}
		return gameObject;
	}
}
