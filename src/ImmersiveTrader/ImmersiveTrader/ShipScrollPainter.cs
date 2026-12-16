using System;
using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class ShipScrollPainter
{
	private delegate bool Inside(float x, float y);

	internal const int Cell = 128;

	private const float FaceX = 64.2f;

	private const float FaceY = 60.4f;

	private const float UpLean = 22.5f;

	private const float AcrossLean = 14.7f;

	private static readonly float[][] BiomeTints = new float[6][]
	{
		new float[3] { 0.27f, 1f, 1f },
		new float[3] { 0.49f, 1f, 0.8f },
		new float[3] { 0.17f, 0.95f, 0.9f },
		new float[3] { 0.58f, 0.9f, 1.15f },
		new float[3] { 0.08f, 1.1f, 1.25f },
		new float[3] { 0.72f, 0.8f, 1f }
	};

	private static int Row(int x, int yDown)
	{
		return (127 - yDown) * 128 + x;
	}

	private static float Lum(float r, float g, float b)
	{
		return 0.3f * r + 0.59f * g + 0.11f * b;
	}

	private static Inside Poly(params float[] xy)
	{
		return (float x, float y) =>
		{
			bool flag = false;
			int num = xy.Length / 2;
			int num2 = 0;
			int num3 = num - 1;
			while (num2 < num)
			{
				float num4 = xy[num2 * 2];
				float num5 = xy[num2 * 2 + 1];
				float num6 = xy[num3 * 2];
				float num7 = xy[num3 * 2 + 1];
				if (num5 > y != num7 > y && x < (num6 - num4) * (y - num5) / (num7 - num5) + num4)
				{
					flag = !flag;
				}
				num3 = num2++;
			}
			return flag;
		};
	}

	private static float SegmentDistance(float x, float y, float ax, float ay, float bx, float by)
	{
		float num = bx - ax;
		float num2 = by - ay;
		float num3 = Math.Max(0f, Math.Min(1f, ((x - ax) * num + (y - ay) * num2) / (num * num + num2 * num2)));
		float num4 = ax + num3 * num - x;
		float num5 = ay + num3 * num2 - y;
		return (float)Math.Sqrt(num4 * num4 + num5 * num5);
	}

	private static Inside Line(float ax, float ay, float bx, float by, float width)
	{
		return (float x, float y) => SegmentDistance(x, y, ax, ay, bx, by) <= width * 0.5f;
	}

	private static Inside Disc(float cx, float cy, float r)
	{
		return (float x, float y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
	}

	private static Inside Box(float x0, float y0, float x1, float y1)
	{
		return (float num, float num2) => num >= x0 && num <= x1 && num2 >= y0 && num2 <= y1;
	}

	private static Inside Ring(float cx, float cy, float r0, float r1)
	{
		return (float x, float y) =>
		{
			float num = (x - cx) * (x - cx) + (y - cy) * (y - cy);
			return num >= r0 * r0 && num <= r1 * r1;
		};
	}

	private static Inside Leaf(float ax, float ay, float bx, float by, float width)
	{
		return (float x, float y) =>
		{
			float num = (ax + bx) * 0.5f;
			float num2 = (ay + by) * 0.5f;
			float num3 = bx - ax;
			float num4 = by - ay;
			float num5 = (float)Math.Sqrt(num3 * num3 + num4 * num4);
			float num6 = num3 / num5;
			float num7 = num4 / num5;
			float num8 = x - num;
			float num9 = y - num2;
			float num10 = (num8 * num6 + num9 * num7) / (num5 * 0.5f);
			float num11 = ((0f - num8) * num7 + num9 * num6) / (width * 0.5f);
			return num10 * num10 + num11 * num11 <= 1f;
		};
	}

	private static (List<Inside> Solid, List<Inside> Cut) Symbol(int part)
	{
		List<Inside> list = new List<Inside>();
		List<Inside> list2 = new List<Inside>();
		switch (part)
		{
		case 0:
			list.Add(Line(64f, 46f, 64f, 118f, 5f));
			list.Add(Poly(64f, 119f, 88f, 112f, 64f, 105f));
			list.Add(Line(28f, 102f, 100f, 102f, 5f));
			list.Add(Poly(30f, 100f, 98f, 100f, 92f, 58f, 36f, 58f));
			list2.Add(Line(33f, 87f, 95f, 87f, 2.6f));
			list2.Add(Line(35f, 73f, 93f, 73f, 2.6f));
			break;
		case 1:
			list.Add(Line(26f, 116f, 88f, 62f, 5f));
			list.Add(Line(102f, 116f, 40f, 62f, 5f));
			list.Add(Disc(26f, 116f, 5.5f));
			list.Add(Disc(102f, 116f, 5.5f));
			list.Add(Leaf(80f, 70f, 110f, 38f, 15f));
			list.Add(Leaf(48f, 70f, 18f, 38f, 15f));
			break;
		case 2:
		{
			list.Add(Poly(12f, 96f, 116f, 96f, 100f, 62f, 76f, 48f, 52f, 48f, 28f, 62f));
			list.Add(Poly(12f, 96f, 8f, 114f, 22f, 104f));
			list.Add(Poly(116f, 96f, 120f, 114f, 106f, 104f));
			list2.Add(Line(22f, 84f, 106f, 84f, 3f));
			list2.Add(Line(30f, 70f, 98f, 70f, 3f));
			for (int num = 0; num < 5; num++)
			{
				list2.Add(Disc(30f + (float)num * 17f, 90f, 5f));
			}
			break;
		}
		default:
		{
			list.Add(Box(14f, 70f, 74f, 90f));
			list.Add(Disc(14f, 80f, 10f));
			list2.Add(Line(30f, 69f, 30f, 91f, 3f));
			list2.Add(Line(46f, 69f, 46f, 91f, 3f));
			list2.Add(Line(62f, 69f, 62f, 91f, 3f));
			list.Add(Poly(72f, 64f, 102f, 62f, 124f, 76f, 126f, 88f, 108f, 98f, 72f, 98f));
			Inside curl = Ring(92f, 94f, 7f, 14.5f);
			list.Add((float x, float y) => x <= 94f && y >= 88f && curl(x, y));
			list2.Add(Line(76f, 98f, 76f, 64f, 3f));
			list2.Add(Disc(105f, 88f, 3f));
			list2.Add(Disc(119f, 80f, 2.2f));
			break;
		}
		}
		return (Solid: list, Cut: list2);
	}

	private static List<Inside> Numeral(int level)
	{
		List<Inside> list = new List<Inside>();
		int num = Math.Max(1, Math.Min(3, level));
		float num2 = (float)num * 8f + (float)(num - 1) * 3f;
		float num3 = 25f - num2;
		for (int i = 0; i < num; i++)
		{
			float num4 = num3 + (float)i * 11f;
			float num5 = num4 + 4f;
			list.Add(Box(num5 - 1.5f, -27.5f, num5 + 1.5f, -17f));
			list.Add(Box(num4, -19.1f, num4 + 8f, -17f));
			list.Add(Box(num4, -27.5f, num4 + 8f, -25.4f));
		}
		return list;
	}

	internal static float[] Paint(float[] cell, int part, int level, int colour, bool numeral = true)
	{
		float[] array = (float[])cell.Clone();
		EraseEmblem(array);
		Recolour(array, colour);
		double num = Math.PI / 8.0;
		float num2 = (float)Math.Cos(0.2565633967142151);
		float num3 = (float)Math.Sin(0.2565633967142151);
		float num4 = (float)Math.Sin(num);
		float num5 = 0f - (float)Math.Cos(num);
		float num6 = num2 * num5 - num4 * num3;
		(List<Inside> Solid, List<Inside> Cut) tuple = Symbol(part);
		List<Inside> item = tuple.Solid;
		List<Inside> item2 = tuple.Cut;
		List<Inside> list = (numeral ? Numeral(level) : new List<Inside>());
		float num7 = part switch
		{
			0 => 0.56f,
			3 => 0.46f,
			2 => 0.5f,
			_ => 0.6f,
		};
		float num8 = part switch
		{
			2 => 8f,
			0 => 1f,
			_ => 7f,
		};
		float[] array2 = new float[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				int num9 = 0;
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						float num10 = (float)j + ((float)l + 0.5f) / 3f - 64.2f;
						float num11 = (float)i + ((float)k + 0.5f) / 3f - 60.4f;
						float num12 = (num10 * num5 - num4 * num11) / num6;
						float num13 = (num2 * num11 - num3 * num10) / num6;
						float x = 64f + num12 / num7;
						float y = 78f + (num13 - num8) / num7;
						bool flag = false;
						foreach (Inside item3 in item)
						{
							if (item3(x, y))
							{
								flag = true;
								break;
							}
						}
						if (flag)
						{
							foreach (Inside item4 in item2)
							{
								if (item4(x, y))
								{
									flag = false;
									break;
								}
							}
						}
						if (!flag)
						{
							foreach (Inside item5 in list)
							{
								if (item5(num12, num13))
								{
									flag = true;
									break;
								}
							}
						}
						if (flag)
						{
							num9++;
						}
					}
				}
				array2[Row(j, i)] = (float)num9 / 9f;
			}
		}
		float[] colour2 = new float[3] { 0.1f, 0.06f, 0.04f };
		float[] colour3 = new float[3] { 0.97f, 0.94f, 0.82f };
		for (int m = 0; m < 128; m++)
		{
			for (int n = 0; n < 128; n++)
			{
				float num14 = 0f;
				for (int num15 = -1; num15 <= 1; num15++)
				{
					for (int num16 = -1; num16 <= 1; num16++)
					{
						int num17 = n + num16;
						int num18 = m + num15;
						if (num17 >= 0 && num18 >= 0 && num17 < 128 && num18 < 128)
						{
							num14 = Math.Max(num14, array2[Row(num17, num18)]);
						}
					}
				}
				int i2 = Row(n, m) * 4;
				Over(array, i2, colour2, num14 * 0.8f);
				Over(array, i2, colour3, array2[Row(n, m)]);
			}
		}
		return array;
	}

	private static void Over(float[] px, int i, float[] colour, float a)
	{
		if (a <= 0f)
		{
			return;
		}
		float num = px[i + 3];
		float num2 = a + num * (1f - a);
		if (!(num2 <= 0f))
		{
			for (int j = 0; j < 3; j++)
			{
				px[i + j] = (colour[j] * a + px[i + j] * num * (1f - a)) / num2;
			}
			px[i + 3] = num2;
		}
	}

	internal static void CornerNumeral(float[] px, int w, int h, int level)
	{
		float num = (float)h / 128f;
		int num2 = Math.Max(1, Math.Min(3, level));
		float num3 = 9f * num;
		float num4 = 3f * num;
		float num5 = 15f * num;
		float num6 = 1.8f * num;
		float num7 = 2.6f * num;
		float num8 = (float)w - 6f * num;
		float num9 = 6f * num;
		float num10 = (float)num2 * num3 + (float)(num2 - 1) * num4;
		float num11 = num8 - num10;
		List<Inside> list = new List<Inside>();
		for (int i = 0; i < num2; i++)
		{
			float num12 = num11 + (float)i * (num3 + num4);
			float num13 = num12 + num3 * 0.5f;
			list.Add(Box(num13 - num6, num9, num13 + num6, num9 + num5));
			list.Add(Box(num12, num9 + num5 - num7, num12 + num3, num9 + num5));
			list.Add(Box(num12, num9, num12 + num3, num9 + num7));
		}
		float[] array = new float[w * h];
		for (int j = 0; j < h; j++)
		{
			for (int k = 0; k < w; k++)
			{
				int num14 = 0;
				for (int l = 0; l < 3; l++)
				{
					for (int m = 0; m < 3; m++)
					{
						float x = (float)k + ((float)m + 0.5f) / 3f;
						float y = (float)j + ((float)l + 0.5f) / 3f;
						foreach (Inside item in list)
						{
							if (item(x, y))
							{
								num14++;
								break;
							}
						}
					}
				}
				array[j * w + k] = (float)num14 / 9f;
			}
		}
		float[] colour = new float[3] { 0.1f, 0.06f, 0.04f };
		float[] colour2 = new float[3] { 0.97f, 0.94f, 0.82f };
		int num15 = Math.Max(1, (int)Math.Round(1.5f * num));
		for (int n = 0; n < h; n++)
		{
			for (int num16 = 0; num16 < w; num16++)
			{
				float num17 = 0f;
				for (int num18 = -num15; num18 <= num15; num18++)
				{
					for (int num19 = -num15; num19 <= num15; num19++)
					{
						int num20 = num16 + num19;
						int num21 = n + num18;
						if (num20 >= 0 && num21 >= 0 && num20 < w && num21 < h)
						{
							num17 = Math.Max(num17, array[num21 * w + num20]);
						}
					}
				}
				int i2 = (n * w + num16) * 4;
				Over(px, i2, colour, num17 * 0.85f);
				Over(px, i2, colour2, array[n * w + num16]);
			}
		}
	}

	private static void ToHsv(float r, float g, float b, out float h, out float s, out float v)
	{
		float num = Math.Max(r, Math.Max(g, b));
		float num2 = Math.Min(r, Math.Min(g, b));
		float num3 = num - num2;
		v = num;
		s = ((num <= 0f) ? 0f : (num3 / num));
		if (num3 <= 1E-06f)
		{
			h = 0f;
			return;
		}
		if (num == r)
		{
			h = (g - b) / num3 % 6f;
		}
		else if (num == g)
		{
			h = (b - r) / num3 + 2f;
		}
		else
		{
			h = (r - g) / num3 + 4f;
		}
		h /= 6f;
		if (h < 0f)
		{
			h++;
		}
	}

	private static void FromHsv(float h, float s, float v, out float r, out float g, out float b)
	{
		float num = v * s;
		float num2 = (h - (float)Math.Floor(h)) * 6f;
		float num3 = num * (1f - Math.Abs(num2 % 2f - 1f));
		float num4 = v - num;
		float num5;
		float num6;
		float num7;
		if (num2 < 1f)
		{
			num5 = num;
			num6 = num3;
			num7 = 0f;
		}
		else if (num2 < 2f)
		{
			num5 = num3;
			num6 = num;
			num7 = 0f;
		}
		else if (num2 < 3f)
		{
			num5 = 0f;
			num6 = num;
			num7 = num3;
		}
		else if (num2 < 4f)
		{
			num5 = 0f;
			num6 = num3;
			num7 = num;
		}
		else if (num2 < 5f)
		{
			num5 = num3;
			num6 = 0f;
			num7 = num;
		}
		else
		{
			num5 = num;
			num6 = 0f;
			num7 = num3;
		}
		r = num5 + num4;
		g = num6 + num4;
		b = num7 + num4;
	}

	private static void Recolour(float[] px, int colour)
	{
		if (colour < 0 || colour >= BiomeTints.Length)
		{
			return;
		}
		float h = BiomeTints[colour][0];
		float num = BiomeTints[colour][1];
		float num2 = BiomeTints[colour][2];
		for (int i = 0; i < 16384; i++)
		{
			int num3 = i * 4;
			if (!(px[num3 + 3] <= 0.02f))
			{
				ToHsv(px[num3], px[num3 + 1], px[num3 + 2], out var h2, out var s, out var v);
				if (!(s < 0.35f) && (!(h2 > 0.045f) || !(h2 < 0.95f)))
				{
					FromHsv(h, Math.Min(1f, s * num), Math.Min(1f, v * num2), out var r, out var g, out var b);
					px[num3] = r;
					px[num3 + 1] = g;
					px[num3 + 2] = b;
				}
			}
		}
	}

	private static void EraseEmblem(float[] px)
	{
		bool[] array = new bool[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				if (InPicture(j, i))
				{
					int num = Row(j, i) * 4;
					if (!(px[num + 3] <= 0.5f) && !(Lum(px[num], px[num + 1], px[num + 2]) <= 0.42f))
					{
						array[Row(j, i)] = true;
					}
				}
			}
		}
		for (int k = 0; k < 4; k++)
		{
			bool[] array2 = (bool[])array.Clone();
			for (int l = 1; l < 127; l++)
			{
				for (int m = 1; m < 127; m++)
				{
					if (!array[Row(m, l)] && InPicture(m, l) && (array[Row(m + 1, l)] || array[Row(m - 1, l)] || array[Row(m, l + 1)] || array[Row(m, l - 1)]))
					{
						array2[Row(m, l)] = true;
					}
				}
			}
			array = array2;
		}
		bool[] array3 = new bool[16384];
		for (int n = 0; n < array3.Length; n++)
		{
			array3[n] = !array[n];
		}
		for (int num2 = 0; num2 < 60; num2++)
		{
			bool flag = false;
			bool[] array4 = (bool[])array3.Clone();
			for (int num3 = 1; num3 < 127; num3++)
			{
				for (int num4 = 1; num4 < 127; num4++)
				{
					int num5 = Row(num4, num3);
					if (array3[num5])
					{
						continue;
					}
					float num6 = 0f;
					float num7 = 0f;
					float num8 = 0f;
					int num9 = 0;
					for (int num10 = -1; num10 <= 1; num10++)
					{
						for (int num11 = -1; num11 <= 1; num11++)
						{
							int num12 = Row(num4 + num11, num3 + num10);
							if ((num11 != 0 || num10 != 0) && array3[num12])
							{
								num6 += px[num12 * 4];
								num7 += px[num12 * 4 + 1];
								num8 += px[num12 * 4 + 2];
								num9++;
							}
						}
					}
					if (num9 >= 2)
					{
						px[num5 * 4] = num6 / (float)num9;
						px[num5 * 4 + 1] = num7 / (float)num9;
						px[num5 * 4 + 2] = num8 / (float)num9;
						array4[num5] = true;
						flag = true;
					}
				}
			}
			array3 = array4;
			if (!flag)
			{
				break;
			}
		}
		Random random = new Random(7);
		for (int num13 = 0; num13 < array.Length; num13++)
		{
			if (array[num13])
			{
				float num14 = 1f + ((float)random.NextDouble() - 0.5f) * 0.1f;
				px[num13 * 4] *= num14;
				px[num13 * 4 + 1] *= num14;
				px[num13 * 4 + 2] *= num14;
			}
		}
		static bool InPicture(int x, int y)
		{
			float num15 = (float)(x - 63) / 31f;
			float num16 = (float)(y - 58) / 27f;
			return num15 * num15 + num16 * num16 <= 1f;
		}
	}
}
