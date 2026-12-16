using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal static class WardScrolls
{
	internal enum Kind
	{
		Slash,
		Pierce,
		Blunt,
		Fire,
		Frost,
		Lightning,
		Poison,
		Spirit,
		Fall
	}

	internal enum Weapon
	{
		None,
		Mace,
		Sword,
		Spear
	}

	internal sealed record Ward(string Id, string Name, Kind Kind, string BaseArt, Color Shield, Weapon Emblem = Weapon.None)
	{
		internal string Effect => Tr.F("-{0:0}% {1} damage taken", 10f, Kind);
	}

	internal const float Reduction = 0.1f;

	private static readonly Color Blue = new Color(0.2f, 0.46f, 0.95f);

	internal static readonly Ward[] All = new Ward[9]
	{
		new Ward("ward_slash", "Slash Ward", Kind.Slash, "miner", Blue, Weapon.Sword),
		new Ward("ward_pierce", "Pierce Ward", Kind.Pierce, "miner", Blue, Weapon.Spear),
		new Ward("ward_blunt", "Blunt Ward", Kind.Blunt, "miner", Blue, Weapon.Mace),
		new Ward("ward_fire", "Fire Ward", Kind.Fire, "embers", new Color(1f, 0.45f, 0.1f)),
		new Ward("ward_frost", "Frost Ward", Kind.Frost, "frost", new Color(0.45f, 0.85f, 1f)),
		new Ward("ward_lightning", "Lightning Ward", Kind.Lightning, "storm", new Color(1f, 0.88f, 0.2f)),
		new Ward("ward_poison", "Poison Ward", Kind.Poison, "venom", new Color(0.35f, 0.85f, 0.25f)),
		new Ward("ward_spirit", "Spirit Ward", Kind.Spirit, "spirit", new Color(0.92f, 0.92f, 0.8f)),
		new Ward("ward_fall", "Fall Ward", Kind.Fall, "pathfinder", Blue)
	};

	private static readonly Dictionary<string, Ward> ById = All.ToDictionary((Ward w) => w.Id, StringComparer.OrdinalIgnoreCase);

	private const int Cell = 128;

	internal static IEnumerable<string> Ids => All.Select((Ward w) => w.Id);

	internal static bool IsWard(string id)
	{
		return ById.ContainsKey(id);
	}

	internal static Ward? Get(string id)
	{
		if (!ById.TryGetValue(id, out Ward value))
		{
			return null;
		}
		return value;
	}

	internal static Sprite? WithShield(Texture2D? atlas, int cellIndex, Color shield, string name, bool mipmaps, FilterMode filter, Weapon emblem = Weapon.None)
	{
		if (atlas == null || atlas.width < (cellIndex + 1) * 128 || atlas.height < 128)
		{
			return null;
		}
		Color[] pixels;
		try
		{
			pixels = atlas.GetPixels(cellIndex * 128, 0, 128, 128);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Ward icon " + name + ": atlas not readable (" + ex.Message + ").");
			return null;
		}
		if (emblem != Weapon.None)
		{
			ReplaceEmblem(pixels, 128, emblem);
		}
		DrawShield(pixels, 128, shield);
		return ToSprite(pixels, name, mipmaps, filter);
	}

	internal static Sprite HudWeapon(Weapon weapon, Color shield, string name)
	{
		Color[] array = new Color[16384];
		DrawHudWeapon(array, 128, weapon);
		DrawShield(array, 128, shield);
		return ToSprite(array, name, mipmaps: false, FilterMode.Bilinear);
	}

	private static Sprite ToSprite(Color[] pixels, string name, bool mipmaps, FilterMode filter)
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipmaps);
		texture2D.name = name;
		texture2D.filterMode = filter;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels(pixels);
		texture2D.Apply(mipmaps);
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = name;
		return sprite;
	}

	private static int Row(int n, int x, int yDown)
	{
		return (n - 1 - yDown) * n + x;
	}

	private static void ReplaceEmblem(Color[] px, int n, Weapon weapon)
	{
		bool[] array = new bool[n * n];
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		int num4 = 0;
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				if (!InPicture(j, i))
				{
					continue;
				}
				Color c = px[Row(n, j, i)];
				if (!(c.a <= 0.5f) && !(Lum(c) <= 0.42f))
				{
					array[Row(n, j, i)] = true;
					if (Lum(c) > 0.6f)
					{
						num += c.r;
						num2 += c.g;
						num3 += c.b;
						num4++;
					}
				}
			}
		}
		for (int k = 0; k < 4; k++)
		{
			bool[] array2 = (bool[])array.Clone();
			for (int l = 1; l < n - 1; l++)
			{
				for (int m = 1; m < n - 1; m++)
				{
					if (!array[Row(n, m, l)] && InPicture(m, l) && (array[Row(n, m + 1, l)] || array[Row(n, m - 1, l)] || array[Row(n, m, l + 1)] || array[Row(n, m, l - 1)]))
					{
						array2[Row(n, m, l)] = true;
					}
				}
			}
			array = array2;
		}
		Color color = ((num4 > 0) ? new Color(num / (float)num4, num2 / (float)num4, num3 / (float)num4) : new Color(0.9f, 0.85f, 0.72f));
		bool[] array3 = new bool[n * n];
		for (int num5 = 0; num5 < array3.Length; num5++)
		{
			array3[num5] = !array[num5];
		}
		for (int num6 = 0; num6 < 60; num6++)
		{
			bool flag = false;
			bool[] array4 = (bool[])array3.Clone();
			for (int num7 = 1; num7 < n - 1; num7++)
			{
				for (int num8 = 1; num8 < n - 1; num8++)
				{
					int num9 = Row(n, num8, num7);
					if (array3[num9])
					{
						continue;
					}
					float num10 = 0f;
					float num11 = 0f;
					float num12 = 0f;
					int num13 = 0;
					for (int num14 = -1; num14 <= 1; num14++)
					{
						for (int num15 = -1; num15 <= 1; num15++)
						{
							int num16 = Row(n, num8 + num15, num7 + num14);
							if ((num15 != 0 || num14 != 0) && array3[num16])
							{
								num10 += px[num16].r;
								num11 += px[num16].g;
								num12 += px[num16].b;
								num13++;
							}
						}
					}
					if (num13 >= 2)
					{
						px[num9] = new Color(num10 / (float)num13, num11 / (float)num13, num12 / (float)num13, px[num9].a);
						array4[num9] = true;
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
		System.Random random = new System.Random(7);
		for (int num17 = 0; num17 < array.Length; num17++)
		{
			if (array[num17])
			{
				float num18 = 1f + ((float)random.NextDouble() - 0.5f) * 0.1f;
				px[num17] = new Color(px[num17].r * num18, px[num17].g * num18, px[num17].b * num18, px[num17].a);
			}
		}
		for (int num19 = 0; num19 < n; num19++)
		{
			for (int num20 = 0; num20 < n; num20++)
			{
				int num21 = 0;
				int num22 = 0;
				int num23 = 0;
				for (int num24 = 0; num24 < 16; num24++)
				{
					float num25 = (float)num20 + ((float)(num24 % 4) + 0.5f) / 4f;
					float num26 = (float)num19 + ((float)(num24 / 4) + 0.5f) / 4f;
					int num27 = EmblemShape(weapon, num25, num26);
					if (num27 > 0)
					{
						num21++;
					}
					if (num27 == 2)
					{
						num23++;
					}
					if (EmblemShape(weapon, num25 - 1.6f, num26 - 1.6f) > 0)
					{
						num22++;
					}
				}
				int num28 = Row(n, num20, num19);
				Color color2 = px[num28];
				if (num22 > 0)
				{
					color2 = Color.Lerp(color2, new Color(color2.r * 0.35f, color2.g * 0.35f, color2.b * 0.35f, color2.a), 0.75f * (float)num22 / 16f);
				}
				if (num21 > 0)
				{
					color2 = Color.Lerp(color2, new Color(color.r, color.g, color.b, color2.a), (float)num21 / 16f);
				}
				if (num23 > 0)
				{
					color2 = Color.Lerp(color2, new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, color2.a), (float)num23 / 16f);
				}
				px[num28] = color2;
			}
		}
		static bool InPicture(int x, int y)
		{
			float num29 = (float)(x - 63) / 31f;
			float num30 = (float)(y - 58) / 27f;
			return num29 * num29 + num30 * num30 <= 1f;
		}
		static float Lum(Color color3)
		{
			return 0.3f * color3.r + 0.59f * color3.g + 0.11f * color3.b;
		}
	}

	private static int EmblemMace(float u, float v)
	{
		float num = Dist(u, v, 73f, 48f);
		if (InSpikedHead(u, v, 73f, 48f, 9.5f, 4.2f, 0f))
		{
			if (num < 7.5f && (Mathf.Abs(u - 73f + (v - 48f)) < 0.9f || Mathf.Abs(u - 73f - (v - 48f)) < 0.9f))
			{
				return 2;
			}
			if (num > 8.2f && num < 9.2f)
			{
				return 2;
			}
			return 1;
		}
		float num2 = Along(u, v, 44f, 80f, 66f, 56f);
		float num3 = FromSegment(u, v, 44f, 80f, 66f, 56f);
		if (num2 > 0.86f && num2 <= 1f && num3 < 4.2f)
		{
			return 1;
		}
		if (num3 < 2.6f)
		{
			if (!(num2 < 0.35f) || Mathf.FloorToInt(num2 * 28f) % 2 != 0)
			{
				return 1;
			}
			return 2;
		}
		return (Dist(u, v, 42.8f, 81.2f) < 3.6f) ? 1 : 0;
	}

	private static int EmblemShape(Weapon weapon, float u, float v)
	{
		return weapon switch
		{
			Weapon.Mace => EmblemMace(u, v),
			Weapon.Sword => EmblemSword(u, v),
			Weapon.Spear => EmblemSpear(u, v),
			_ => 0,
		};
	}

	private static int EmblemSword(float u, float v)
	{
		float num = Along(u, v, 42f, 84f, 86f, 38f);
		float num2 = Mathf.Abs(Across(u, v, 42f, 84f, 86f, 38f));
		if (num < 0.04f || num > 1.02f)
		{
			return (Dist(u, v, 41f, 85f) < 3.8f) ? 1 : 0;
		}
		if (num < 0.2f)
		{
			if (!(num2 < 2.8f))
			{
				return 0;
			}
			if (Mathf.FloorToInt(num * 60f) % 2 != 0)
			{
				return 1;
			}
			return 2;
		}
		if (num < 0.26f)
		{
			return (num2 < 10f) ? 1 : 0;
		}
		float num3 = ((num > 0.88f) ? (4.6f * (1.02f - num) / 0.14f) : 4.6f);
		if (num2 < num3)
		{
			if (!(num2 < 0.8f) || !(num < 0.85f))
			{
				return 1;
			}
			return 2;
		}
		return 0;
	}

	private static int EmblemSpear(float u, float v)
	{
		float num = Along(u, v, 38f, 88f, 90f, 36f);
		float num2 = Mathf.Abs(Across(u, v, 38f, 88f, 90f, 36f));
		if (num < 0f || num > 1f)
		{
			return 0;
		}
		if (num < 0.66f)
		{
			return (num2 < 2.4f) ? 1 : 0;
		}
		if (num < 0.71f)
		{
			if (!(num2 < 3.8f))
			{
				return 0;
			}
			return 2;
		}
		float num3 = (num - 0.71f) / 0.29f;
		float num4 = 7.6f * Mathf.Sin(MathF.PI * Mathf.Pow(num3, 0.8f)) * (1f - num3 * 0.15f);
		if (num2 < num4)
		{
			if (!(num2 < 0.8f))
			{
				return 1;
			}
			return 2;
		}
		return 0;
	}

	private static void DrawHudWeapon(Color[] px, int n, Weapon weapon)
	{
		if (weapon == Weapon.Mace)
		{
			DrawHudMace(px, n);
		}
		else
		{
			DrawHudBlade(px, n, weapon == Weapon.Spear);
		}
	}

	private static void DrawHudBlade(Color[] px, int n, bool spear)
	{
		float ax = (spear ? 14f : 18f);
		float ay = (spear ? 114f : 110f);
		float bx = 112f;
		float by = 16f;
		Color color = new Color(0.09f, 0.07f, 0.06f);
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float num = 0f;
				float num2 = 0f;
				float num3 = 0f;
				float num4 = 0f;
				int num5 = 0;
				for (int k = 0; k < 16; k++)
				{
					float num6 = (float)j + ((float)(k % 4) + 0.5f) / 4f;
					float num7 = (float)i + ((float)(k / 4) + 0.5f) / 4f;
					if (Part(num6, num7, 3f) > 0)
					{
						num++;
					}
					int num8 = Part(num6, num7, 0f);
					if (num8 != 0)
					{
						num5++;
						float num9 = (num6 - num7) * 0.0015f;
						Color color2 = num8 switch
						{
							1 => new Color(0.45f + num9, 0.28f + num9, 0.13f),
							3 => new Color(0.86f + num9, 0.66f + num9, 0.25f),
							_ => SteelLit(Mathf.Clamp(0.78f + Across(num6, num7, ax, ay, bx, by) * 0.06f, 0.35f, 1.05f)),
						};
						num2 += color2.r;
						num3 += color2.g;
						num4 += color2.b;
					}
				}
				if (num != 0f)
				{
					Color color3 = ((num5 > 0) ? Color.Lerp(color, new Color(num2 / (float)num5, num3 / (float)num5, num4 / (float)num5), (float)num5 / num) : color);
					color3.a = num / 16f;
					px[Row(n, j, i)] = color3;
				}
			}
		}
		int Part(float u, float v, float grow)
		{
			float num10 = Along(u, v, ax, ay, bx, by);
			float num11 = Mathf.Abs(Across(u, v, ax, ay, bx, by));
			if (spear)
			{
				if (num10 < 0f || num10 > 1f + grow / 139f)
				{
					return 0;
				}
				if (num10 < 0.64f)
				{
					return (num11 < 3.6f + grow) ? 1 : 0;
				}
				if (num10 < 0.69f)
				{
					if (!(num11 < 6f + grow))
					{
						return 0;
					}
					return 3;
				}
				float num12 = Mathf.Clamp01((num10 - 0.69f) / 0.31f);
				float num13 = 13f * Mathf.Sin(MathF.PI * Mathf.Pow(num12, 0.8f)) * (1f - num12 * 0.15f);
				if (!(num11 < num13 + grow))
				{
					return 0;
				}
				return 2;
			}
			if (Dist(u, v, ax + 3f, ay - 3f) < 6.5f + grow)
			{
				return 3;
			}
			if (num10 < 0f)
			{
				return 0;
			}
			if (num10 < 0.2f)
			{
				return (num11 < 4f + grow) ? 1 : 0;
			}
			if (num10 < 0.25f)
			{
				if (!(num11 < 17f + grow) || !(num10 > 0.2f - grow / 133f) || !(num10 < 0.25f + grow / 133f))
				{
					return 0;
				}
				return 3;
			}
			float num14 = ((num10 > 0.88f) ? (7.5f * (1f - num10) / 0.12f) : 7.5f);
			if (!(num10 <= 1f) || !(num11 < num14 + grow))
			{
				return 0;
			}
			return 2;
		}
	}

	private static Color SteelLit(float light)
	{
		return new Color(0.66f * light, 0.69f * light, 0.74f * light);
	}

	private static float Across(float x, float y, float ax, float ay, float bx, float by)
	{
		float num = bx - ax;
		float num2 = by - ay;
		return ((x - ax) * (0f - num2) + (y - ay) * num) / Mathf.Sqrt(num * num + num2 * num2);
	}

	private static void DrawHudMace(Color[] px, int n)
	{
		Color color = new Color(0.09f, 0.07f, 0.06f);
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float num = 0f;
				float num2 = 0f;
				float num3 = 0f;
				float num4 = 0f;
				int num5 = 0;
				for (int k = 0; k < 16; k++)
				{
					float num6 = (float)j + ((float)(k % 4) + 0.5f) / 4f;
					float num7 = (float)i + ((float)(k / 4) + 0.5f) / 4f;
					if (Part(num6, num7, 3f) > 0)
					{
						num++;
					}
					int num8 = Part(num6, num7, 0f);
					if (num8 == 0)
					{
						continue;
					}
					num5++;
					Color color2;
					if (num8 == 1)
					{
						float num9 = Along(num6, num7, 22f, 108f, 70f, 58f);
						float num10 = 0.9f + 0.1f * Mathf.Sin(num9 * 60f);
						color2 = Color.Lerp(new Color(0.36f, 0.21f, 0.1f), new Color(0.66f, 0.44f, 0.24f), Mathf.Clamp01(0.5f + (num6 - num7) * 0.014f));
						color2 = new Color(color2.r * num10, color2.g * num10, color2.b * num10);
					}
					else
					{
						float num11 = ((num8 == 3) ? 0.8f : Mathf.Clamp(0.75f - 0.315f * ((num6 - 82f) / 21f + (num7 - 44f) / 21f), 0.25f, 1.1f));
						color2 = new Color(0.62f * num11, 0.65f * num11, 0.7f * num11);
						float num12 = Dist(num6, num7, 82f, 44f);
						if (num8 == 2 && num12 < 21f && num12 > 18.5f)
						{
							color2 = new Color(color2.r * 0.6f, color2.g * 0.6f, color2.b * 0.6f);
						}
					}
					num2 += color2.r;
					num3 += color2.g;
					num4 += color2.b;
				}
				if (num != 0f)
				{
					Color color3 = ((num5 > 0) ? Color.Lerp(color, new Color(num2 / (float)num5, num3 / (float)num5, num4 / (float)num5), (float)num5 / num) : color);
					color3.a = num / 16f;
					px[Row(n, j, i)] = color3;
				}
			}
		}
		static int Part(float u, float v, float grow)
		{
			if (InSpikedHead(u, v, 82f, 44f, 21f, 9f, grow))
			{
				return 2;
			}
			float num13 = Along(u, v, 22f, 108f, 70f, 58f);
			float num14 = FromSegment(u, v, 22f, 108f, 70f, 58f);
			if (num13 > 0.84f && num13 <= 1.02f && num14 < 8.5f + grow)
			{
				return 3;
			}
			if (Dist(u, v, 20f, 110f) < 8f + grow)
			{
				return 3;
			}
			return (num14 < 5.2f + grow) ? 1 : 0;
		}
	}

	private static bool InSpikedHead(float u, float v, float hx, float hy, float radius, float spike, float grow)
	{
		float num = Dist(u, v, hx, hy);
		if (num < radius + grow)
		{
			return true;
		}
		float num2 = Mathf.Atan2(v - hy, u - hx);
		float num3 = Mathf.Abs(num2 - Mathf.Round(num2 / (MathF.PI / 4f)) * (MathF.PI / 4f)) * num;
		if (num < radius + spike + grow)
		{
			return num3 < (radius + spike - num) * 0.5f + grow;
		}
		return false;
	}

	private static float Dist(float x, float y, float ax, float ay)
	{
		return Mathf.Sqrt((x - ax) * (x - ax) + (y - ay) * (y - ay));
	}

	private static float Along(float x, float y, float ax, float ay, float bx, float by)
	{
		float num = bx - ax;
		float num2 = by - ay;
		return ((x - ax) * num + (y - ay) * num2) / (num * num + num2 * num2);
	}

	private static float FromSegment(float x, float y, float ax, float ay, float bx, float by)
	{
		float num = Mathf.Clamp01(Along(x, y, ax, ay, bx, by));
		return Dist(x, y, ax + (bx - ax) * num, ay + (by - ay) * num);
	}

	private static void DrawShield(Color[] pixels, int size, Color field)
	{
		int num = size - 6 - 34;
		int num2 = 6;
		Color b = new Color(0.95f, 0.8f, 0.35f);
		Color a = new Color(0.08f, 0.06f, 0.05f);
		for (int i = 0; i < 40; i++)
		{
			for (int j = 0; j < 34; j++)
			{
				float num3 = 0f;
				float num4 = 0f;
				float num5 = 0f;
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						float u = ((float)j + ((float)l + 0.5f) / 3f) / 34f;
						float v = ((float)i + ((float)k + 0.5f) / 3f) / 40f;
						if (Inside(u, v, 0f))
						{
							num3++;
						}
						if (Inside(u, v, 0.08f))
						{
							num4++;
						}
						if (Inside(u, v, 0.17f))
						{
							num5++;
						}
					}
				}
				if (num3 != 0f)
				{
					num3 /= 9f;
					num4 /= 9f;
					num5 /= 9f;
					Color b2 = ((((float)i + 0.5f) / 40f > 0.55f) ? Color.Lerp(field, Color.white, 0.25f) : field);
					Color a2 = Color.Lerp(a, b, num4 / Mathf.Max(num3, 0.001f));
					a2 = Color.Lerp(a2, b2, num5 / Mathf.Max(num3, 0.001f));
					int num6 = (num2 + i) * size + (num + j);
					Color color = pixels[num6];
					float num7 = num3;
					pixels[num6] = new Color(Mathf.Lerp(color.r, a2.r, num7), Mathf.Lerp(color.g, a2.g, num7), Mathf.Lerp(color.b, a2.b, num7), Mathf.Max(color.a, num7));
				}
			}
		}
	}

	private static bool Inside(float u, float v, float inset)
	{
		u = (u - inset) / (1f - 2f * inset);
		v = (v - inset * 1.2f) / (1f - 2.2f * inset);
		if (u < 0f || u > 1f || v < 0f || v > 1f)
		{
			return false;
		}
		if (v >= 0.45f)
		{
			return true;
		}
		float num = 0.5f * Mathf.Sqrt(v / 0.45f);
		return Mathf.Abs(u - 0.5f) <= num;
	}
}
