using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class MokraGround : MonoBehaviour
{
	private struct Mound
	{
		internal Vector3 At;

		internal float Radius;

		internal float Flat;
	}

	internal const string Trader = "mokra_dzika";

	internal const float Board = 3f;

	internal const float BoardEnd = 2.5f;

	internal const float Lox = 4f;

	internal const float Stairs = 3f;

	internal const float Tree = 2.5f;

	internal const float Small = 1.5f;

	internal const float Lying = 1.2f;

	internal const float BoardLevel = 2.5f;

	internal const float LoxLevel = 2.5f;

	internal const float WagonLevel = 2.5f;

	internal const float DummyLevel = 1f;

	private const float Level = 0.35f;

	private const float Low = 0.15f;

	private const float High = 0.5f;

	internal const float Uneven = 0.3f;

	private const float Shore = 2f;

	private const float ShoreFall = 0.25f;

	private const float ShoreDeep = 0.5f;

	internal const float Steepest = 0.5f;

	internal const float Diagonal = 0.7f;

	private const float LegsWater = 0.3f;

	private const float Reach = 16f;

	private const float DryBank = 1f;

	private readonly List<Mound> heaps = new List<Mound>();

	private bool legs;

	private Vector2 legsMin;

	private Vector2 legsMax;

	private float[]? field;

	private int minX;

	private int minZ;

	private int wide;

	private int deep;

	private Vector3 seenAt;

	private float seenYaw;

	private Matrix4x4 toOwn;

	private bool unpoked;

	private static readonly List<MokraGround> All = new List<MokraGround>();

	private static readonly List<Heightmap> Maps = new List<Heightmap>();

	internal bool Empty => heaps.Count == 0;

	internal static MokraGround Of(GameObject owner)
	{
		if (!owner.TryGetComponent<MokraGround>(out var component))
		{
			return owner.AddComponent<MokraGround>();
		}
		return component;
	}

	internal static bool Heaps(out Vector3 middle, out float reach, out int things, out int count)
	{
		middle = default;
		reach = 0f;
		things = 0;
		count = 0;
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MinValue;
		foreach (MokraGround item in All)
		{
			if (item == null || item.heaps.Count == 0)
			{
				continue;
			}
			things++;
			foreach (Mound heap in item.heaps)
			{
				Vector3 vector = item.transform.TransformPoint(heap.At);
				num = Mathf.Min(num, vector.x);
				num3 = Mathf.Max(num3, vector.x);
				num2 = Mathf.Min(num2, vector.z);
				num4 = Mathf.Max(num4, vector.z);
				count++;
			}
		}
		if (count == 0)
		{
			return false;
		}
		middle = new Vector3((num + num3) * 0.5f, 0f, (num2 + num4) * 0.5f);
		foreach (MokraGround item2 in All)
		{
			if (item2 == null)
			{
				continue;
			}
			foreach (Mound heap2 in item2.heaps)
			{
				Vector3 vector2 = item2.transform.TransformPoint(heap2.At);
				float num5 = vector2.x - middle.x;
				float num6 = vector2.z - middle.z;
				reach = Mathf.Max(reach, Mathf.Sqrt(num5 * num5 + num6 * num6) + heap2.Radius * 1.3f + 1f);
			}
		}
		return true;
	}

	internal void Clear()
	{
		bool flag = HasLevel();
		Stale();
		heaps.Clear();
		legs = false;
		if (flag)
		{
			StaleOthers();
		}
	}

	internal void Heap(Vector3 own, float radius, float level = 0f)
	{
		Stale();
		heaps.Add(new Mound
		{
			At = own,
			Radius = radius,
			Flat = level
		});
		if (level > 0f)
		{
			StaleOthers();
		}
	}

	private bool HasLevel()
	{
		foreach (Mound heap in heaps)
		{
			if (heap.Flat > 0f)
			{
				return true;
			}
		}
		return false;
	}

	private void StaleOthers()
	{
		foreach (MokraGround item in All)
		{
			if (item != this)
			{
				item.Stale();
			}
		}
	}

	private static List<Vector3> Levels()
	{
		List<Vector3> list = new List<Vector3>();
		foreach (MokraGround item in All)
		{
			foreach (Mound heap in item.heaps)
			{
				if (!(heap.Flat <= 0f))
				{
					Vector3 vector = item.transform.TransformPoint(heap.At);
					list.Add(new Vector3(vector.x, vector.z, heap.Flat));
				}
			}
		}
		return list;
	}

	private static bool InLevel(List<Vector3> levels, float wx, float wz)
	{
		foreach (Vector3 level in levels)
		{
			float num = wx - level.x;
			float num2 = wz - level.y;
			if (num * num + num2 * num2 <= level.z * level.z)
			{
				return true;
			}
		}
		return false;
	}

	internal void HeapAt(Vector3 world, float radius)
	{
		Heap(transform.InverseTransformPoint(world), radius);
	}

	internal void Legs(Vector2 min, Vector2 max)
	{
		Stale();
		legs = true;
		legsMin = min;
		legsMax = max;
		toOwn = transform.worldToLocalMatrix;
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	private void OnDisable()
	{
		All.Remove(this);
		Stale();
		if (HasLevel())
		{
			StaleOthers();
		}
		MokraGroundLook.Watch(now: true);
	}

	private void Stale()
	{
		if (field != null)
		{
			field = null;
			PokeTerrain();
		}
	}

	private void LateUpdate()
	{
		MokraGroundLook.Watch();
		Vector3 position = transform.position;
		float y = transform.eulerAngles.y;
		if (field != null && (Mathf.Abs(position.x - seenAt.x) > 0.01f || Mathf.Abs(position.z - seenAt.z) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(y, seenYaw)) > 0.1f))
		{
			Stale();
			if (HasLevel())
			{
				StaleOthers();
			}
		}
		if (heaps.Count != 0 && !(ZoneSystem.instance == null))
		{
			if (field == null)
			{
				Lay();
			}
			if (unpoked)
			{
				unpoked = false;
				PokeTerrain();
			}
		}
	}

	private void PokeTerrain()
	{
		if (WorldGenerator.instance == null || HeightmapBuilder.instance == null || wide <= 0)
		{
			return;
		}
		Maps.Clear();
		Heightmap.FindHeightmap(new Vector3((float)minX + (float)wide * 0.5f, 0f, (float)minZ + (float)deep * 0.5f), (float)Mathf.Max(wide, deep) * 0.5f, Maps);
		foreach (Heightmap map in Maps)
		{
			if (map != null)
			{
				map.Poke(2);
			}
		}
		Maps.Clear();
	}

	private void Lay()
	{
		seenAt = transform.position;
		seenYaw = transform.eulerAngles.y;
		toOwn = transform.worldToLocalMatrix;
		unpoked = true;
		int count = heaps.Count;
		Vector3[] array = new Vector3[count];
		Vector2[] array2 = new Vector2[count];
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MinValue;
		for (int i = 0; i < count; i++)
		{
			array[i] = transform.TransformPoint(heaps[i].At);
			uint num5 = Mix(Mathf.RoundToInt(array[i].x * 2f), Mathf.RoundToInt(array[i].z * 2f));
			array2[i] = new Vector2((float)(num5 & 0xFFFF) / 65535f, (float)((num5 >> 16) & 0xFFFF) / 65535f) * (MathF.PI * 2f);
			float num6 = heaps[i].Radius * 1.3f + 16f;
			num = Mathf.Min(num, array[i].x - num6);
			num3 = Mathf.Max(num3, array[i].x + num6);
			num2 = Mathf.Min(num2, array[i].z - num6);
			num4 = Mathf.Max(num4, array[i].z + num6);
		}
		minX = Mathf.FloorToInt(num);
		minZ = Mathf.FloorToInt(num2);
		wide = Mathf.CeilToInt(num3) - minX + 1;
		deep = Mathf.CeilToInt(num4) - minZ + 1;
		float[] array3 = new float[wide * deep];
		List<Vector3> levels = Levels();
		for (int j = 0; j < deep; j++)
		{
			for (int k = 0; k < wide; k++)
			{
				int num7 = minX + k;
				int num8 = minZ + j;
				if (InLevel(levels, num7, num8))
				{
					array3[j * wide + k] = 0.35f;
					continue;
				}
				float num9 = float.MaxValue;
				for (int l = 0; l < count; l++)
				{
					if (!(num9 > 0f))
					{
						break;
					}
					float num10 = (float)num7 - array[l].x;
					float num11 = (float)num8 - array[l].z;
					if (Mathf.Abs(num10) < 1f && Mathf.Abs(num11) < 1f)
					{
						num9 = 0f;
						break;
					}
					float num12 = Mathf.Sqrt(num10 * num10 + num11 * num11);
					float num13 = Mathf.Atan2(num11, num10);
					float num14 = heaps[l].Radius * (1f + 0.3f * (0.6f * Mathf.Sin(2f * num13 + array2[l].x) + 0.4f * Mathf.Sin(3f * num13 + array2[l].y)));
					num9 = Mathf.Min(num9, Mathf.Max(0f, num12 - num14));
				}
				float num15 = Bump(num7, num8);
				ref float reference = ref array3[j * wide + k];
				float num16;
				if (num9 <= 0f)
				{
					num16 = num15;
				}
				else
				{
					num16 = ((num9 < 2f) ? (num15 * (1f - num9 / 2f) - 0.25f * num9) : (-0.5f - 0.5f * (num9 - 2f)));
				}
				reference = num16;
			}
		}
		for (int m = 0; m < deep; m++)
		{
			for (int n = 0; n < wide; n++)
			{
				float num17 = array3[m * wide + n];
				if (n > 0)
				{
					num17 = Mathf.Max(num17, array3[m * wide + n - 1] - 0.5f);
				}
				if (m > 0)
				{
					num17 = Mathf.Max(num17, array3[(m - 1) * wide + n] - 0.5f);
					if (n > 0)
					{
						num17 = Mathf.Max(num17, array3[(m - 1) * wide + n - 1] - 0.7f);
					}
					if (n < wide - 1)
					{
						num17 = Mathf.Max(num17, array3[(m - 1) * wide + n + 1] - 0.7f);
					}
				}
				array3[m * wide + n] = num17;
			}
		}
		for (int num18 = deep - 1; num18 >= 0; num18--)
		{
			for (int num19 = wide - 1; num19 >= 0; num19--)
			{
				float num20 = array3[num18 * wide + num19];
				if (num19 < wide - 1)
				{
					num20 = Mathf.Max(num20, array3[num18 * wide + num19 + 1] - 0.5f);
				}
				if (num18 < deep - 1)
				{
					num20 = Mathf.Max(num20, array3[(num18 + 1) * wide + num19] - 0.5f);
					if (num19 < wide - 1)
					{
						num20 = Mathf.Max(num20, array3[(num18 + 1) * wide + num19 + 1] - 0.7f);
					}
					if (num19 > 0)
					{
						num20 = Mathf.Max(num20, array3[(num18 + 1) * wide + num19 - 1] - 0.7f);
					}
				}
				array3[num18 * wide + num19] = num20;
			}
		}
		field = array3;
		Plugin.Log.LogDebug($"Mokra ground: {count} heap(s) of earth of {name} laid over {wide} x {deep} m of the seabed.");
	}

	private static uint Mix(int x, int z)
	{
		int num = (x * 73856093) ^ (z * 19349663);
		int num2 = (num ^ (num >>> 13)) * 1540483477;
		int num3 = (num2 ^ (num2 >>> 15)) * 668265261;
		return (uint)(num3 ^ (num3 >>> 16));
	}

	private static float Bump(int wx, int wz)
	{
		return Mathf.Lerp(0.15f, 0.5f, (float)(Mix(wx, wz) & 0xFFFF) / 65535f);
	}

	private static float Roof(float wx, float wz)
	{
		float num = float.MaxValue;
		foreach (MokraGround item in All)
		{
			if (item.legs)
			{
				Vector3 vector = item.toOwn.MultiplyPoint3x4(new Vector3(wx, 0f, wz));
				float num2 = Mathf.Max(item.legsMin.x - vector.x, 0f, vector.x - item.legsMax.x);
				float num3 = Mathf.Max(item.legsMin.y - vector.z, 0f, vector.z - item.legsMax.y);
				num = Mathf.Min(num, -0.3f + 0.5f * Mathf.Sqrt(num2 * num2 + num3 * num3));
			}
		}
		return num;
	}

	internal static float Top(Vector3 at)
	{
		float num = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
		int num2 = Mathf.FloorToInt(at.x);
		int num3 = Mathf.FloorToInt(at.z);
		float num4 = at.x - (float)num2;
		float num5 = at.z - (float)num3;
		List<Vector3> levels = Levels();
		float num6 = Height(num2, num3);
		float num7 = Height(num2 + 1, num3);
		float num8 = Height(num2, num3 + 1);
		float num9 = Height(num2 + 1, num3 + 1);
		float a = Mathf.Lerp(Mathf.Lerp(num6, num7, num4), Mathf.Lerp(num8, num9, num4), num5);
		float a2 = ((num4 + num5 <= 1f) ? (num6 + (num7 - num6) * num4 + (num8 - num6) * num5) : (num9 + (num8 - num9) * (1f - num4) + (num7 - num9) * (1f - num5)));
		float b = ((num4 >= num5) ? (num6 + (num7 - num6) * num4 + (num9 - num7) * num5) : (num6 + (num9 - num8) * num4 + (num8 - num6) * num5));
		return num + Mathf.Min(a, Mathf.Min(a2, b));
		float Height(int px, int pz)
		{
			return Mathf.Min(InLevel(levels, px, pz) ? 0.35f : Bump(px, pz), Roof(px, pz));
		}
	}

	internal static float Stand(Vector3 at)
	{
		if (!CampGroundPad.TryGround(at, out var height))
		{
			return Top(at);
		}
		return Mathf.Max(height, Top(at));
	}

	internal static bool Earth(Vector3 at, out float height)
	{
		height = 0f;
		if (ZoneSystem.instance == null)
		{
			return false;
		}
		int num = Mathf.FloorToInt(at.x);
		int num2 = Mathf.FloorToInt(at.z);
		float t = at.x - (float)num;
		float t2 = at.z - (float)num2;
		float num3 = float.MinValue;
		foreach (MokraGround item in All)
		{
			if (item.field == null && item.heaps.Count > 0)
			{
				item.Lay();
			}
			float[] array = item.field;
			if (array != null && num >= item.minX && num2 >= item.minZ && num + 1 < item.minX + item.wide && num2 + 1 < item.minZ + item.deep)
			{
				int num4 = (num2 - item.minZ) * item.wide + num - item.minX;
				float a = Mathf.Min(array[num4], Roof(num, num2));
				float b = Mathf.Min(array[num4 + 1], Roof(num + 1, num2));
				float a2 = Mathf.Min(array[num4 + item.wide], Roof(num, num2 + 1));
				float b2 = Mathf.Min(array[num4 + item.wide + 1], Roof(num + 1, num2 + 1));
				num3 = Mathf.Max(num3, Mathf.Lerp(Mathf.Lerp(a, b, t), Mathf.Lerp(a2, b2, t), t2));
			}
		}
		if (num3 == float.MinValue)
		{
			return false;
		}
		height = ZoneSystem.instance.m_waterLevel + num3;
		return true;
	}

	internal static void Apply(Heightmap map)
	{
		if (All.Count == 0 || map.IsDistantLod || map.m_scale != 1f || ZoneSystem.instance == null)
		{
			return;
		}
		Vector3 position = map.transform.position;
		int num = map.m_width / 2;
		int num2 = Mathf.RoundToInt(position.x) - num;
		int num3 = Mathf.RoundToInt(position.z) - num;
		float num4 = ZoneSystem.instance.m_waterLevel - position.y;
		foreach (MokraGround item in All)
		{
			float[] array = item.field;
			if (array == null)
			{
				continue;
			}
			int num5 = Mathf.Max(item.minX, num2);
			int num6 = Mathf.Min(item.minX + item.wide - 1, num2 + map.m_width);
			int num7 = Mathf.Max(item.minZ, num3);
			int num8 = Mathf.Min(item.minZ + item.deep - 1, num3 + map.m_width);
			for (int i = num7; i <= num8; i++)
			{
				for (int j = num5; j <= num6; j++)
				{
					float num9 = num4 + Mathf.Min(array[(i - item.minZ) * item.wide + j - item.minX], Roof(j, i));
					if (num9 > map.GetHeight(j - num2, i - num3))
					{
						map.SetHeight(j - num2, i - num3, num9);
					}
				}
			}
		}
	}
}
