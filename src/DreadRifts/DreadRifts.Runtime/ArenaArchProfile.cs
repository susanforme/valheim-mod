using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaArchProfile
{
	private readonly List<Vector3> left = new List<Vector3>();
	private readonly List<Vector3> right = new List<Vector3>();
	private static readonly Dictionary<int, ArenaArchProfile> profiles = new Dictionary<int, ArenaArchProfile>();
	internal float Height => left[left.Count - 1].y;
	internal Vector3 Center => (left[0] + right[0]) * 0.5f + Vector3.up * (Height * 0.45f);
	internal static ArenaArchProfile Fit(Transform frame, GameObject walls)
	{
		int key = Mathf.RoundToInt(frame.eulerAngles.y * 100f);
		if (profiles.TryGetValue(key, out var value))
		{
			return value;
		}
		ArenaArchProfile arenaArchProfile = new ArenaArchProfile();
		Collider[] array = (from c in walls.GetComponentsInChildren<Collider>()
			where c.enabled && !c.isTrigger && c.bounds.SqrDistance(frame.position + Vector3.up * 3f) < 64f
			select c).ToArray();
		float num = 0f;
		for (int num2 = 0; num2 <= 76; num2++)
		{
			float num3 = 0.18f + (float)num2 * 0.1f;
			float num4 = 0f;
			float num5 = 0f;
			float num6 = -3.6f;
			bool flag = false;
			for (int num7 = 0; num7 <= 144; num7++)
			{
				float num8 = -3.6f + (float)num7 * 0.05f;
				Ray ray = new Ray(frame.TransformPoint(new Vector3(num8, num3, 3f)), -frame.forward);
				bool flag2 = num7 == 144;
				if (!flag2)
				{
					Collider[] array2 = array;
					for (int num9 = 0; num9 < array2.Length; num9++)
					{
						if (array2[num9].Raycast(ray, out var _, 3.08f))
						{
							flag2 = true;
							break;
						}
					}
				}
				if (!flag2 && !flag)
				{
					num6 = num8;
					flag = true;
				}
				if (flag2 & flag)
				{
					float num10 = num8 - 0.05f;
					if (num6 <= num + 0.4f && num10 >= num - 0.4f && num10 - num6 > num5 - num4)
					{
						num4 = num6;
						num5 = num10;
					}
					flag = false;
				}
			}
			if (num5 - num4 < 0.38f)
			{
				if (arenaArchProfile.left.Count != 0 || !(num3 < 1.2f))
				{
					break;
				}
			}
			else
			{
				arenaArchProfile.left.Add(new Vector3(num4 + 0.055f, num3, -0.06f));
				arenaArchProfile.right.Add(new Vector3(num5 - 0.055f, num3, -0.06f));
				num = (num4 + num5) * 0.5f;
			}
		}
		if (arenaArchProfile.left.Count >= 40 && arenaArchProfile.right.Last().x - arenaArchProfile.left.Last().x < 1.3f)
		{
			profiles[key] = arenaArchProfile;
			return arenaArchProfile;
		}
		arenaArchProfile.left.Clear();
		arenaArchProfile.right.Clear();
		for (int num11 = 0; num11 <= 64; num11++)
		{
			float num12 = 0.05f + (float)num11 * 7.7f / 64f;
			float num13 = Mathf.Clamp01((num12 - 3.7f) / 4.05f);
			float num14 = 3.55f * (1f - num13 * num13);
			arenaArchProfile.left.Add(new Vector3(0f - num14, num12, 0f));
			arenaArchProfile.right.Add(new Vector3(num14, num12, 0f));
		}
		return arenaArchProfile;
	}

	internal Vector3 Edge(float t, int side)
	{
		List<Vector3> list = ((side < 0) ? left : right);
		float num = Mathf.Clamp01(t) * (float)(list.Count - 1);
		int num2 = Mathf.Min((int)num, list.Count - 2);
		return Vector3.Lerp(list[num2], list[num2 + 1], num - (float)num2);
	}

	internal Vector3[] Outline(float inset)
	{
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < left.Count; i++)
		{
			list.Add(left[i]);
		}
		for (int num = right.Count - 1; num >= 0; num--)
		{
			list.Add(right[num]);
		}
		for (int j = 0; j < list.Count; j++)
		{
			list[j] = Vector3.MoveTowards(list[j], Center, inset) + Vector3.forward * 0.02f;
		}
		return list.ToArray();
	}

	internal Mesh Veil()
	{
		Vector3[] array = new Vector3[left.Count * 2];
		Vector2[] array2 = new Vector2[array.Length];
		int[] array3 = new int[(left.Count - 1) * 6];
		for (int i = 0; i < left.Count; i++)
		{
			array[i * 2] = left[i];
			array[i * 2 + 1] = right[i];
			array2[i * 2] = new Vector2(left[i].x / 6f + 0.5f, left[i].y / Height);
			array2[i * 2 + 1] = new Vector2(right[i].x / 6f + 0.5f, right[i].y / Height);
			if (i != left.Count - 1)
			{
				int num = i * 6;
				int num2 = (array3[num] = i * 2);
				array3[num + 1] = num2 + 1;
				array3[num + 2] = num2 + 2;
				array3[num + 3] = num2 + 1;
				array3[num + 4] = num2 + 3;
				array3[num + 5] = num2 + 2;
			}
		}
		Mesh mesh = new Mesh();
		mesh.name = "DreadRifts fitted arch veil";
		mesh.vertices = array;
		mesh.uv = array2;
		mesh.triangles = array3;
		mesh.RecalculateBounds();
		return mesh;
	}
}
