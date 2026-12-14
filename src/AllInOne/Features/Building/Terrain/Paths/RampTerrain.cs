using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RampTerrain
{
	internal const float MinLength = 2f;

	internal static Color DeepNorthSnow => new Color(0f, LandscapeSettings.snowDepth.Value, 0f, 1f);

	public static bool TrySnapToVertex(Vector3 position, out Vector3 snapped)
	{
		snapped = position;
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap == null || heightmap.IsDistantLod)
		{
			return false;
		}
		heightmap.WorldToVertex(position, out var x, out var y);
		Vector3 position2 = heightmap.transform.position;
		int num = heightmap.m_width / 2;
		snapped = new Vector3(position2.x + (float)(x - num) * heightmap.m_scale, position2.y + heightmap.GetHeight(x, y), position2.z + (float)(y - num) * heightmap.m_scale);
		return true;
	}

	public static RampPlan BuildPlan(RampShape shape)
	{
		RampPlan rampPlan = BuildPlan(shape, LandscapeSettings.rampPaint.Value, "ramp_err_size");
		rampPlan.Shape = shape;
		return rampPlan;
	}

	public static RampPlan BuildPlan(ITerrainPath path, LandscapeSettings.RampPaint paint, string sizeToken)
	{
		RampPlan rampPlan = new RampPlan
		{
			Path = path,
			Paint = paint
		};
		ITerrainShaper terrainShaper = path as ITerrainShaper;
		float value = LandscapeSettings.rampMaxSlope.Value;
		int value2 = LandscapeSettings.rampMaxVertices.Value;
		if (path.Length < 2f)
		{
			rampPlan.Reason = RampText.Get("ramp_err_short");
			return rampPlan;
		}
		if (path.SlopeDegrees > value)
		{
			rampPlan.Reason = RampText.Get("ramp_err_slope", path.SlopeDegrees.ToString("F0"), value.ToString("F0"));
			return rampPlan;
		}
		path.GetBounds(out var minX, out var maxX, out var minZ, out var maxZ);
		if (path.EstimatedArea > (float)value2 * 3f)
		{
			rampPlan.Reason = RampText.Get(sizeToken);
			return rampPlan;
		}
		float num = LandscapeTools.Min();
		float num2 = LandscapeTools.Max();
		bool flag = false;
		foreach (Heightmap allHeightmap in Heightmap.GetAllHeightmaps())
		{
			if (allHeightmap == null || allHeightmap.IsDistantLod)
			{
				continue;
			}
			Vector3 position = allHeightmap.transform.position;
			float num3 = (float)allHeightmap.m_width * allHeightmap.m_scale * 0.5f;
			if (position.x + num3 < minX || position.x - num3 > maxX || position.z + num3 < minZ || position.z - num3 > maxZ)
			{
				continue;
			}
			int num4 = allHeightmap.m_width + 1;
			allHeightmap.WorldToVertex(new Vector3(minX, 0f, minZ), out var x, out var y);
			allHeightmap.WorldToVertex(new Vector3(maxX, 0f, maxZ), out var x2, out var y2);
			x = Mathf.Max(x, 0);
			y = Mathf.Max(y, 0);
			x2 = Mathf.Min(x2, num4 - 1);
			y2 = Mathf.Min(y2, num4 - 1);
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(position);
			float[] array = null;
			float[] array2 = null;
			if (terrainComp != null && Terrain_Comp.Initialized(terrainComp))
			{
				array = Terrain_Comp.LevelDelta(terrainComp);
				array2 = Terrain_Comp.SmoothDelta(terrainComp);
			}
			RampHeightmapEdit rampHeightmapEdit = new RampHeightmapEdit
			{
				Heightmap = allHeightmap
			};
			int num5 = allHeightmap.m_width / 2;
			for (int i = y; i <= y2; i++)
			{
				for (int j = x; j <= x2; j++)
				{
					float worldX = position.x + (float)(j - num5) * allHeightmap.m_scale;
					float worldZ = position.z + (float)(i - num5) * allHeightmap.m_scale;
					float height = allHeightmap.GetHeight(j, i);
					float num6;
					if (terrainShaper != null)
					{
						if (!terrainShaper.Target(worldX, worldZ, height + position.y, out var targetHeight))
						{
							continue;
						}
						num6 = targetHeight - position.y;
					}
					else
					{
						if (!path.Sample(worldX, worldZ, out var weight, out var surface))
						{
							continue;
						}
						surface -= position.y;
						num6 = ((weight >= 1f) ? surface : Mathf.Lerp(height, surface, weight));
					}
					if (!(Mathf.Abs(num6 - height) < 0.005f))
					{
						int num7 = i * num4 + j;
						float num8 = num6 - height;
						if (array != null)
						{
							num8 += array[num7] + array2[num7];
						}
						if (num8 < num - 0.001f || num8 > num2 + 0.001f)
						{
							flag = true;
						}
						rampHeightmapEdit.Vertices.Add(new RampVertex
						{
							X = j,
							Y = i,
							Height = num6
						});
					}
				}
			}
			if (rampPlan.Paint != LandscapeSettings.RampPaint.None)
			{
				CollectPaint(path, allHeightmap, minX, maxX, minZ, maxZ, rampHeightmapEdit.Paint, rampPlan.Paint == LandscapeSettings.RampPaint.Snow);
			}
			if (rampHeightmapEdit.Vertices.Count > 0 || rampHeightmapEdit.Paint.Count > 0)
			{
				rampPlan.Edits.Add(rampHeightmapEdit);
				rampPlan.VertexCount += rampHeightmapEdit.Vertices.Count;
				if (rampPlan.VertexCount > value2)
				{
					rampPlan.Reason = RampText.Get(sizeToken);
					return rampPlan;
				}
			}
		}
		if (flag)
		{
			rampPlan.Reason = RampText.Get("ramp_err_height", Mathf.Max(Mathf.Abs(num), num2).ToString("F0"));
			return rampPlan;
		}
		if (rampPlan.Paint == LandscapeSettings.RampPaint.Snow && !rampPlan.Edits.Any((RampHeightmapEdit edit) => edit.Paint.Count > 0))
		{
			rampPlan.Reason = RampText.Get("snow_wrong_biome");
			return rampPlan;
		}
		rampPlan.IsValid = true;
		return rampPlan;
	}

	private static void CollectPaint(ITerrainPath path, Heightmap heightmap, float minX, float maxX, float minZ, float maxZ, List<RampPaintPixel> pixels, bool snowOnly)
	{
		Vector3 position = heightmap.transform.position;
		int num = heightmap.m_width + 1;
		heightmap.WorldToVertexMask(new Vector3(minX, 0f, minZ), out var x, out var y);
		heightmap.WorldToVertexMask(new Vector3(maxX, 0f, maxZ), out var x2, out var y2);
		x = Mathf.Max(x, 0);
		y = Mathf.Max(y, 0);
		x2 = Mathf.Min(x2, num - 1);
		y2 = Mathf.Min(y2, num - 1);
		int num2 = heightmap.m_width / 2;
		for (int i = y; i <= y2; i++)
		{
			for (int j = x; j <= x2; j++)
			{
				float num3 = position.x + ((float)(j - num2) - 0.5f) * heightmap.m_scale;
				float num4 = position.z + ((float)(i - num2) - 0.5f) * heightmap.m_scale;
				float num5 = path.PaintWeight(num3, num4);
				if ((!snowOnly || SnowBiome(num3, num4)) && num5 > 0.02f)
				{
					pixels.Add(new RampPaintPixel
					{
						X = j,
						Y = i,
						Strength = num5
					});
				}
			}
		}
	}

	internal static bool InSnowBiome(Heightmap.Biome biome)
	{
		if (biome != Heightmap.Biome.Mountain)
		{
			return biome == Heightmap.Biome.DeepNorth;
		}
		return true;
	}

	internal static LandscapeSettings.RampPaint NextPaint(LandscapeSettings.RampPaint current, bool forward, Player player)
	{
		int length = Enum.GetValues(typeof(LandscapeSettings.RampPaint)).Length;
		bool flag = player != null && InSnowBiome(player.GetCurrentBiome());
		LandscapeSettings.RampPaint rampPaint = current;
		for (int i = 0; i < length; i++)
		{
			rampPaint = (LandscapeSettings.RampPaint)((int)(rampPaint + (forward ? 1 : (-1)) + length) % length);
			if (rampPaint != LandscapeSettings.RampPaint.Snow || flag)
			{
				break;
			}
		}
		return rampPaint;
	}

	private static bool SnowBiome(float x, float z)
	{
		return InSnowBiome(WorldGenerator.instance.GetBiome(x, z));
	}

	private static Color SnowColor(float x, float z)
	{
		if (!WorldGenerator.IsDeepnorth(x, z))
		{
			return Heightmap.m_paintMaskDeepSnow;
		}
		return DeepNorthSnow;
	}

	private static Color PaintColor(LandscapeSettings.RampPaint paint)
	{
		return paint switch
		{
			LandscapeSettings.RampPaint.Cultivated => Heightmap.m_paintMaskCultivated,
			LandscapeSettings.RampPaint.Paved => Heightmap.m_paintMaskPaved,
			LandscapeSettings.RampPaint.Snow => Heightmap.m_paintMaskDeepSnow,
			LandscapeSettings.RampPaint.Grass => Heightmap.m_paintMaskNothing,
			_ => Heightmap.m_paintMaskDirt,
		};
	}

	public static bool CheckAccess(ITerrainPath path, out string reason)
	{
		reason = string.Empty;
		foreach (Vector3 item in path.AccessPoints())
		{
			if (!PrivateArea.CheckAccess(item, 0f, flash: false) || Location.IsInsideNoBuildLocation(item))
			{
				reason = RampText.Get("ramp_err_access");
				return false;
			}
		}
		return true;
	}

	public static void Apply(RampPlan plan, Action<Heightmap, TerrainComp, RampHeightmapEdit> beforeChange = null)
	{
		float min = LandscapeTools.Min();
		float max = LandscapeTools.Max();
		Vector3 centre = plan.Path.Centre;
		float radius = plan.Path.Radius;
		foreach (RampHeightmapEdit edit in plan.Edits)
		{
			Heightmap heightmap = edit.Heightmap;
			if (heightmap == null)
			{
				continue;
			}
			TerrainComp andCreateTerrainCompiler = heightmap.GetAndCreateTerrainCompiler();
			if (andCreateTerrainCompiler == null || !Terrain_Comp.Initialized(andCreateTerrainCompiler))
			{
				continue;
			}
			ZNetView zNetView = Terrain_Comp.NView(andCreateTerrainCompiler);
			if (zNetView == null || !zNetView.IsValid())
			{
				continue;
			}
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
			if (!zNetView.IsValid() || !zNetView.IsOwner()) continue;
			TerrainUndo.Record(plan, andCreateTerrainCompiler, centre, radius);
			beforeChange?.Invoke(heightmap, andCreateTerrainCompiler, edit);
			PondWater.TerrainGuard guard = PondWater.Guard(andCreateTerrainCompiler);
			float[] array = Terrain_Comp.LevelDelta(andCreateTerrainCompiler);
			float[] array2 = Terrain_Comp.SmoothDelta(andCreateTerrainCompiler);
			bool[] array3 = Terrain_Comp.ModifiedHeight(andCreateTerrainCompiler);
			int num = Terrain_Comp.Width(andCreateTerrainCompiler) + 1;
			foreach (RampVertex vertex in edit.Vertices)
			{
				int num2 = vertex.Y * num + vertex.X;
				float height = heightmap.GetHeight(vertex.X, vertex.Y);
				array[num2] = Mathf.Clamp(array[num2] + (vertex.Height - height) + array2[num2], min, max);
				array2[num2] = 0f;
				array3[num2] = true;
			}
			if (edit.Paint.Count > 0)
			{
				bool[] array4 = Terrain_Comp.ModifiedPaint(andCreateTerrainCompiler);
				Color[] array5 = Terrain_Comp.PaintMask(andCreateTerrainCompiler);
				Color color = PaintColor(plan.Paint);
				foreach (RampPaintPixel item in edit.Paint)
				{
					int num3 = item.Y * num + item.X;
					if (num3 < array5.Length)
					{
						if (plan.Paint == LandscapeSettings.RampPaint.Snow)
						{
							Vector3 vector = heightmap.VertexMaskToWorld(item.X, item.Y);
							color = SnowColor(vector.x, vector.z);
						}
						Color color2 = (array4[num3] ? array5[num3] : heightmap.GetPaintMask(item.X, item.Y));
						array5[num3] = new Color(Mathf.Lerp(color2.r, color.r, item.Strength), Mathf.Lerp(color2.g, color.g, item.Strength), Mathf.Lerp(color2.b, color.b, item.Strength), color2.a);
						array4[num3] = true;
					}
				}
			}
			if (PondWater.Restore(guard))
			{
				PondWater.ShowProtected();
			}
			Terrain_Comp.Save(andCreateTerrainCompiler);
			heightmap.Poke(1);
		}
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(centre, radius);
		}
	}
}
