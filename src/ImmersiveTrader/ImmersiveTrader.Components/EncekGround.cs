using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class EncekGround : MonoBehaviour
{
	internal const string Trader = "encek";

	internal const float Lox = 4f;

	internal const float Board = 3.4f;

	private const float Cell = 2f;

	private const float Margin = 1f;

	private const double Never = 1000000000000.0;

	private static readonly List<EncekGround> All = new List<EncekGround>();

	private static readonly List<Heightmap> Maps = new List<Heightmap>();

	private int order;

	private float level;

	private bool isDisc;

	private Vector3 disc;

	private float radius;

	private float[]? bands;

	private int minX;

	private int minZ;

	private int wide;

	private int deep;

	private bool laid;

	private static EncekGround Of(GameObject owner, int order)
	{
		if (!owner.TryGetComponent<EncekGround>(out var component))
		{
			component = owner.AddComponent<EncekGround>();
		}
		component.order = order;
		if (!All.Contains(component) && component.isActiveAndEnabled)
		{
			All.Add(component);
		}
		All.Sort((EncekGround a, EncekGround b) => a.order.CompareTo(b.order));
		return component;
	}

	internal static void Disc(GameObject owner, Vector3 centre, float reach, float height, bool board)
	{
		EncekGround encekGround = Of(owner, (!board) ? 1 : 2);
		if (encekGround.laid && encekGround.isDisc && Mathf.Abs(encekGround.disc.x - centre.x) < 0.01f && Mathf.Abs(encekGround.disc.z - centre.z) < 0.01f && Mathf.Abs(encekGround.radius - reach) < 0.01f && Mathf.Abs(encekGround.level - height) < 0.005f)
		{
			return;
		}
		encekGround.Poke();
		encekGround.isDisc = true;
		encekGround.disc = centre;
		encekGround.radius = reach;
		encekGround.level = height;
		float num = reach + 68.57143f + 36f;
		encekGround.minX = Mathf.FloorToInt(centre.x - num);
		encekGround.minZ = Mathf.FloorToInt(centre.z - num);
		encekGround.wide = Mathf.CeilToInt(centre.x + num) - encekGround.minX + 1;
		encekGround.deep = Mathf.CeilToInt(centre.z + num) - encekGround.minZ + 1;
		double[] array = new double[encekGround.wide * encekGround.deep];
		for (int i = 0; i < encekGround.deep; i++)
		{
			for (int j = 0; j < encekGround.wide; j++)
			{
				float num2 = (float)(encekGround.minX + j) - centre.x;
				float num3 = (float)(encekGround.minZ + i) - centre.z;
				array[i * encekGround.wide + j] = ((num2 * num2 + num3 * num3 <= reach * reach) ? 0.0 : 1000000000000.0);
			}
		}
		encekGround.Slopes(array);
		encekGround.laid = true;
		encekGround.Poke();
	}

	internal static void Drop(GameObject owner)
	{
		if (owner.TryGetComponent<EncekGround>(out var component) && component.laid)
		{
			component.laid = false;
			component.Poke();
		}
	}

	internal static int Fortress(GameObject owner, HashSet<(int, int)> cells, float height)
	{
		EncekGround encekGround = Of(owner, 0);
		encekGround.Poke();
		encekGround.isDisc = false;
		encekGround.level = height;
		int num = encekGround.LayCells(cells);
		encekGround.laid = num > 0;
		encekGround.Poke();
		return num;
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		All.Sort((EncekGround a, EncekGround b) => a.order.CompareTo(b.order));
		if (laid)
		{
			Poke();
		}
	}

	private void OnDisable()
	{
		All.Remove(this);
		if (laid)
		{
			Poke();
		}
	}

	private void Poke()
	{
		if (WorldGenerator.instance == null || HeightmapBuilder.instance == null || wide <= 0)
		{
			return;
		}
		Maps.Clear();
		Heightmap.FindHeightmap(new Vector3((float)minX + (float)wide * 0.5f, level, (float)minZ + (float)deep * 0.5f), (float)Mathf.Max(wide, deep) * 0.5f * 1.42f, Maps);
		foreach (Heightmap map in Maps)
		{
			if (map != null)
			{
				map.Poke(2);
			}
		}
		Maps.Clear();
	}

	private int LayCells(HashSet<(int, int)> cells)
	{
		bands = null;
		if (cells.Count == 0)
		{
			return 0;
		}
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		int num3 = int.MinValue;
		int num4 = int.MinValue;
		foreach (var cell in cells)
		{
			int item = cell.Item1;
			int item2 = cell.Item2;
			num = Mathf.Min(num, item);
			num3 = Mathf.Max(num3, item);
			num2 = Mathf.Min(num2, item2);
			num4 = Mathf.Max(num4, item2);
		}
		float num5 = (float)num * 2f;
		float num6 = (float)(num3 + 1) * 2f;
		float num7 = (float)num2 * 2f;
		float num8 = (float)(num4 + 1) * 2f;
		float num9 = 105.87143f;
		minX = Mathf.FloorToInt(num5 - num9);
		minZ = Mathf.FloorToInt(num7 - num9);
		wide = Mathf.CeilToInt(num6 + num9) - minX + 1;
		deep = Mathf.CeilToInt(num8 + num9) - minZ + 1;
		float num10 = (num5 + num6) * 0.5f;
		float num11 = (num7 + num8) * 0.5f;
		double[] array = new double[wide * deep];
		for (int i = 0; i < deep; i++)
		{
			for (int j = 0; j < wide; j++)
			{
				int num12 = minX + j;
				int num13 = minZ + i;
				int num14 = Mathf.FloorToInt((float)num12 / 2f);
				int num15 = Mathf.FloorToInt((float)num13 / 2f);
				bool flag = (float)num14 * 2f == (float)num12;
				bool flag2 = (float)num15 * 2f == (float)num13;
				bool flag3 = cells.Contains((num14, num15)) || (flag && cells.Contains((num14 - 1, num15))) || (flag2 && cells.Contains((num14, num15 - 1))) || ((flag & flag2) && cells.Contains((num14 - 1, num15 - 1)));
				array[i * wide + j] = (flag3 ? 0.0 : 1000000000000.0);
			}
		}
		Distances(array, wide, deep);
		uint num16 = Mix(Mathf.RoundToInt(num10), Mathf.RoundToInt(num11));
		float num17 = (float)(num16 & 0xFFFF) / 65535f * 2f * MathF.PI;
		float num18 = (float)((num16 >> 16) & 0xFFFF) / 65535f * 2f * MathF.PI;
		int num19 = 0;
		for (int k = 0; k < deep; k++)
		{
			for (int l = 0; l < wide; l++)
			{
				float num20 = (float)Math.Sqrt(array[k * wide + l]);
				float num21 = Mathf.Atan2((float)(minZ + k) - num11, (float)(minX + l) - num10);
				float num22 = 1f * (1f + 0.3f * (0.6f * Mathf.Sin(2f * num21 + num17) + 0.4f * Mathf.Sin(3f * num21 + num18)));
				bool flag4 = num20 <= num22;
				array[k * wide + l] = (flag4 ? 0.0 : 1000000000000.0);
				if (flag4)
				{
					num19++;
				}
			}
		}
		Slopes(array);
		return num19;
	}

	private void Slopes(double[] flat)
	{
		float[] array = new float[wide * deep];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = ((flat[i] == 0.0) ? 0f : float.MaxValue);
		}
		for (int j = 0; j < deep; j++)
		{
			for (int k = 0; k < wide; k++)
			{
				float num = array[j * wide + k];
				if (k > 0)
				{
					num = Mathf.Min(num, array[j * wide + k - 1] + 0.5f);
				}
				if (j > 0)
				{
					num = Mathf.Min(num, array[(j - 1) * wide + k] + 0.5f);
					if (k > 0)
					{
						num = Mathf.Min(num, array[(j - 1) * wide + k - 1] + 0.7f);
					}
					if (k < wide - 1)
					{
						num = Mathf.Min(num, array[(j - 1) * wide + k + 1] + 0.7f);
					}
				}
				array[j * wide + k] = num;
			}
		}
		for (int num2 = deep - 1; num2 >= 0; num2--)
		{
			for (int num3 = wide - 1; num3 >= 0; num3--)
			{
				float num4 = array[num2 * wide + num3];
				if (num3 < wide - 1)
				{
					num4 = Mathf.Min(num4, array[num2 * wide + num3 + 1] + 0.5f);
				}
				if (num2 < deep - 1)
				{
					num4 = Mathf.Min(num4, array[(num2 + 1) * wide + num3] + 0.5f);
					if (num3 < wide - 1)
					{
						num4 = Mathf.Min(num4, array[(num2 + 1) * wide + num3 + 1] + 0.7f);
					}
					if (num3 > 0)
					{
						num4 = Mathf.Min(num4, array[(num2 + 1) * wide + num3 - 1] + 0.7f);
					}
				}
				array[num2 * wide + num3] = num4;
			}
		}
		Distances(flat, wide, deep);
		for (int l = 0; l < array.Length; l++)
		{
			float num5 = (float)Math.Sqrt(flat[l]);
			if (num5 >= 104.57143f)
			{
				array[l] = -1f;
				continue;
			}
			float num6 = num5 - 68.57143f;
			if (num6 > 0f)
			{
				array[l] += num6 * num6 * 0.04f;
			}
		}
		bands = array;
	}

	private static void Distances(double[] grid, int wide, int deep)
	{
		int num = Mathf.Max(wide, deep);
		double[] array = new double[num];
		double[] array2 = new double[num];
		int[] v = new int[num];
		double[] z = new double[num + 1];
		for (int i = 0; i < wide; i++)
		{
			for (int j = 0; j < deep; j++)
			{
				array[j] = grid[j * wide + i];
			}
			Line(array, deep, array2, v, z);
			for (int k = 0; k < deep; k++)
			{
				grid[k * wide + i] = array2[k];
			}
		}
		for (int l = 0; l < deep; l++)
		{
			for (int m = 0; m < wide; m++)
			{
				array[m] = grid[l * wide + m];
			}
			Line(array, wide, array2, v, z);
			for (int n = 0; n < wide; n++)
			{
				grid[l * wide + n] = array2[n];
			}
		}
	}

	private static void Line(double[] f, int n, double[] d, int[] v, double[] z)
	{
		int num = 0;
		v[0] = 0;
		z[0] = double.NegativeInfinity;
		z[1] = double.PositiveInfinity;
		for (int i = 1; i < n; i++)
		{
			double num3;
			while (true)
			{
				int num2 = v[num];
				num3 = (f[i] + (double)i * (double)i - (f[num2] + (double)num2 * (double)num2)) / (2.0 * (double)i - 2.0 * (double)num2);
				if (num3 > z[num])
				{
					break;
				}
				num--;
			}
			num++;
			v[num] = i;
			z[num] = num3;
			z[num + 1] = double.PositiveInfinity;
		}
		num = 0;
		for (int j = 0; j < n; j++)
		{
			for (; z[num + 1] < (double)j; num++)
			{
			}
			int num4 = v[num];
			d[j] = (double)(j - num4) * (double)(j - num4) + f[num4];
		}
	}

	private static uint Mix(int x, int z)
	{
		int num = (x * 73856093) ^ (z * 19349663);
		int num2 = (num ^ (num >>> 13)) * 1540483477;
		int num3 = (num2 ^ (num2 >>> 15)) * 668265261;
		return (uint)(num3 ^ (num3 >>> 16));
	}

	internal static void Apply(Heightmap map)
	{
		if (All.Count == 0 || map.IsDistantLod || map.m_scale != 1f)
		{
			return;
		}
		Vector3 position = map.transform.position;
		int num = map.m_width / 2;
		int num2 = Mathf.RoundToInt(position.x) - num;
		int num3 = Mathf.RoundToInt(position.z) - num;
		foreach (EncekGround item in All)
		{
			float[] array = item.bands;
			if (!item.laid || array == null)
			{
				continue;
			}
			int num4 = Mathf.Max(item.minX, num2);
			int num5 = Mathf.Min(item.minX + item.wide - 1, num2 + map.m_width);
			int num6 = Mathf.Max(item.minZ, num3);
			int num7 = Mathf.Min(item.minZ + item.deep - 1, num3 + map.m_width);
			float num8 = item.level - position.y;
			for (int i = num6; i <= num7; i++)
			{
				for (int j = num4; j <= num5; j++)
				{
					float num9 = array[(i - item.minZ) * item.wide + j - item.minX];
					if (!(num9 < 0f))
					{
						float height = map.GetHeight(j - num2, i - num3);
						if (height > num8 + num9)
						{
							map.SetHeight(j - num2, i - num3, num8 + num9);
						}
						else if (height < num8 - num9)
						{
							map.SetHeight(j - num2, i - num3, num8 - num9);
						}
					}
				}
			}
		}
	}
}
