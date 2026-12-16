using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class CampSlopes : MonoBehaviour
{
	internal const float Steepest = 0.7f;

	internal const float RampRise = 0.364f;

	internal const float RampHalf = 4f;

	internal const float RampSide = 0.598f;

	internal const float RampLean = 0.6086956f;

	internal const float RampLength = 33f;

	internal const float Tallest = 24f;

	internal const float Held = 68.57143f;

	internal const float Released = 36f;

	internal const float Easing = 0.04f;

	public Vector4[] Discs = Array.Empty<Vector4>();

	public Vector4[] Keep = Array.Empty<Vector4>();

	public bool Ramp;

	public Vector3 RampFrom;

	public Vector3 RampOut;

	private static readonly List<CampSlopes> All = new List<CampSlopes>();

	private static readonly List<Heightmap> Maps = new List<Heightmap>();

	private Vector3[] discs = Array.Empty<Vector3>();

	private Vector3[] keep = Array.Empty<Vector3>();

	private bool ramp;

	private Vector3 from;

	private Vector3 along;

	private float start;

	private Vector3 middle;

	private float reach;

	private float level;

	private Vector3 seenAt;

	private float seenYaw;

	private bool laid;

	private bool known;

	internal void Add(Vector3 own, float radius)
	{
		Vector4[] array = new Vector4[Discs.Length + 1];
		Discs.CopyTo(array, 0);
		array[Discs.Length] = new Vector4(own.x, own.z, radius, 0f);
		Discs = array;
		if (known)
		{
			if (laid)
			{
				Poke();
			}
			Lay();
			if (laid)
			{
				Poke();
			}
		}
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		Lay();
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
		laid = false;
		known = false;
	}

	private void LateUpdate()
	{
		Vector3 position = transform.position;
		if (!known || !((position - seenAt).sqrMagnitude < 0.0001f) || !(Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, seenYaw)) < 0.1f))
		{
			if (laid)
			{
				Poke();
			}
			Lay();
			if (laid)
			{
				Poke();
			}
		}
	}

	private void Lay()
	{
		seenAt = transform.position;
		seenYaw = transform.eulerAngles.y;
		middle = seenAt;
		level = seenAt.y;
		discs = ToWorld(Discs, out var far);
		keep = ToWorld(Keep, out var _);
		reach = far + 68.57143f + 36f;
		ramp = Ramp && discs.Length != 0 && new Vector2(RampOut.x, RampOut.z).sqrMagnitude > 0.0001f;
		if (ramp)
		{
			from = transform.TransformPoint(new Vector3(RampFrom.x, 0f, RampFrom.z));
			along = transform.TransformDirection(new Vector3(RampOut.x, 0f, RampOut.z));
			along.y = 0f;
			along.Normalize();
			start = 0f;
			Vector3[] array = discs;
			for (int i = 0; i < array.Length; i++)
			{
				Vector3 vector = array[i];
				float num = from.x - vector.x;
				float num2 = from.z - vector.z;
				float num3 = num * along.x + num2 * along.z;
				float num4 = num3 * num3 - (num * num + num2 * num2 - vector.y * vector.y);
				if (!(num4 < 0f))
				{
					start = Mathf.Max(start, 0f - num3 + Mathf.Sqrt(num4));
				}
			}
		}
		laid = discs.Length != 0;
		known = true;
	}

	private Vector3[] ToWorld(Vector4[] own, out float far)
	{
		far = 0f;
		Vector3[] array = new Vector3[own.Length];
		for (int i = 0; i < own.Length; i++)
		{
			Vector3 v = transform.TransformPoint(new Vector3(own[i].x, 0f, own[i].y));
			array[i] = new Vector3(v.x, own[i].z, v.z);
			far = Mathf.Max(far, Utils.DistanceXZ(v, transform.position) + own[i].z);
		}
		return array;
	}

	private void Poke()
	{
		if (WorldGenerator.instance == null || HeightmapBuilder.instance == null || reach <= 0f)
		{
			return;
		}
		Maps.Clear();
		Heightmap.FindHeightmap(middle, reach, Maps);
		foreach (Heightmap map in Maps)
		{
			if (map != null)
			{
				map.Poke(2);
			}
		}
		Maps.Clear();
	}

	private float Band(float x, float z)
	{
		float num = float.MaxValue;
		Vector3[] array = discs;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			float num2 = x - vector.x;
			float num3 = z - vector.z;
			num = Mathf.Min(num, Mathf.Sqrt(num2 * num2 + num3 * num3) - vector.y);
		}
		if (num >= 104.57143f)
		{
			return -1f;
		}
		array = keep;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector2 = array[i];
			float num4 = x - vector2.x;
			float num5 = z - vector2.z;
			if (num4 * num4 + num5 * num5 < vector2.y * vector2.y)
			{
				return -1f;
			}
		}
		if (num <= 0f)
		{
			return 0f;
		}
		float num6 = num * 0.7f;
		if (ramp)
		{
			float num7 = x - from.x;
			float num8 = z - from.z;
			float num9 = num7 * along.x + num8 * along.z - start;
			if (num9 > 0f)
			{
				float num10 = Mathf.Max(0f, Mathf.Abs(num7 * along.z - num8 * along.x) - 4f);
				float num11 = num9 - 33f;
				num6 = Mathf.Min(num6, (num9 - 0.6086956f * num10 <= 33f) ? (num9 * 0.364f + num10 * 0.598f) : (12.012f + 0.7f * Mathf.Sqrt(num11 * num11 + num10 * num10)));
			}
		}
		float num12 = num - 68.57143f;
		if (!(num12 > 0f))
		{
			return num6;
		}
		return num6 + num12 * num12 * 0.04f;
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
		foreach (CampSlopes item in All)
		{
			if (!item.laid)
			{
				continue;
			}
			int num4 = Mathf.Max(Mathf.FloorToInt(item.middle.x - item.reach), num2);
			int num5 = Mathf.Min(Mathf.CeilToInt(item.middle.x + item.reach), num2 + map.m_width);
			int num6 = Mathf.Max(Mathf.FloorToInt(item.middle.z - item.reach), num3);
			int num7 = Mathf.Min(Mathf.CeilToInt(item.middle.z + item.reach), num3 + map.m_width);
			float num8 = item.level - position.y;
			for (int i = num6; i <= num7; i++)
			{
				for (int j = num4; j <= num5; j++)
				{
					float num9 = item.Band(j, i);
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
