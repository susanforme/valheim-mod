using System;
using System.Collections.Generic;
using System.Reflection;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampDome
{
	internal const string BubbleName = "ImmersiveTrader_HaldorForceField";

	private static Mesh? _hemisphere;

	internal static void Apply(Transform container, TraderDefinition trader, float radius)
	{
		Transform transform = container.Find("ImmersiveTrader_HaldorForceField");
		if (transform == null)
		{
			return;
		}
		if (!Plugin.CampDomesEnabled.Value)
		{
			UnityEngine.Object.DestroyImmediate(transform.gameObject);
			return;
		}
		MeshFilter componentInChildren = transform.GetComponentInChildren<MeshFilter>(includeInactive: true);
		MeshRenderer componentInChildren2 = transform.GetComponentInChildren<MeshRenderer>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.sharedMesh == null || componentInChildren2 == null || componentInChildren2.sharedMaterial == null)
		{
			UnityEngine.Object.DestroyImmediate(transform.gameObject);
			Plugin.Log.LogWarning("Camp dome of " + trader.Id + ": the copied ForceField has no mesh or material; no dome.");
		}
		else
		{
			componentInChildren.sharedMesh = Hemisphere();
			float num = Mathf.Max(0.01f, componentInChildren.sharedMesh.bounds.extents.x);
			componentInChildren.transform.localScale = Vector3.one * (radius / num);
		}
	}

	private static Mesh Hemisphere()
	{
		return _hemisphere ?? (_hemisphere = Dome(0f));
	}

	private static Mesh Dome(float cylinder)
	{
		List<Vector3> vertices = new List<Vector3>();
		List<Vector3> normals = new List<Vector3>();
		int num = 0;
		if (cylinder > 0f)
		{
			Row(0f, 0f);
			num++;
		}
		for (int i = 0; i <= 16; i++)
		{
			Row(MathF.PI / 2f * (float)i / 16f, cylinder);
			num++;
		}
		List<int> list = new List<int>();
		int num2 = 33;
		for (int j = 0; j < num - 1; j++)
		{
			for (int k = 0; k < 32; k++)
			{
				int num3 = j * num2 + k;
				int num4 = num3 + 1;
				int num5 = num3 + num2;
				int num6 = num5 + 1;
				list.AddRange(new int[6] { num3, num5, num4, num4, num5, num6 });
				list.AddRange(new int[6] { num3, num4, num5, num4, num6, num5 });
			}
		}
		Mesh mesh = new Mesh();
		mesh.name = "ImmersiveTrader_DomeShape";
		mesh.SetVertices(vertices);
		mesh.SetNormals(normals);
		mesh.SetTriangles(list, 0);
		mesh.RecalculateBounds();
		return mesh;
		void Row(float elevation, float lift)
		{
			for (int l = 0; l <= 32; l++)
			{
				float f = MathF.PI * 2f * (float)l / 32f;
				Vector3 vector = new Vector3(Mathf.Cos(elevation) * Mathf.Cos(f), Mathf.Sin(elevation), Mathf.Cos(elevation) * Mathf.Sin(f));
				vertices.Add(vector + Vector3.up * lift);
				normals.Add(vector);
			}
		}
	}

	internal static void Shape(Transform container, Vector2 centre, float radius, float baseY, float topY, string id)
	{
		Transform transform = container.Find("ImmersiveTrader_HaldorForceField");
		float num = Mathf.Max(topY - baseY, radius);
		if (transform != null && radius > 0.1f)
		{
			Mesh sharedMesh = ((num > radius) ? Dome((num - radius) / radius) : Hemisphere());
			MeshFilter[] componentsInChildren = transform.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].sharedMesh = sharedMesh;
			}
			MeshFilter componentInChildren = transform.GetComponentInChildren<MeshFilter>(includeInactive: true);
			if (componentInChildren != null)
			{
				componentInChildren.transform.localScale = Vector3.one * radius;
			}
			transform.position = new Vector3(centre.x, baseY, centre.y);
		}
		Bounds box = new Bounds(new Vector3(centre.x, baseY + (num - radius) * 0.5f, centre.y), new Vector3(radius * 2f, num + radius, radius * 2f));
		MonsterFreeBox(container, box);
		Plugin.Log.LogDebug($"Camp dome of {id}: {radius:0.#} m wide, {num:0.#} m high, round ({centre.x:0}, {centre.y:0}).");
	}

	private static void MonsterFreeBox(Transform container, Bounds box)
	{
		BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
		Type typeFromHandle = typeof(EffectArea);
		List<KeyValuePair<Bounds, EffectArea>> list = typeFromHandle.GetField("s_noMonsterAreas", bindingAttr)?.GetValue(null) as List<KeyValuePair<Bounds, EffectArea>>;
		List<KeyValuePair<Bounds, EffectArea>> list2 = typeFromHandle.GetField("s_noMonsterCloseToAreas", bindingAttr)?.GetValue(null) as List<KeyValuePair<Bounds, EffectArea>>;
		FieldInfo field = typeFromHandle.GetField("noMonsterArea", bindingAttr);
		FieldInfo field2 = typeFromHandle.GetField("noMonsterCloseToArea", bindingAttr);
		if (list == null || list2 == null || field == null || field2 == null)
		{
			Plugin.Log.LogWarning("Camp dome of Encek: the game's no-monster area is not where it was expected; the area is left as it is.");
			return;
		}
		Bounds key = box;
		key.Expand(new Vector3(15f, 15f, 15f));
		EffectArea[] componentsInChildren = container.GetComponentsInChildren<EffectArea>(includeInactive: true);
		foreach (EffectArea effectArea in componentsInChildren)
		{
			KeyValuePair<Bounds, EffectArea> item = (KeyValuePair<Bounds, EffectArea>)field.GetValue(effectArea);
			if (!(item.Value != effectArea))
			{
				KeyValuePair<Bounds, EffectArea> item2 = (KeyValuePair<Bounds, EffectArea>)field2.GetValue(effectArea);
				list.Remove(item);
				list2.Remove(item2);
				KeyValuePair<Bounds, EffectArea> keyValuePair = new KeyValuePair<Bounds, EffectArea>(box, effectArea);
				KeyValuePair<Bounds, EffectArea> keyValuePair2 = new KeyValuePair<Bounds, EffectArea>(key, effectArea);
				list.Add(keyValuePair);
				list2.Add(keyValuePair2);
				field.SetValue(effectArea, keyValuePair);
				field2.SetValue(effectArea, keyValuePair2);
			}
		}
	}

	internal static void Fit(Transform container, Vector2 centre, float radius)
	{
		Transform transform = container.Find("ImmersiveTrader_HaldorForceField");
		if (!(transform == null))
		{
			MeshFilter componentInChildren = transform.GetComponentInChildren<MeshFilter>(includeInactive: true);
			if (!(componentInChildren == null) && !(componentInChildren.sharedMesh == null))
			{
				float num = Mathf.Max(0.01f, componentInChildren.sharedMesh.bounds.extents.x);
				componentInChildren.transform.localScale = Vector3.one * (radius / num);
				transform.localPosition = new Vector3(centre.x, transform.localPosition.y, centre.y);
			}
		}
	}
}
