using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public bool TryVanillaSurfaceHeight(float worldX, float worldZ, out float height)
	{
		height = 0f;
		if (_heights == null)
		{
			return false;
		}
		float num = (worldX - Origin.x) / HorizontalSpacing;
		float num2 = (worldZ - Origin.z) / HorizontalSpacing;
		int num3 = Mathf.Clamp(Mathf.FloorToInt(num), 0, NX - 2);
		int num4 = Mathf.Clamp(Mathf.FloorToInt(num2), 0, NZ - 2);
		float num5 = Mathf.Clamp01(num - (float)num3);
		float num6 = Mathf.Clamp01(num2 - (float)num4);
		float num7 = H(num3, num4);
		float num8 = H(num3 + 1, num4);
		float num9 = H(num3, num4 + 1);
		float num10 = H(num3 + 1, num4 + 1);
		height = ((num5 + num6 <= 1f) ? (num7 + num5 * (num8 - num7) + num6 * (num9 - num7)) : (num10 + (1f - num5) * (num9 - num10) + (1f - num6) * (num8 - num10)));
		return true;
	}

	public bool IsPristineCell(int cellX, int cellY, int cellZ)
	{
		for (int i = 0; i <= 1; i++)
		{
			for (int j = 0; j <= 1; j++)
			{
				float height = H(cellX + j, cellZ + i);
				for (int k = 0; k <= 1; k++)
				{
					if (D(cellX + j, cellY + k, cellZ + i) != SurfaceDensity(height, cellY + k))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	public bool TryGetSolid(Vector3 world, out bool solid)
	{
		solid = false;
		if (!IsQueryable)
		{
			return false;
		}
		if (world.y > GridTop)
		{
			return true;
		}
		if (world.y < Origin.y)
		{
			solid = true;
			return true;
		}
		solid = SampleSolid(world);
		return true;
	}

	public bool TryLiftOutOfSolid(Vector3 position, float probeUp, float headroom, out Vector3 target, bool anyHeight = false)
	{
		target = position;
		if (!IsQueryable)
		{
			return false;
		}
		float gridTop = GridTop;
		float num = Mathf.Max(position.y, Origin.y);
		float num2 = (anyHeight ? gridTop : Mathf.Min(gridTop, num + 4f));
		if (num > num2 || !SampleSolid(new Vector3(position.x, num + probeUp, position.z)))
		{
			return false;
		}
		while (num < num2)
		{
			num += 0.25f;
			if (SampleSolid(new Vector3(position.x, num + probeUp, position.z)))
			{
				continue;
			}
			float num3;
			for (num3 = 0f; num3 < headroom && num + probeUp + num3 <= gridTop && !SampleSolid(new Vector3(position.x, num + probeUp + num3, position.z)); num3 += 0.25f)
			{
			}
			if (!(num3 < headroom))
			{
				float num4 = num + probeUp;
				while (num4 - 0.25f >= num && !SampleSolid(new Vector3(position.x, num4 - 0.25f, position.z)))
				{
					num4 -= 0.25f;
				}
				target = new Vector3(position.x, num4 + 0.05f, position.z);
				return true;
			}
		}
		return false;
	}

	public bool SampleSolid(Vector3 world)
	{
		Vector3 vector = world - Origin;
		float num = Mathf.Clamp(vector.x / HorizontalSpacing, 0f, (float)NX - 1.0001f);
		float num2 = Mathf.Clamp(vector.y / 1f, 0f, (float)NY - 1.0001f);
		float num3 = Mathf.Clamp(vector.z / HorizontalSpacing, 0f, (float)NZ - 1.0001f);
		int num4 = (int)num;
		int num5 = (int)num2;
		int num6 = (int)num3;
		float t = num - (float)num4;
		float t2 = num2 - (float)num5;
		float t3 = num3 - (float)num6;
		float a = Mathf.Lerp(D(num4, num5, num6), D(num4 + 1, num5, num6), t);
		float b = Mathf.Lerp(D(num4, num5 + 1, num6), D(num4 + 1, num5 + 1, num6), t);
		float a2 = Mathf.Lerp(D(num4, num5, num6 + 1), D(num4 + 1, num5, num6 + 1), t);
		return Mathf.Lerp(b: Mathf.Lerp(a2, Mathf.Lerp(D(num4, num5 + 1, num6 + 1), D(num4 + 1, num5 + 1, num6 + 1), t), t2), a: Mathf.Lerp(a, b, t2), t: t3) > 0f;
	}

	public void GetSurfaceAttributes(Vector3 worldPosition, out Vector2 textureCoordinates, out Color32 surfaceColor)
	{
		float num = (worldPosition.x - _zoneMinimumX) / _zoneSize;
		float num2 = (worldPosition.z - _zoneMinimumZ) / _zoneSize;
		surfaceColor = SamplePaintColor(num, num2);
		textureCoordinates = new Vector2(num, num2);
	}

	public Color32 UndergroundColor(Color32 color, Vector3 worldPosition, Vector2 textureCoordinates)
	{
		if (color.g == 0 || !TryVanillaSurfaceHeight(worldPosition.x, worldPosition.z, out var height))
		{
			return color;
		}
		float num = Mathf.InverseLerp(1.5f, 4f, height - worldPosition.y);
		if (num <= 0f || IsPaintedBiome(color, textureCoordinates))
		{
			return color;
		}
		return Color32.Lerp(color, Earth, num * (float)(int)color.g / 255f);
	}

	private bool IsPaintedBiome(Color32 color, Vector2 textureCoordinates)
	{
		Color32 color2 = SourceHeightmap.GetBiomeColor(DUtils.SmoothStep(0f, 1f, textureCoordinates.x), DUtils.SmoothStep(0f, 1f, textureCoordinates.y));
		if (Mathf.Abs(color.r - color2.r) <= 24 && Mathf.Abs(color.g - color2.g) <= 24 && Mathf.Abs(color.b - color2.b) <= 24)
		{
			return Mathf.Abs(color.a - color2.a) > 24;
		}
		return true;
	}

	private Color32 SamplePaintColor(float normalizedX, float normalizedZ)
	{
		if (_paintColors == null)
		{
			return SourceHeightmap.GetBiomeColor(DUtils.SmoothStep(0f, 1f, normalizedX), DUtils.SmoothStep(0f, 1f, normalizedZ));
		}
		int width = SourceHeightmap.m_width;
		int num = width + 1;
		GridWeights(normalizedX, normalizedZ, width, out var minimumX, out var minimumZ, out var xFraction, out var zFraction);
		Color32 a = _paintColors[minimumZ * num + minimumX];
		Color32 b = _paintColors[minimumZ * num + minimumX + 1];
		Color32 a2 = _paintColors[(minimumZ + 1) * num + minimumX];
		return Color32.Lerp(b: Color32.Lerp(a2, _paintColors[(minimumZ + 1) * num + minimumX + 1], xFraction), a: Color32.Lerp(a, b, xFraction), t: zFraction);
	}

	public string DebugSurfaceInfo()
	{
		string text = _paintColors == null ? Loc.T("cave.report.biome") : Loc.T("cave.report.paint", _paintColors.Length);
		int num = ((!(_material == null)) ? _material.GetInstanceID() : 0);
		Vector3 worldPosition = new Vector3(_zoneMinimumX + _zoneSize * 0.5f, 0f, _zoneMinimumZ + _zoneSize * 0.5f);
		GetSurfaceAttributes(worldPosition, out var textureCoordinates, out var surfaceColor);
		GetSurfaceAttributes(new Vector3(_zoneMinimumX + 0.5f, 0f, _zoneMinimumZ + 0.5f), out var textureCoordinates2, out var surfaceColor2);
		return Loc.T("cave.report.surface", text, num, textureCoordinates, surfaceColor, textureCoordinates2, surfaceColor2);
	}
}
