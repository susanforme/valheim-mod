using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevCastleShape : LevShape
{
	private struct Lobe
	{
		internal float X;

		internal float Z;

		internal float R;

		internal Lobe(float x, float z, float r)
		{
			X = x;
			Z = z;
			R = r;
		}
	}

	internal const float Top = 4f;

	internal const float Meadow = 3.2f;

	internal const float BeachHalf = 18f;

	internal const float BeachFrom = 42f;

	private const float Shore = 0.3f;

	private const float Rim = -4f;

	private const float RimRun = 8f;

	private const float Blend = 6f;

	private const float Front = 57.5f;

	internal readonly int Half;

	private readonly int Side;

	private readonly float grow;

	private readonly float coastGrow;

	private readonly float apron;

	internal readonly bool Mountain;

	private readonly bool swamp;

	private readonly LevLayout layout;

	internal const float Summit = 30f;

	private const float Foot = 6f;

	private readonly List<Vector2> climb = new List<Vector2>();

	internal readonly List<Vector3> CabinPads = new List<Vector3>();

	internal Vector3 GardenPad;

	private const float Apron = 38f;

	private readonly float[] coast;

	private readonly List<Lobe> lobes = new List<Lobe>();

	private readonly float noiseX;

	private readonly float noiseZ;

	private readonly float beachX;

	private static readonly Vector2[] Way = new Vector2[9]
	{
		new Vector2(0f, 11f),
		new Vector2(0.5f, 16f),
		new Vector2(4f, 21f),
		new Vector2(8f, 27f),
		new Vector2(9f, 34f),
		new Vector2(7.5f, 40f),
		new Vector2(3.5f, 45f),
		new Vector2(1.5f, 49f),
		new Vector2(2f, 51f)
	};

	private readonly List<Vector2> road = new List<Vector2>();

	internal static readonly Vector2 DigSite = new Vector2(36f, 28f);

	internal readonly float[] HarbourYaw = new float[3];

	internal readonly Vector3[] HarbourCentre = new Vector3[3];

	private static readonly Vector2[] MistvaleWall = new Vector2[19]
	{
		new Vector2(0f, 7.62f),
		new Vector2(-0.16f, 5.89f),
		new Vector2(0.18f, 4.16f),
		new Vector2(1.17f, 2.69f),
		new Vector2(2.64f, 1.7f),
		new Vector2(4.37f, 1.36f),
		new Vector2(6.1f, 1.7f),
		new Vector2(7.57f, 2.69f),
		new Vector2(8.55f, 4.16f),
		new Vector2(8.9f, 5.89f),
		new Vector2(10.9f, 7.3f),
		new Vector2(14.4f, 14.6f),
		new Vector2(16.1f, 16.8f),
		new Vector2(14.6f, 18.5f),
		new Vector2(12f, 22f),
		new Vector2(9.1f, 25.4f),
		new Vector2(8.4f, 25.7f),
		new Vector2(1.4f, 22.4f),
		new Vector2(0f, 21.3f)
	};

	private static readonly Vector2[] MistBridgePads = new Vector2[2]
	{
		new Vector2(-30f, 36f),
		new Vector2(25f, -36f)
	};

	internal LevCastleShape(int seed, LevLayout layout, bool mountain, bool swamp = false)
	{
		mountain = mountain && !layout.Flat;
		this.layout = layout;
		Mountain = mountain;
		this.swamp = swamp && !mountain;
		grow = layout.Grow;
		coastGrow = grow + (mountain ? layout.Swell : 0f);
		apron = (mountain ? layout.MountainApron : ((layout.Apron > 0f) ? layout.Apron : 38f));
		Half = (mountain ? 127 : layout.Half);
		Side = Half * 2 + 1;
		coast = new float[Side * Side];
		Width = Half * 2;
		Reach = 90f + coastGrow;
		BodyScale = 0f;
		Sand = (layout.TwoIslands ? 0.6f : 1.6f);
		System.Random rng = new System.Random(seed);
		Func<float, float, float> func = (float a, float b) => a + (b - a) * (float)rng.NextDouble();
		lobes.Add(new Lobe(0f, 0f, 34f));
		lobes.Add(new Lobe(-26f, 6f, 19f));
		lobes.Add(new Lobe(27f, 8f, 19f));
		lobes.Add(new Lobe(0f, -27f, 26f));
		lobes.Add(new Lobe(24f, -15f, 16f));
		lobes.Add(new Lobe(-23f, -15f, 15f));
		lobes.Add(new Lobe(0f, 30f, 25f));
		lobes.Add(new Lobe(-9f, 43f, 17f));
		lobes.Add(new Lobe(9f, 43f, 17f));
		for (int num = -1; num <= 1; num += 2)
		{
			lobes.Add(new Lobe((float)num * func(25f, 30f), func(30f, 36f), func(13f, 16f)));
			lobes.Add(new Lobe((float)num * func(28f, 36f), func(47f, 54f), func(9f, 13f)));
		}
		int num2 = 3 + rng.Next(3);
		for (int num3 = 0; num3 < num2; num3++)
		{
			float f = func(70f, 290f) * (MathF.PI / 180f);
			float num4 = func(30f, 42f);
			lobes.Add(new Lobe(Mathf.Sin(f) * num4, Mathf.Cos(f) * num4, func(8f, 14f)));
		}
		noiseX = func(0f, 500f);
		noiseZ = func(0f, 500f);
		beachX = func(-3f, 3f);
		if (coastGrow > 0f)
		{
			for (int num5 = 0; num5 < lobes.Count; num5++)
			{
				Lobe lobe = lobes[num5];
				Vector2 vector = new Vector2(lobe.X, lobe.Z);
				if (vector.sqrMagnitude < 1f)
				{
					lobe.R += coastGrow;
				}
				else
				{
					vector += vector.normalized * coastGrow;
				}
				lobes[num5] = new Lobe(vector.x, vector.y, lobe.R);
			}
		}
		if (layout.Disc > 0f)
		{
			lobes.Add(new Lobe(0f, 0f, layout.Disc));
		}
		Measure();
		if (layout.MistKeep)
		{
			System.Random random = new System.Random(seed * 31 + 515);
			for (int num6 = 0; num6 < 3; num6++)
			{
				float num7 = 90f * (float)(num6 + 1) + (float)random.NextDouble() * 18f - 9f;
				Vector3 vector2 = Quaternion.Euler(0f, num7, 0f) * Vector3.forward;
				HarbourYaw[num6] = num7;
				HarbourCentre[num6] = CoastPoint(vector2) + vector2 * 4f;
			}
		}
		if (mountain)
		{
			LayClimb();
			LayPads();
		}
		else
		{
			LayRoad();
		}
	}

	private float Out(float x, float z)
	{
		if (layout == LevLayout.Castle)
		{
			return Mathf.Sqrt(x * x + z * z);
		}
		return Mathf.Pow(x * x * x * x + z * z * z * z, 0.25f);
	}

	private float TopEdge(float angle)
	{
		return layout.Plateau + Noise(Mathf.Sin(angle) * 20f, Mathf.Cos(angle) * 20f, 0.11f, 131f) * 5f;
	}

	private float CliffWidth(float angle)
	{
		return 6f + Noise(Mathf.Sin(angle) * 20f, Mathf.Cos(angle) * 20f, 0.09f, 171f) * 4f;
	}

	private Vector2 Round(float angle, float far)
	{
		Vector2 vector = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
		return vector * (far / Out(vector.x, vector.y));
	}

	private void LayClimb()
	{
		for (int i = 0; i <= 240; i++)
		{
			float num = (float)i / 240f;
			float angle = num * 300f * (MathF.PI / 180f);
			climb.Add(Round(angle, Mathf.Lerp(TopEdge(angle) + CliffWidth(angle) + 2f, TopEdge(angle) - 1.5f, num)));
		}
	}

	internal Vector3 ClimbPoint(float share)
	{
		if (climb.Count == 0)
		{
			return Vector3.zero;
		}
		Vector2 vector = climb[Mathf.Clamp(Mathf.RoundToInt(share * (float)(climb.Count - 1)), 0, climb.Count - 1)];
		return new Vector3(vector.x, Mathf.Lerp(6f, 30f, share), vector.y);
	}

	private float ClimbDistance(float x, float z, out float share)
	{
		share = 0f;
		float num = 10000f;
		Vector2 vector = new Vector2(x, z);
		for (int i = 0; i < climb.Count - 1; i++)
		{
			Vector2 vector2 = climb[i];
			float num2 = x - vector2.x;
			float num3 = z - vector2.y;
			if (!(num2 * num2 + num3 * num3 > 100f))
			{
				Vector2 vector3 = climb[i + 1] - vector2;
				float num4 = ((vector3.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(vector - vector2, vector3) / vector3.sqrMagnitude) : 0f);
				float sqrMagnitude = (vector - vector2 - vector3 * num4).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					share = ((float)i + num4) / (float)(climb.Count - 1);
				}
			}
		}
		return Mathf.Sqrt(num);
	}

	private void LayPads()
	{
		float[] array = new float[4] { 100f, 180f, 260f, 140f };
		foreach (float num in array)
		{
			float angle = num * (MathF.PI / 180f);
			float num2 = TopEdge(angle) + CliffWidth(angle) + 10f;
			float num3;
			for (num3 = num2; num3 < 120f; num3++)
			{
				Vector2 vector = Round(angle, num3 + 1f);
				if (Inland(vector.x, vector.y) < 8f)
				{
					break;
				}
			}
			Vector2 vector2 = Round(angle, (num2 + num3) / 2f);
			Vector3 vector3 = new Vector3(vector2.x, Rise(vector2.x, vector2.y, Base(vector2.x, vector2.y), pads: false), vector2.y);
			if (num == 140f)
			{
				GardenPad = vector3;
			}
			else
			{
				CabinPads.Add(vector3);
			}
		}
	}

	private float Rise(float x, float z, float low, bool pads)
	{
		float num = Out(x, z);
		float angle = Mathf.Atan2(x, z);
		float num2 = TopEdge(angle);
		float num3 = CliffWidth(angle);
		float num4;
		if (num <= num2)
		{
			num4 = 30f;
		}
		else if (num < num2 + num3)
		{
			float num5 = (num - num2) / num3;
			num4 = Mathf.Lerp(30f, 6f, LevShape.Smooth(num5)) + (Noise(x, z, 0.35f, 101f) - 0.5f) * 3f * Mathf.Sin(MathF.PI * num5);
		}
		else
		{
			num4 = Mathf.Lerp(6f, low, LevShape.Smooth((num - num2 - num3) / 8f));
		}
		float num6 = Inland(x, z);
		if (num6 < 4f)
		{
			num4 = Mathf.Lerp(low, num4, LevShape.Smooth(num6 / 4f));
		}
		if (num > num2 - 6f && num < num2 + num3 + 8f)
		{
			float num7 = ClimbDistance(x, z, out var share);
			if (num7 < 4f)
			{
				num4 = Mathf.Lerp(num4, Mathf.Lerp(6f, 30f, share), (num7 <= 2.5f) ? 1f : (1f - (num7 - 2.5f) / 1.5f));
			}
		}
		if (pads)
		{
			for (int i = 0; i <= CabinPads.Count; i++)
			{
				Vector3 vector = ((i < CabinPads.Count) ? CabinPads[i] : GardenPad);
				if (!(vector == Vector3.zero))
				{
					float num8 = ((i < CabinPads.Count) ? 8f : 6f);
					float magnitude = new Vector2(x - vector.x, z - vector.z).magnitude;
					if (magnitude < num8 + 4f)
					{
						num4 = Mathf.Lerp(num4, vector.y, (magnitude <= num8) ? 1f : (1f - LevShape.Smooth((magnitude - num8) / 4f)));
					}
				}
			}
		}
		return num4;
	}

	internal bool OnSummit(float x, float z)
	{
		if (Mountain)
		{
			return Out(x, z) <= TopEdge(Mathf.Atan2(x, z)) - 1f;
		}
		return false;
	}

	internal bool Steep(float x, float z)
	{
		if (!Mountain)
		{
			return false;
		}
		float num = Out(x, z);
		float angle = Mathf.Atan2(x, z);
		float num2 = TopEdge(angle);
		if (num > num2 - 1f)
		{
			return num < num2 + CliffWidth(angle) + 2f;
		}
		return false;
	}

	private void Measure()
	{
		bool[] array = new bool[Side * Side];
		for (int i = 0; i < Side; i++)
		{
			for (int j = 0; j < Side; j++)
			{
				array[i * Side + j] = Rough(j - Half, i - Half) > 0f;
			}
		}
		float[] array2 = Distance(array, target: false);
		float[] array3 = Distance(array, target: true);
		for (int k = 0; k < coast.Length; k++)
		{
			coast[k] = (array[k] ? (array2[k] - 0.5f) : (0.5f - array3[k]));
		}
	}

	private float[] Distance(bool[] land, bool target)
	{
		float[] array = new float[Side * Side];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = ((land[i] == target) ? 0f : 1000f);
		}
		for (int j = 0; j < 2; j++)
		{
			int num = ((j == 0) ? 1 : (-1));
			int num2 = ((j != 0) ? (Side - 1) : 0);
			for (int k = num2; k >= 0 && k < Side; k += num)
			{
				for (int l = num2; l >= 0 && l < Side; l += num)
				{
					int num3 = k * Side + l;
					int num4 = l - num;
					int num5 = k - num;
					bool num6 = num4 >= 0 && num4 < Side;
					bool flag = num5 >= 0 && num5 < Side;
					if (num6)
					{
						array[num3] = Mathf.Min(array[num3], array[num3 - num] + 1f);
					}
					if (flag)
					{
						array[num3] = Mathf.Min(array[num3], array[num5 * Side + l] + 1f);
					}
					if (num6 & flag)
					{
						array[num3] = Mathf.Min(array[num3], array[num5 * Side + num4] + 1.414f);
					}
					int num7 = l + num;
					if (flag && num7 >= 0 && num7 < Side)
					{
						array[num3] = Mathf.Min(array[num3], array[num5 * Side + num7] + 1.414f);
					}
				}
			}
		}
		return array;
	}

	internal override bool Meshed(float x, float z)
	{
		if (Mathf.Abs(x) < (float)(Half - 1) && Mathf.Abs(z) < (float)(Half - 1))
		{
			return Inland(x, z) >= 0f - apron;
		}
		return false;
	}

	internal override float GroundHeight(float x, float z, float floor)
	{
		float num = Inland(x, z);
		if (num >= -8f)
		{
			return Height(x, z);
		}
		if (!Meshed(x, z))
		{
			return float.NaN;
		}
		return Mathf.Lerp(-4f, floor - 0.5f, LevShape.Smooth((0f - num - 8f) / (apron - 8f)));
	}

	internal float Inland(float x, float z)
	{
		float num = Mathf.Clamp(x + (float)Half, 0f, (float)Side - 1.001f);
		float num2 = Mathf.Clamp(z + (float)Half, 0f, (float)Side - 1.001f);
		int num3 = (int)num;
		int num4 = (int)num2;
		float t = num - (float)num3;
		float t2 = num2 - (float)num4;
		float a = Mathf.Lerp(coast[num4 * Side + num3], coast[num4 * Side + num3 + 1], t);
		float b = Mathf.Lerp(coast[(num4 + 1) * Side + num3], coast[(num4 + 1) * Side + num3 + 1], t);
		return Mathf.Lerp(a, b, t2);
	}

	private void LayRoad()
	{
		for (int i = 0; i < Way.Length - 1; i++)
		{
			Vector2 vector = Way[Mathf.Max(0, i - 1)];
			Vector2 vector2 = Way[i];
			Vector2 vector3 = Way[i + 1];
			Vector2 vector4 = Way[Mathf.Min(Way.Length - 1, i + 2)];
			for (int j = 0; j < 8; j++)
			{
				float num = (float)j / 8f;
				float num2 = num * num;
				float num3 = num2 * num;
				Vector2 item = 0.5f * (2f * vector2 + (vector3 - vector) * num + (2f * vector - 5f * vector2 + 4f * vector3 - vector4) * num2 + (3f * vector2 - vector - 3f * vector3 + vector4) * num3);
				item.x += (Noise(0f, item.y, 0.17f, 23f) - 0.5f) * 1.8f;
				road.Add(item);
			}
		}
	}

	internal float RoadDistance(float x, float z)
	{
		if (layout.TwoIslands)
		{
			return 100f;
		}
		if (Mountain)
		{
			float num = ClimbDistance(x, z, out var _);
			Vector2 vector = ((climb.Count > 0) ? climb[0] : Vector2.zero);
			float num2 = 52f + coastGrow;
			if (z >= vector.y - 1f && z <= num2)
			{
				num = Mathf.Min(num, Mathf.Abs(x - vector.x - (Noise(0f, z, 0.12f, 211f) - 0.5f) * 4f * Mathf.Clamp01((z - vector.y) / 6f)));
			}
			return num;
		}
		if (x < -14f || x > 22f || z < 4f + grow || z > 58f + grow)
		{
			return 100f;
		}
		Vector2 vector2 = new Vector2(x, z - grow);
		float num3 = 10000f;
		for (int i = 0; i < road.Count - 1; i++)
		{
			Vector2 vector3 = road[i + 1] - road[i];
			float num4 = ((vector3.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(vector2 - road[i], vector3) / vector3.sqrMagnitude) : 0f);
			num3 = Mathf.Min(num3, (vector2 - road[i] - vector3 * num4).sqrMagnitude);
		}
		return Mathf.Sqrt(num3);
	}

	internal Color Paint(float x, float z)
	{
		Color result = new Color(0f, 0f, 0f, 1f);
		if ((!Mountain && (Mathf.Abs(x) > 30f + grow || z < -30f - grow || z > 60f + grow)) || Inland(x, z) < 1f)
		{
			return result;
		}
		float num = Noise(x, z, 0.16f, 3f);
		float num2 = Noise(x, z, 0.55f, 41f);
		float num3 = ((layout.DirtX > 0f) ? Mathf.Max(Mathf.Abs(x) - layout.DirtX, Mathf.Abs(z) - layout.DirtZ) : (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 16f - grow));
		float num4 = LevShape.Smooth(((num - 0.5f) * 8f + (num2 - 0.5f) * 3f - num3) / 3f);
		if (num3 > -4f && num2 > 0.66f)
		{
			num4 *= 0.25f;
		}
		float num5 = RoadDistance(x, z);
		float num6 = 1.2f + (Noise(x, z, 0.21f, 63f) - 0.5f) * 0.8f;
		float num7 = LevShape.Smooth((num6 + 0.6f - num5) / 0.9f);
		if (num5 > num6 * 0.45f && Noise(x, z, 0.62f, 87f) > 0.6f)
		{
			num7 *= 0.25f;
		}
		float num8 = num7 * LevShape.Smooth((Noise(x, z, 0.3f, 19f) - 0.4f) / 0.18f);
		return new Color(Mathf.Max(num4 * (1f - num8), num7 * (1f - num8)), 0f, num8, 1f);
	}

	private float Rough(float x, float z)
	{
		float num = 1000f;
		foreach (Lobe lobe in lobes)
		{
			float num2 = x - lobe.X;
			float num3 = z - lobe.Z;
			float num4 = Mathf.Sqrt(num2 * num2 + num3 * num3) - lobe.R;
			float num5 = Mathf.Clamp01(0.5f + 0.5f * (num - num4) / 6f);
			num = Mathf.Lerp(num, num4, num5) - 6f * num5 * (1f - num5);
		}
		float num6 = (Mathf.PerlinNoise(x * 0.07f + noiseX, z * 0.07f + noiseZ) - 0.5f) * 9f + (Mathf.PerlinNoise(x * 0.19f + noiseZ, z * 0.19f + noiseX) - 0.5f) * 3f;
		float num7 = 0f - (num + num6);
		if (z > 36f + coastGrow)
		{
			float t = (1f - LevShape.Smooth((Mathf.Abs(x - beachX) - 13f) / 13f)) * LevShape.Smooth((z - 36f - coastGrow) / 14f);
			float num8 = 57.5f + coastGrow + (x - beachX) * (x - beachX) / 90f + (Noise(x, 0f, 0.11f, 5f) - 0.5f) * 6f + (Noise(x, 0f, 0.33f, 17f) - 0.5f) * 2f;
			num7 = Mathf.Lerp(num7, num8 - z, t);
		}
		if (layout.TwoIslands)
		{
			num7 = Mathf.Min(num7, layout.CutZ - z + (Noise(x, 0f, 0.2f, 41f) - 0.5f) * 1.5f);
			float num9 = x - layout.Islet.x;
			float num10 = z - layout.Islet.y;
			num7 = Mathf.Max(num7, layout.IsletRadius - Mathf.Sqrt(num9 * num9 + num10 * num10) + num6 * 0.25f);
		}
		return num7;
	}

	private float Beach(float x, float z, out float back)
	{
		float num = (x - beachX) / 20f;
		back = 41f + coastGrow + num * num * 6f + (Noise(x, 0f, 0.13f, 31f) - 0.5f) * 6f;
		float num2 = 15f + Noise(0f, z, 0.11f, 77f) * 7f;
		return (1f - LevShape.Smooth((Mathf.Abs(x - beachX) - num2) / 9f)) * LevShape.Smooth((z - (back - 4f)) / 5f) * LevShape.Smooth((z - 40f - coastGrow) / 4f);
	}

	private float Noise(float x, float z, float scale, float shift)
	{
		return Mathf.PerlinNoise(x * scale + noiseX + shift, z * scale + noiseZ + shift);
	}

	internal bool OnBeach(float x, float z)
	{
		if (z < 41f + coastGrow || Inland(x, z) < 0f || Beach(x, z, out var _) < 0.5f)
		{
			return false;
		}
		float num = Height(x, z);
		if (!float.IsNaN(num))
		{
			return num <= Sand + 0.1f;
		}
		return false;
	}

	internal override float Height(float x, float z)
	{
		if (x * x + z * z > (84f + coastGrow) * (84f + coastGrow))
		{
			return float.NaN;
		}
		float num = Inland(x, z);
		if (num < -8f)
		{
			return float.NaN;
		}
		if (num < 0f)
		{
			return Mathf.Lerp(0.3f, -4f, LevShape.Smooth((0f - num) / 8f));
		}
		if (!Mountain)
		{
			return Base(x, z);
		}
		return Rise(x, z, Base(x, z), pads: true);
	}

	private float Base(float x, float z)
	{
		float num = Inland(x, z);
		if (num < 0f)
		{
			return Mathf.Lerp(0.3f, -4f, LevShape.Smooth((0f - num) / 8f));
		}
		float num2 = ((grow > 0f) ? (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - grow) : Mathf.Sqrt(x * x + z * z));
		float num3;
		if (layout.TwoIslands)
		{
			num3 = layout.Low;
		}
		else
		{
			num3 = (swamp ? 2.5f : 4f);
		}
		float b;
		if (layout.TwoIslands)
		{
			b = layout.Low;
		}
		else
		{
			b = (swamp ? 1.8f : 3.2f);
		}
		float num4;
		if (Mountain)
		{
			num4 = 3.2f;
		}
		else
		{
			num4 = ((num2 <= 16f) ? num3 : Mathf.Lerp(num3, b, LevShape.Smooth((num2 - 16f) / 7f)));
		}
		float num5 = (layout.TwoIslands ? (layout.ShoreRun + (Noise(x, z, 0.06f, 11f) - 0.5f) * 2f) : (4f + Noise(x, z, 0.06f, 11f) * 10f));
		float num6 = ((num < num5) ? Mathf.Lerp(0.3f, num4, LevShape.Smooth(num / num5)) : num4);
		float num7 = Beach(x, z, out var back);
		if (num7 > 0f)
		{
			float b2 = Mathf.Lerp(2.3f, 1.1f, LevShape.Smooth((z - back) / 7f));
			num6 = Mathf.Lerp(num6, Mathf.Min(num6, b2), num7);
		}
		float num8 = Mathf.Max(num7, 1f - LevShape.Smooth((num - num5 * 0.5f) / (num5 * 0.7f))) * LevShape.Smooth(num / 2f);
		num6 += ((Noise(x, z, 0.21f, 53f) - 0.5f) * 0.55f + (Noise(x, z, 0.55f, 91f) - 0.5f) * 0.2f) * num8;
		if (layout.Scattered && !Mountain)
		{
			num6 = Mathf.Lerp(num6, num3, 1f - LevShape.Smooth((layout.FromBuilding(x, z) - 3f) / 4f));
		}
		if (!layout.MistKeep)
		{
			return num6;
		}
		return MistRelief(x, z, num6, num, num7);
	}

	private float MistRelief(float x, float z, float baseHeight, float inland, float beach)
	{
		float num = Mathf.Max(Mathf.Abs(x) - layout.BoxX, Mathf.Abs(z) - layout.BoxZ);
		float num2 = LevShape.Smooth((inland - 8f) / 12f);
		float num3 = LevShape.Smooth((num - 1f) / 10f) * LevShape.Smooth((RoadDistance(x, z) - 2f) / 5f);
		float num4 = 1f - Mathf.Abs(2f * Noise(x, z, 0.052f, 71f) - 1f);
		float num5 = 10f * num4 * num4 + (Noise(x, z, 0.08f, 35f) - 0.55f) * 7f - 2f;
		float num6 = LevShape.Smooth((Vector2.Distance(new Vector2(x, z), DigSite) - 14f) / 6f);
		Vector2[] mistBridgePads = MistBridgePads;
		foreach (Vector2 b in mistBridgePads)
		{
			num6 *= LevShape.Smooth((Vector2.Distance(new Vector2(x, z), b) - 20f) / 8f);
		}
		float ground = baseHeight + num5 * num3 * num2 * num6 * (1f - beach);
		if (layout == LevLayout.Mistvale)
		{
			ground = MistvaleBank(x, z, ground);
		}
		return HarbourGround(x, z, ground);
	}

	internal Vector3 CoastPoint(Vector3 direction)
	{
		float num = 0f;
		float num2 = (float)Half - 1f;
		for (int i = 0; i < 10; i++)
		{
			float num3 = (num + num2) * 0.5f;
			if (Inland(direction.x * num3, direction.z * num3) >= 0f)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		return direction * num;
	}

	private float HarbourGround(float x, float z, float ground)
	{
		Vector3[] harbourCentre = HarbourCentre;
		for (int i = 0; i < harbourCentre.Length; i++)
		{
			Vector3 vector = harbourCentre[i];
			Vector2 normalized = new Vector2(vector.x, vector.z).normalized;
			Vector2 lhs = new Vector2(x - vector.x, z - vector.z);
			float num = Mathf.Abs(lhs.x * normalized.y - lhs.y * normalized.x);
			float num2 = Vector2.Dot(lhs, normalized);
			float num3 = Mathf.Max(num - 7f, Mathf.Max(-26f - num2, num2 + 11f));
			ground = Mathf.Lerp(1.15f, ground, LevShape.Smooth(num3 / 4f));
			float num4 = Mathf.Max(num - 8f, Mathf.Max(-13f - num2, num2 - 5f));
			ground = Mathf.Lerp(Mathf.Min(ground, 1.15f), ground, LevShape.Smooth(num4 / 4f));
		}
		return ground;
	}

	private static float WallDistance(Vector2 p, out Vector2 closest)
	{
		bool flag = false;
		float num = float.MaxValue;
		closest = p;
		for (int i = 0; i < MistvaleWall.Length; i++)
		{
			Vector2 vector = MistvaleWall[i];
			Vector2 vector2 = MistvaleWall[(i + 1) % MistvaleWall.Length];
			if (vector.y > p.y != vector2.y > p.y && p.x < vector.x + (p.y - vector.y) * (vector2.x - vector.x) / (vector2.y - vector.y))
			{
				flag = !flag;
			}
			Vector2 vector3 = vector2 - vector;
			Vector2 vector4 = vector + vector3 * Mathf.Clamp01(Vector2.Dot(p - vector, vector3) / vector3.sqrMagnitude);
			float sqrMagnitude = (p - vector4).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				closest = vector4;
				num = sqrMagnitude;
			}
		}
		return (flag ? (-1f) : 1f) * Mathf.Sqrt(num);
	}

	internal Vector3 MistvaleWallOffset(Vector3 local)
	{
		Vector2 vector = new Vector2(local.x + layout.BlueprintOrigin.x, local.z + layout.BlueprintOrigin.z);
		if (vector.x < -5f || vector.x > 21f || vector.y < -4f || vector.y > 31f)
		{
			return Vector3.zero;
		}
		float num = Mathf.Abs(WallDistance(vector, out var closest));
		if (num >= 2.83f)
		{
			return Vector3.zero;
		}
		float num2 = 0.98f * (1f - LevShape.Smooth((num - 1.415f) / 1.415f));
		Vector2 vector2 = (closest - vector) * num2;
		return new Vector3(vector2.x, 0f, vector2.y);
	}

	private float MistvaleBank(float x, float z, float ground)
	{
		Vector2 vector = new Vector2(x + layout.BlueprintOrigin.x, z + layout.BlueprintOrigin.z);
		if (vector.x < -25f || vector.x > 54f || vector.y < -25f || vector.y > 52f)
		{
			return ground;
		}
		if (WallDistance(vector, out var _) < 0f)
		{
			return ground;
		}
		float num = Mathf.Max(Mathf.Max(-1f - vector.x, vector.x - 27f), Mathf.Max(-1f - vector.y, vector.y - 27f));
		float t = 1f - LevShape.Smooth((num - 4f) / 13f);
		float num2 = Mathf.Lerp(13.5f, 15.8f, LevShape.Smooth((Vector2.Distance(b: new Vector2(3.344f, 24.844f), a: vector) - 7f) / 5f));
		float b = 4f + num2 - layout.BlueprintOrigin.y;
		float a = Mathf.Lerp(ground, b, t);
		Vector2 vector2 = new Vector2(13.28f, 21.72f);
		Vector2 vector3 = new Vector2(4.24f, -4.24f);
		float num3 = Vector2.Dot(vector - vector2, vector3) / vector3.sqrMagnitude;
		float num4 = Mathf.Clamp01(num3);
		float num5 = Vector2.Distance(b: vector2 + Mathf.Clamp(num3, -2.7f, 1f) * vector3, a: vector);
		float b2 = Mathf.Lerp(ground, 16f + 3f * num4 - layout.BlueprintOrigin.y, LevShape.Smooth((num3 + 2.7f) / 2.7f));
		float t2 = 1f - LevShape.Smooth((num5 - 1.7f) / 2.4f);
		return Mathf.Lerp(a, b2, t2);
	}

	internal Color MistPaint(float x, float z)
	{
		float num = LevShape.Smooth((RoadDistance(x, z) - 1.6f) / 2f);
		float num2 = LevShape.Smooth(Inland(x, z) / 5f) * num * Mathf.Clamp01(0.5f + (Noise(x, z, 0.076f, 112f) - 0.5f) * 2.8f);
		if (Mathf.Abs(x) < layout.BoxX && Mathf.Abs(z) < layout.BoxZ)
		{
			num2 = 0f;
		}
		float num3 = LevShape.Smooth((Vector2.Distance(new Vector2(x, z), DigSite) - 8f) / 4f);
		return new Color(1f - Mathf.Min(num, num3), 0f, 0f, num2 * num3);
	}
}
