using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Blade
{
	internal Vector3 Axis = Vector3.forward;

	internal Vector3 Origin;

	internal Quaternion Rotation = Quaternion.identity;

	internal float Length = 0.9f;

	internal float Girth = 0.1f;

	internal bool FromTrail;

	internal static bool Ours(Transform t, Transform weapon)
	{
		while (t != null && t != weapon)
		{
			if (t.name.StartsWith("TD "))
			{
				return true;
			}
			t = t.parent;
		}
		return false;
	}

	private static int Dominant(Vector3 v)
	{
		float num = Mathf.Abs(v.x);
		float num2 = Mathf.Abs(v.y);
		float num3 = Mathf.Abs(v.z);
		if (!(num >= num2) || !(num >= num3))
		{
			if (!(num2 >= num3))
			{
				return 2;
			}
			return 1;
		}
		return 0;
	}

	internal static Blade Measure(Transform weapon)
	{
		bool flag = false;
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		MeshFilter[] componentsInChildren = weapon.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter == null || meshFilter.sharedMesh == null || Ours(meshFilter.transform, weapon) || meshFilter.GetComponent<MeshRenderer>() == null)
			{
				continue;
			}
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				Vector3 position = bounds.center + new Vector3(((j & 1) == 0) ? (0f - bounds.extents.x) : bounds.extents.x, ((j & 2) == 0) ? (0f - bounds.extents.y) : bounds.extents.y, ((j & 4) == 0) ? (0f - bounds.extents.z) : bounds.extents.z);
				Vector3 vector3 = weapon.InverseTransformPoint(meshFilter.transform.TransformPoint(position));
				if (!flag)
				{
					vector = (vector2 = vector3);
					flag = true;
				}
				else
				{
					vector = Vector3.Min(vector, vector3);
					vector2 = Vector3.Max(vector2, vector3);
				}
			}
		}
		if (!flag)
		{
			return null;
		}
		Vector3 v = vector2 - vector;
		Transform transform = weapon.Find("equiped/trail");
		Transform transform2 = ((transform != null) ? transform.Find("base") : null);
		Transform transform3 = ((transform != null) ? transform.Find("tip") : null);
		bool flag2 = transform2 != null && transform3 != null;
		Vector3 vector4 = Vector3.zero;
		Vector3 vector5 = Vector3.zero;
		if (flag2)
		{
			vector4 = weapon.InverseTransformPoint(transform2.position);
			vector5 = weapon.InverseTransformPoint(transform3.position);
			if ((vector5 - vector4).magnitude < 0.12f)
			{
				flag2 = false;
			}
		}
		float num = 1f;
		int num2;
		if (flag2)
		{
			Vector3 v2 = vector5 - vector4;
			num2 = Dominant(v2);
			num = ((v2[num2] < 0f) ? (-1f) : 1f);
		}
		else
		{
			num2 = Dominant(v);
		}
		Vector3 zero = Vector3.zero;
		zero[num2] = num;
		float num3;
		float num4;
		if (flag2)
		{
			float a = vector4[num2] * num;
			float b = vector5[num2] * num;
			num3 = Mathf.Min(a, b) - 0.03f;
			num4 = Mathf.Max(a, b) + 0.04f;
		}
		else
		{
			num3 = vector[num2];
			num4 = vector2[num2];
			if (num4 - num3 > 1.7f)
			{
				num3 = num4 - 1.7f;
			}
		}
		Vector3 vector6 = (flag2 ? ((vector4 + vector5) * 0.5f) : ((vector + vector2) * 0.5f));
		vector6[num2] = 0f;
		Vector3 lossyScale = weapon.lossyScale;
		return new Blade
		{
			Axis = zero,
			Origin = vector6 + zero * num3,
			Rotation = Quaternion.FromToRotation(Vector3.forward, zero),
			Length = Mathf.Max(0.15f, (num4 - num3) * Mathf.Abs(lossyScale[num2])),
			Girth = Mathf.Clamp(Mathf.Max(v[(num2 + 1) % 3], v[(num2 + 2) % 3]) * (Mathf.Abs(lossyScale.x) + Mathf.Abs(lossyScale.y) + Mathf.Abs(lossyScale.z)) / 3f, 0.05f, 0.4f),
			FromTrail = flag2
		};
	}
}
