using System;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipShieldClearance
{
	internal static void Apply(GameObject root)
	{
		if (root == null)
		{
			return;
		}
		Transform transform = root.transform;
		foreach (Transform item in transform)
		{
			if (!item.name.StartsWith("IT_Bow_", StringComparison.Ordinal))
			{
				continue;
			}
			Mesh mesh = item.GetComponent<MeshFilter>()?.sharedMesh;
			if (mesh == null || !mesh.isReadable)
			{
				continue;
			}
			try
			{
				SeatShields(transform, item, mesh);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogWarning($"Ship shield clearance: {arg}");
			}
			finally
			{
				mesh.UploadMeshData(markNoLongerReadable: true);
			}
		}
		try
		{
			SeatSilverShieldsAgainstHull(transform);
		}
		catch (Exception arg2)
		{
			Plugin.Log.LogWarning($"Ship rail clearance: {arg2}");
		}
	}

	private static void SeatSilverShieldsAgainstHull(Transform ship)
	{
		Transform parent = ship.parent;
		if (parent == null || Utils.GetPrefabName(parent.gameObject) != "VikingShip" || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("ShieldSilver");
		Mesh mesh = ((itemPrefab == null) ? null : itemPrefab.GetComponentInChildren<MeshFilter>(includeInactive: true)?.sharedMesh);
		if (mesh == null)
		{
			return;
		}
		MeshFilter[] componentsInChildren = parent.GetComponentsInChildren<MeshFilter>(includeInactive: false);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!(meshFilter.name != "hull") && !(meshFilter.sharedMesh == null) && meshFilter.sharedMesh.isReadable && !meshFilter.transform.IsChildOf(ship))
			{
				SeatShields(ship, meshFilter.transform, meshFilter.sharedMesh, mesh);
				break;
			}
		}
	}

	private static void SeatShields(Transform ship, Transform bow, Mesh armor, Mesh? onlyShield = null)
	{
		Matrix4x4 matrix4x = ship.worldToLocalMatrix * bow.localToWorldMatrix;
		Vector3[] vertices = armor.vertices;
		for (int i = 0; i < vertices.Length; i++)
		{
			vertices[i] = matrix4x.MultiplyPoint3x4(vertices[i]);
		}
		int[] triangles = armor.triangles;
		foreach (Transform item in ship)
		{
			if (item.name != "IT_Shield")
			{
				continue;
			}
			MeshFilter meshFilter = item.Find("model")?.GetComponent<MeshFilter>();
			if (meshFilter == null || meshFilter.sharedMesh == null)
			{
				continue;
			}
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (!(onlyShield != null) || !(sharedMesh != onlyShield))
			{
				Matrix4x4 matrix4x2 = ship.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
				Bounds bounds = sharedMesh.bounds;
				float num = ((item.localPosition.x >= 0f) ? 1f : (-1f));
				Vector3[] array = (sharedMesh.isReadable ? sharedMesh.vertices : BoxVertices(bounds));
				int[] shieldFaces = (sharedMesh.isReadable ? sharedMesh.triangles : BoxFaces());
				for (int j = 0; j < array.Length; j++)
				{
					array[j] = matrix4x2.MultiplyPoint3x4(array[j]);
				}
				float num2 = RequiredSideOffset(vertices, triangles, array, shieldFaces, num);
				if (num2 > 0f)
				{
					Vector3 localPosition = item.localPosition;
					localPosition.x += num * num2;
					item.localPosition = localPosition;
				}
			}
		}
	}

	internal static float RequiredSideOffset(Vector3[] bands, int[] bandFaces, Vector3[] shield, int[] shieldFaces, float side)
	{
		if (shield.Length == 0)
		{
			return 0f;
		}
		Bounds bounds = new Bounds(shield[0], Vector3.zero);
		for (int i = 1; i < shield.Length; i++)
		{
			bounds.Encapsulate(shield[i]);
		}
		float num = ((side > 0f) ? bounds.min.x : (0f - bounds.max.x));
		Vector3 min = bounds.min;
		Vector3 max = bounds.max;
		Vector3[] array = new Vector3[6];
		Vector3[] array2 = new Vector3[6];
		float num2 = 0f;
		for (int j = 0; j < bandFaces.Length; j += 3)
		{
			Vector3 vector = bands[bandFaces[j]];
			Vector3 vector2 = bands[bandFaces[j + 1]];
			Vector3 vector3 = bands[bandFaces[j + 2]];
			if (!TouchesRect(vector, vector2, vector3, min.y, max.y, min.z, max.z))
			{
				continue;
			}
			float num3 = Mathf.Max(side * vector.x, Mathf.Max(side * vector2.x, side * vector3.x));
			if (num3 + 0.006f <= num + num2)
			{
				continue;
			}
			for (int k = 0; k < shieldFaces.Length; k += 3)
			{
				Vector3 vector4 = shield[shieldFaces[k]];
				Vector3 vector5 = shield[shieldFaces[k + 1]];
				Vector3 vector6 = shield[shieldFaces[k + 2]];
				float num4 = Mathf.Min(side * vector4.x, Mathf.Min(side * vector5.x, side * vector6.x));
				if (num3 + 0.006f <= num4 + num2 || !TouchesRect(vector, vector2, vector3, Mathf.Min(vector4.y, Mathf.Min(vector5.y, vector6.y)), Mathf.Max(vector4.y, Mathf.Max(vector5.y, vector6.y)), Mathf.Min(vector4.z, Mathf.Min(vector5.z, vector6.z)), Mathf.Max(vector4.z, Mathf.Max(vector5.z, vector6.z))))
				{
					continue;
				}
				float num5 = SideOf(vector4, vector5, vector6);
				if (!(Mathf.Abs(num5) < 1E-09f))
				{
					float sign = ((num5 > 0f) ? 1f : (-1f));
					array[0] = vector;
					array[1] = vector2;
					array[2] = vector3;
					int count = Clip(array, 3, vector4, vector5, sign, array2);
					count = Clip(array2, count, vector5, vector6, sign, array);
					count = Clip(array, count, vector6, vector4, sign, array2);
					for (int l = 0; l < count; l++)
					{
						Vector3 p = array2[l];
						float num6 = SideOf(vector5, vector6, p) / num5;
						float num7 = SideOf(vector6, vector4, p) / num5;
						float num8 = 1f - num6 - num7;
						float num9 = num6 * vector4.x + num7 * vector5.x + num8 * vector6.x;
						num2 = Mathf.Max(num2, side * (p.x - num9) + 0.006f);
					}
				}
			}
		}
		return num2;
	}

	private static bool TouchesRect(Vector3 a, Vector3 b, Vector3 c, float bottom, float top, float aft, float fore)
	{
		if ((!(a.y < bottom) || !(b.y < bottom) || !(c.y < bottom)) && (!(a.y > top) || !(b.y > top) || !(c.y > top)) && (!(a.z < aft) || !(b.z < aft) || !(c.z < aft)))
		{
			if (a.z > fore && b.z > fore)
			{
				return !(c.z > fore);
			}
			return true;
		}
		return false;
	}

	private static float SideOf(Vector3 a, Vector3 b, Vector3 p)
	{
		return (b.y - a.y) * (p.z - a.z) - (b.z - a.z) * (p.y - a.y);
	}

	private static int Clip(Vector3[] input, int count, Vector3 a, Vector3 b, float sign, Vector3[] output)
	{
		if (count == 0)
		{
			return 0;
		}
		int result = 0;
		Vector3 vector = input[count - 1];
		float num = sign * SideOf(a, b, vector);
		for (int i = 0; i < count; i++)
		{
			Vector3 vector2 = input[i];
			float num2 = sign * SideOf(a, b, vector2);
			if ((num2 > 0f && num < 0f) || (num2 < 0f && num > 0f))
			{
				output[result++] = Vector3.LerpUnclamped(vector, vector2, num / (num - num2));
			}
			if (num2 >= 0f)
			{
				output[result++] = vector2;
			}
			vector = vector2;
			num = num2;
		}
		return result;
	}

	private static Vector3[] BoxVertices(Bounds bounds)
	{
		Vector3[] array = new Vector3[8];
		for (int i = 0; i < 8; i++)
		{
			array[i] = new Vector3(((i & 1) == 0) ? bounds.min.x : bounds.max.x, ((i & 2) == 0) ? bounds.min.y : bounds.max.y, ((i & 4) == 0) ? bounds.min.z : bounds.max.z);
		}
		return array;
	}

	private static int[] BoxFaces()
	{
		int[] array = new int[36];
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			int num2 = 1 << (i + 1) % 3;
			int num3 = 1 << (i + 2) % 3;
			for (int j = 0; j < 2; j++)
			{
				int num4 = j << i;
				array[num++] = num4;
				array[num++] = num4 | num2;
				array[num++] = num4 | num2 | num3;
				array[num++] = num4;
				array[num++] = num4 | num2 | num3;
				array[num++] = num4 | num3;
			}
		}
		return array;
	}
}
