using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevGrid
{
	private readonly Transform root;

	private readonly float cell;

	private readonly float fromX;

	private readonly float fromZ;

	private readonly int nx;

	private readonly int nz;

	private readonly bool[] walk;

	private readonly float[] level;

	private readonly List<int> open = new List<int>();

	internal readonly float Built;

	private float rise = 1.2f;

	internal int Count => open.Count;

	private static int Solid => LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");

	private LevGrid(Transform root, float cell, float fromX, float fromZ, float toX, float toZ)
	{
		this.root = root;
		this.cell = cell;
		this.fromX = fromX;
		this.fromZ = fromZ;
		nx = Mathf.CeilToInt((toX - fromX) / cell) + 1;
		nz = Mathf.CeilToInt((toZ - fromZ) / cell) + 1;
		walk = new bool[nx * nz];
		level = new float[nx * nz];
		Built = Time.time;
	}

	private Vector3 Local(int i)
	{
		return new Vector3(fromX + (float)(i % nx) * cell, level[i], fromZ + (float)(i / nx) * cell);
	}

	private Vector3 World(int i)
	{
		return root.TransformPoint(Local(i));
	}

	private bool Floor(float x, float z, float from, float depth, float radius, out RaycastHit hit)
	{
		if (!Physics.Raycast(root.TransformPoint(new Vector3(x, from, z)), Vector3.down, out hit, depth, Solid, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f)
		{
			return false;
		}
		return !Physics.CheckCapsule(hit.point + Vector3.up * (radius + 0.2f), hit.point + Vector3.up * 1.5f, radius, Solid, QueryTriggerInteraction.Ignore);
	}

	private static LevGrid Wide(Transform root, LevLayout layout, float top)
	{
		float num = layout.BoxX - 2f;
		float num2 = layout.BoxZ - 2f;
		LevGrid levGrid = new LevGrid(root, 0.5f, 0f - num, 0f - num2, num, num2)
		{
			rise = 0.3f
		};
		for (int i = 0; i < levGrid.walk.Length; i++)
		{
			float x = levGrid.fromX + (float)(i % levGrid.nx) * levGrid.cell;
			float z = levGrid.fromZ + (float)(i / levGrid.nx) * levGrid.cell;
			if (levGrid.Floor(x, z, top + 2.1f, 3.5f, 0.25f, out var hit))
			{
				float y = root.InverseTransformPoint(hit.point).y;
				if (!(y <= top - 0.8f) && !(y >= top + 1.2f))
				{
					levGrid.walk[i] = true;
					levGrid.level[i] = y;
					levGrid.open.Add(i);
				}
			}
		}
		return levGrid;
	}

	internal static LevGrid Inside(Transform root, LevLayout layout, float top)
	{
		if (layout != LevLayout.Castle)
		{
			return Wide(root, layout, top);
		}
		LevGrid levGrid = new LevGrid(root, 0.4f, -6.6f, -6.6f, 6.6f, 6.6f)
		{
			rise = 0.3f
		};
		float[] array = new float[levGrid.walk.Length];
		for (int i = 0; i < levGrid.walk.Length; i++)
		{
			array[i] = float.NaN;
			float x = levGrid.fromX + (float)(i % levGrid.nx) * levGrid.cell;
			float z = levGrid.fromZ + (float)(i / levGrid.nx) * levGrid.cell;
			if (levGrid.Floor(x, z, top + 2.1f, 3.5f, 0.25f, out var hit))
			{
				float y = root.InverseTransformPoint(hit.point).y;
				if (y > top - 0.8f && y < top + 0.9f)
				{
					array[i] = y;
				}
			}
		}
		List<float> list = new List<float>();
		float[] array2 = array;
		foreach (float num in array2)
		{
			if (!float.IsNaN(num))
			{
				list.Add(num);
			}
		}
		if (list.Count == 0)
		{
			return levGrid;
		}
		list.Sort();
		float num2 = list[list.Count / 3];
		int num3 = -1;
		float num4 = float.MaxValue;
		for (int k = 0; k < array.Length; k++)
		{
			if (!float.IsNaN(array[k]) && !(Mathf.Abs(array[k] - num2) > 0.2f))
			{
				float num5 = levGrid.fromX + (float)(k % levGrid.nx) * levGrid.cell;
				float num6 = levGrid.fromZ + (float)(k / levGrid.nx) * levGrid.cell + 2f;
				if (num5 * num5 + num6 * num6 < num4)
				{
					num4 = num5 * num5 + num6 * num6;
					num3 = k;
				}
			}
		}
		if (num3 < 0)
		{
			return levGrid;
		}
		Queue<int> queue = new Queue<int>();
		queue.Enqueue(num3);
		levGrid.walk[num3] = true;
		levGrid.level[num3] = array[num3];
		levGrid.open.Add(num3);
		while (queue.Count > 0)
		{
			int num7 = queue.Dequeue();
			foreach (int item in levGrid.Around(num7))
			{
				if (!levGrid.walk[item] && !float.IsNaN(array[item]) && !(Mathf.Abs(array[item] - num2) > 0.35f) && !(Mathf.Abs(array[item] - levGrid.level[num7]) > 0.25f))
				{
					levGrid.walk[item] = true;
					levGrid.level[item] = array[item];
					levGrid.open.Add(item);
					queue.Enqueue(item);
				}
			}
		}
		return levGrid;
	}

	internal static LevGrid High(Transform root, Vector3 centre, float radius, bool requireFloor = false)
	{
		LevGrid levGrid = new LevGrid(root, 0.5f, centre.x - radius, centre.z - radius, centre.x + radius, centre.z + radius)
		{
			rise = 0.3f
		};
		for (int i = 0; i < levGrid.walk.Length; i++)
		{
			float num = levGrid.fromX + (float)(i % levGrid.nx) * levGrid.cell;
			float num2 = levGrid.fromZ + (float)(i / levGrid.nx) * levGrid.cell;
			if ((num - centre.x) * (num - centre.x) + (num2 - centre.z) * (num2 - centre.z) > radius * radius || !levGrid.Floor(num, num2, centre.y + 2f, 3f, 0.25f, out var hit))
			{
				continue;
			}
			float y = root.InverseTransformPoint(hit.point).y;
			if (Mathf.Abs(y - centre.y) > 0.8f)
			{
				continue;
			}
			if (requireFloor)
			{
				ZNetView componentInParent = hit.collider.GetComponentInParent<ZNetView>();
				if (componentInParent == null || componentInParent.name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
			}
			levGrid.walk[i] = true;
			levGrid.level[i] = y;
			levGrid.open.Add(i);
		}
		return levGrid;
	}

	internal static LevGrid Outside(Transform root, LevCastleShape shape, LevLayout layout)
	{
		float num = 66f + layout.Grow + (shape.Mountain ? layout.Swell : 0f);
		float num2 = (shape.Mountain ? 58f : 30f);
		LevGrid levGrid = new LevGrid(root, 1f, 0f - num, 0f - num, num, num);
		for (int i = 0; i < levGrid.walk.Length; i++)
		{
			float num3 = levGrid.fromX + (float)(i % levGrid.nx) * levGrid.cell;
			float num4 = levGrid.fromZ + (float)(i / levGrid.nx) * levGrid.cell;
			if ((!(Mathf.Abs(num3) < layout.BoxX) || !(Mathf.Abs(num4) < layout.BoxZ)) && !(shape.Inland(num3, num4) < 3f) && levGrid.Floor(num3, num4, num2, num2 + 10f, 0.4f, out var hit) && !(hit.collider.GetComponent<Heightmap>() == null))
			{
				levGrid.walk[i] = true;
				levGrid.level[i] = root.InverseTransformPoint(hit.point).y;
				levGrid.open.Add(i);
			}
		}
		return levGrid;
	}

	private IEnumerable<int> Around(int i)
	{
		int x = i % nx;
		int z = i / nx;
		if (x > 0)
		{
			yield return i - 1;
		}
		if (x < nx - 1)
		{
			yield return i + 1;
		}
		if (z > 0)
		{
			yield return i - nx;
		}
		if (z < nz - 1)
		{
			yield return i + nx;
		}
	}

	internal int Here(Vector3 world)
	{
		Vector3 vector = root.InverseTransformPoint(world);
		int num = Mathf.RoundToInt((vector.x - fromX) / cell);
		int num2 = Mathf.RoundToInt((vector.z - fromZ) / cell);
		int result = -1;
		float num3 = float.MaxValue;
		for (int i = -2; i <= 2; i++)
		{
			for (int j = -2; j <= 2; j++)
			{
				int num4 = num + j;
				int num5 = num2 + i;
				if (num4 < 0 || num5 < 0 || num4 >= nx || num5 >= nz)
				{
					continue;
				}
				int num6 = num5 * nx + num4;
				if (walk[num6] && !(Mathf.Abs(level[num6] - vector.y) > 0.9f))
				{
					Vector3 vector2 = Local(num6);
					float num7 = (vector2.x - vector.x) * (vector2.x - vector.x) + (vector2.z - vector.z) * (vector2.z - vector.z);
					if (num7 < num3)
					{
						num3 = num7;
						result = num6;
					}
				}
			}
		}
		return result;
	}

	internal List<Vector3> Spread(int count, float apart, Predicate<Vector3> usable = null)
	{
		List<Vector3> list = new List<Vector3>();
		if (usable != null)
		{
			List<int> list2 = new List<int>(open);
			for (int num = list2.Count - 1; num > 0; num--)
			{
				int index = UnityEngine.Random.Range(0, num + 1);
				int value = list2[num];
				list2[num] = list2[index];
				list2[index] = value;
			}
			for (float gap = apart; gap > 0.9f; gap *= 0.6f)
			{
				foreach (int item in list2)
				{
					Vector3 p = Local(item);
					if (!list.Exists((Vector3 q) => (q - p).sqrMagnitude < gap * gap) && usable(p))
					{
						list.Add(p);
						if (list.Count == count)
						{
							return list;
						}
					}
				}
			}
			return list;
		}
		float gap2 = apart;
		while (list.Count < count && gap2 > 0.9f)
		{
			for (int num2 = 0; num2 < 400; num2++)
			{
				if (list.Count >= count)
				{
					break;
				}
				if (open.Count <= 0)
				{
					break;
				}
				Vector3 p2 = Local(open[UnityEngine.Random.Range(0, open.Count)]);
				if (!list.Exists((Vector3 q) => (q - p2).sqrMagnitude < gap2 * gap2))
				{
					list.Add(p2);
				}
			}
			gap2 *= 0.6f;
		}
		return list;
	}

	internal Vector3 Any(Vector3 otherwise)
	{
		if (open.Count != 0)
		{
			return World(open[UnityEngine.Random.Range(0, open.Count)]);
		}
		return otherwise;
	}

	internal List<Vector3> Stroll(int from, float reach)
	{
		if (open.Count < 2)
		{
			return null;
		}
		Vector3 vector = Local(from);
		int num = -1;
		for (int i = 0; i < 30; i++)
		{
			if (num >= 0)
			{
				break;
			}
			int num2 = open[UnityEngine.Random.Range(0, open.Count)];
			Vector3 vector2 = Local(num2);
			float magnitude = new Vector2(vector2.x - vector.x, vector2.z - vector.z).magnitude;
			if (magnitude > 1.2f && magnitude <= reach)
			{
				num = num2;
			}
		}
		if (num < 0)
		{
			return null;
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int> { { from, from } };
		Queue<int> queue = new Queue<int>();
		queue.Enqueue(from);
		while (queue.Count > 0 && !dictionary.ContainsKey(num) && dictionary.Count < 6000)
		{
			int num3 = queue.Dequeue();
			foreach (int item in Around(num3))
			{
				if (walk[item] && !dictionary.ContainsKey(item) && !(Mathf.Abs(level[item] - level[num3]) > rise))
				{
					dictionary[item] = num3;
					queue.Enqueue(item);
				}
			}
		}
		if (!dictionary.ContainsKey(num))
		{
			return null;
		}
		List<int> list = new List<int>();
		for (int num4 = num; num4 != from; num4 = dictionary[num4])
		{
			list.Add(num4);
		}
		list.Reverse();
		List<Vector3> list2 = new List<Vector3>();
		for (int j = 0; j < list.Count; j++)
		{
			if (j == list.Count - 1 || (j > 0 && list[j + 1] - list[j] != list[j] - list[j - 1]))
			{
				list2.Add(World(list[j]));
			}
		}
		return list2;
	}
}
