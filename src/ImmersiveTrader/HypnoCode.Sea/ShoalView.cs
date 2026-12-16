using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

internal sealed class ShoalView : MonoBehaviour
{
	private sealed class Swimmer
	{
		internal Transform T;

		internal Transform Body;

		internal float Radius;

		internal float Angle;

		internal float Speed;

		internal float Depth;

		internal float Bob;

		internal float Phase;

		internal float NextJump;

		internal float JumpStart;

		internal float JumpHeight;

		internal float JumpLength;

		internal bool Above;
	}

	private readonly List<Swimmer> fish = new List<Swimmer>();

	private Vector3 centre;

	private float leaving;

	private Vector3 away;

	internal void Leave(float k, Vector3 from)
	{
		leaving = k;
		Vector3 vector = centre - from;
		vector.y = 0f;
		away = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
	}

	internal static ShoalView Create(Vector3 centre, List<string> species, int count, float spread = 1f, float length = 0.9f)
	{
		GameObject gameObject = new GameObject("SeaShoal");
		gameObject.transform.position = centre;
		ShoalView shoalView = gameObject.AddComponent<ShoalView>();
		shoalView.centre = centre;
		try
		{
			shoalView.Build(species, count, spread, length);
		}
		catch (Exception ex)
		{
			SeaLog.Warn("shoal: " + ex);
		}
		return shoalView;
	}

	private void Build(List<string> species, int count, float spread, float length)
	{
		ZNetScene instance = ZNetScene.instance;
		List<GameObject> list = new List<GameObject>();
		foreach (string item in species)
		{
			GameObject prefab = instance.GetPrefab(item);
			if (prefab != null)
			{
				list.Add(prefab);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		for (int i = 0; i < count; i++)
		{
			GameObject gameObject = list[i % list.Count];
			Mesh mesh = null;
			Material[] sharedMaterials = null;
			Transform transform = null;
			SkinnedMeshRenderer componentInChildren = gameObject.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
			if (componentInChildren != null && componentInChildren.sharedMesh != null)
			{
				mesh = componentInChildren.sharedMesh;
				sharedMaterials = componentInChildren.sharedMaterials;
				transform = componentInChildren.transform;
			}
			else
			{
				MeshFilter componentInChildren2 = gameObject.GetComponentInChildren<MeshFilter>(includeInactive: true);
				MeshRenderer meshRenderer = ((componentInChildren2 != null) ? componentInChildren2.GetComponent<MeshRenderer>() : null);
				if (componentInChildren2 != null && meshRenderer != null)
				{
					mesh = componentInChildren2.sharedMesh;
					sharedMaterials = meshRenderer.sharedMaterials;
					transform = componentInChildren2.transform;
				}
			}
			if (mesh == null)
			{
				continue;
			}
			Transform transform2 = new GameObject("fish").transform;
			transform2.SetParent(base.transform, worldPositionStays: false);
			Transform transform3 = new GameObject("body").transform;
			transform3.SetParent(transform2, worldPositionStays: false);
			Matrix4x4 matrix4x = gameObject.transform.worldToLocalMatrix * transform.localToWorldMatrix;
			Vector3 vector = Vector3.one * float.MaxValue;
			Vector3 vector2 = -vector;
			Bounds bounds = mesh.bounds;
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					for (int l = -1; l <= 1; l += 2)
					{
						Vector3 rhs = matrix4x.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, new Vector3(j, k, l)));
						vector = Vector3.Min(vector, rhs);
						vector2 = Vector3.Max(vector2, rhs);
					}
				}
			}
			Vector3 vector3 = vector2 - vector;
			Vector3 vector4 = (vector + vector2) * 0.5f;
			Quaternion quaternion = Quaternion.Euler(0f, (vector3.x > vector3.z * 1.15f) ? 90f : 0f, 0f);
			float num = length / Mathf.Max(vector3.x, vector3.z, 0.01f);
			Transform transform4 = new GameObject("mesh").transform;
			transform4.SetParent(transform3, worldPositionStays: false);
			transform4.localRotation = quaternion * matrix4x.rotation;
			transform4.localScale = matrix4x.lossyScale * num;
			transform4.localPosition = quaternion * ((Vector3)matrix4x.GetColumn(3) - vector4) * num;
			transform4.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer2 = transform4.gameObject.AddComponent<MeshRenderer>();
			meshRenderer2.sharedMaterials = sharedMaterials;
			meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
			float num2 = (2.5f + UnityEngine.Random.value * 3.5f) * spread;
			fish.Add(new Swimmer
			{
				T = transform2,
				Body = transform3,
				Radius = num2,
				Angle = UnityEngine.Random.value * MathF.PI * 2f,
				Speed = ((UnityEngine.Random.value < 0.12f) ? (-1f) : 1f) * (2f + UnityEngine.Random.value * 1.5f) / num2,
				Depth = 0.7f + UnityEngine.Random.value * 0.6f,
				Bob = UnityEngine.Random.value * 6f,
				Phase = UnityEngine.Random.value * 6f,
				NextJump = Time.time + UnityEngine.Random.Range(0.3f, 4f)
			});
		}
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		float time = Time.time;
		foreach (Swimmer item in fish)
		{
			item.Angle += item.Speed * deltaTime;
			Vector3 vector = centre + away * (40f * leaving) + new Vector3(Mathf.Cos(item.Angle) * item.Radius, 0f, Mathf.Sin(item.Angle) * item.Radius);
			float num = SeaWater.Surface(vector);
			vector.y = num - item.Depth - 4f * leaving + Mathf.Sin(time * 1.3f + item.Bob) * 0.08f;
			if (leaving > 0f)
			{
				item.JumpStart = 0f;
				item.NextJump = time + 10f;
			}
			Vector3 forward = new Vector3(0f - Mathf.Sin(item.Angle), 0f, Mathf.Cos(item.Angle)) * Mathf.Sign(item.Speed);
			float x = 0f;
			if (item.JumpStart <= 0f && time >= item.NextJump)
			{
				item.JumpStart = time;
				item.JumpLength = UnityEngine.Random.Range(0.8f, 1.2f);
				item.JumpHeight = UnityEngine.Random.Range(0.9f, 1.7f);
			}
			if (item.JumpStart > 0f)
			{
				float num2 = (time - item.JumpStart) / item.JumpLength;
				if (num2 >= 1f)
				{
					item.JumpStart = 0f;
					item.NextJump = time + UnityEngine.Random.Range(1.5f, 5f);
				}
				else
				{
					float num3 = num - item.Depth;
					vector.y = num3 + 4f * num2 * (1f - num2) * (num + item.JumpHeight - num3);
					x = Mathf.Lerp(-55f, 55f, num2);
				}
			}
			item.T.position = vector;
			bool flag = vector.y > num;
			if (flag != item.Above)
			{
				item.Above = flag;
				ShoalSplash.At(new Vector3(vector.x, num, vector.z));
			}
			if (forward.sqrMagnitude > 0.0001f)
			{
				item.T.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(x, 0f, 0f);
			}
			item.Body.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 12f + item.Phase) * 14f, 0f);
		}
	}
}
