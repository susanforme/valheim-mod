using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipRamHitbox
{
	private const string ColliderName = "IT_PlowHitbox";

	private const string LooksRoot = "IT_ShipUpgradeLooks";

	internal static void Install(Transform bow, Transform hull, int level, Mesh art, List<Mesh> meshes)
	{
		if (level < 2)
		{
			return;
		}
		Ship component = hull.parent.GetComponent<Ship>();
		Rigidbody component2 = hull.parent.GetComponent<Rigidbody>();
		if (component == null || component2 == null)
		{
			return;
		}
		Collider collider = null;
		Collider[] componentsInChildren = hull.GetComponentsInChildren<Collider>();
		foreach (Collider collider2 in componentsInChildren)
		{
			if (collider2 is MeshCollider && !collider2.isTrigger && collider2 != component.m_floatCollider && collider2.attachedRigidbody == component2)
			{
				collider = collider2;
				break;
			}
		}
		if (collider == null)
		{
			componentsInChildren = hull.parent.GetComponentsInChildren<Collider>();
			foreach (Collider collider3 in componentsInChildren)
			{
				if (!collider3.isTrigger && collider3 != component.m_floatCollider && collider3.attachedRigidbody == component2)
				{
					collider = collider3;
					break;
				}
			}
		}
		if (collider == null)
		{
			return;
		}
		Vector3[] vertices = art.vertices;
		Vector2[] uv = art.uv;
		int[] triangles = art.triangles;
		int num = FindBladeStart(uv, triangles);
		if (num < 0)
		{
			return;
		}
		List<Vector3> list = new List<Vector3>();
		int[] array = new int[360];
		Dictionary<Vector3, int> dictionary = new Dictionary<Vector3, int>();
		for (int j = 0; j < array.Length; j++)
		{
			Vector3 vector = vertices[triangles[num + j]];
			if (!dictionary.TryGetValue(vector, out var value))
			{
				value = list.Count;
				dictionary.Add(vector, value);
				list.Add(vector);
			}
			array[j] = value;
		}
		Mesh mesh = new Mesh
		{
			name = "IT_PlowHitbox",
			vertices = list.ToArray(),
			triangles = array
		};
		meshes.Add(mesh);
		GameObject gameObject = new GameObject("IT_PlowHitbox");
		gameObject.layer = collider.gameObject.layer;
		gameObject.transform.SetParent(bow, worldPositionStays: false);
		MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
		meshCollider.convex = true;
		meshCollider.sharedMaterial = collider.sharedMaterial;
		meshCollider.sharedMesh = mesh;
	}

	internal static void Disable(Transform bow)
	{
		Transform transform = bow.Find("IT_PlowHitbox");
		if (transform != null)
		{
			transform.gameObject.SetActive(value: false);
		}
	}

	internal static bool IgnoreHullCollider(Collider collider)
	{
		if (!collider.isTrigger)
		{
			return collider.gameObject.name == "IT_PlowHitbox";
		}
		return true;
	}

	private static int FindBladeStart(Vector2[] uv, int[] indices)
	{
		int i;
		for (i = 0; i < indices.Length && uv[indices[i]].y >= 0.2f; i += 3)
		{
		}
		if (i + 360 > indices.Length)
		{
			return -1;
		}
		int num = 0;
		while (num < 360)
		{
			Vector2 vector = uv[indices[i + num]];
			if (!(vector.y >= 0.2f))
			{
				bool num2;
				if (num >= 270)
				{
					if (vector.x < 67f / 128f)
					{
						goto IL_008a;
					}
					num2 = vector.x >= 99f / 128f;
				}
				else
				{
					num2 = vector.x >= 67f / 128f;
				}
				if (!num2)
				{
					num++;
					continue;
				}
			}
			goto IL_008a;
			IL_008a:
			return -1;
		}
		return i;
	}

	internal static bool TryContact(Collision info, Transform ship, float bronzeBowZ, out ContactPoint contact)
	{
		contact = default;
		Transform transform = ship.Find("IT_ShipUpgradeLooks");
		Transform transform2 = ((transform == null) ? null : (transform.Find("IT_Bow_3") ?? transform.Find("IT_Bow_2")));
		if (transform2 == null)
		{
			for (int i = 0; i < info.contactCount; i++)
			{
				ContactPoint contact2 = info.GetContact(i);
				if (!(ship.InverseTransformPoint(contact2.point).z < bronzeBowZ))
				{
					contact = contact2;
					return true;
				}
			}
			return false;
		}
		Transform transform3 = transform2.Find("IT_PlowHitbox");
		if (transform3 == null || !transform3.gameObject.activeInHierarchy)
		{
			return false;
		}
		Vector3 forward = transform2.forward;
		Vector3 lhs = -info.relativeVelocity;
		float axialSpeed = Vector3.Dot(lhs, forward);
		for (int j = 0; j < info.contactCount; j++)
		{
			ContactPoint contact3 = info.GetContact(j);
			Collider thisCollider = contact3.thisCollider;
			if (!(thisCollider == null) && !(thisCollider.transform != transform3) && IsFrontImpact(axialSpeed, lhs.sqrMagnitude, Vector3.Dot(-contact3.normal, forward)))
			{
				contact = contact3;
				return true;
			}
		}
		return false;
	}

	internal static bool IsFrontImpact(float axialSpeed, float speedSquared, float forwardNormal)
	{
		if (axialSpeed > 0f && axialSpeed * axialSpeed >= 0.4225f * speedSquared)
		{
			return forwardNormal >= 0.5f;
		}
		return false;
	}
}
