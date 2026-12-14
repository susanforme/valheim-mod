using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace PlanBuild.Blueprints;

public static class TerrainTools
{
	public static void Save(TerrainComp compiler)
	{
		if (!compiler.m_nview || !compiler.m_nview.IsValid() || !compiler.m_nview.IsOwner()) return;
		compiler.m_operations++;
		compiler.m_lastOpPoint = Vector3.zero;
		compiler.m_lastOpRadius = 0f;
		compiler.Save();
		compiler.m_hmap.Poke();
	}

	private static Indices FilterByBlockCheck(Indices indices, BlockCheck blockCheck)
	{
		indices.HeightIndices = indices.HeightIndices.Where((HeightIndex index) => CheckBlocking(index.Position, blockCheck)).ToArray();
		indices.PaintIndices = indices.PaintIndices.Where((PaintIndex index) => CheckBlocking(index.Position, blockCheck)).ToArray();
		return indices;
	}

	private static IEnumerable<TerrainComp> GetTerrainCompilersWithCircle(Vector3 position, float radius)
	{
		List<Heightmap> list = new List<Heightmap>();
		Heightmap.FindHeightmap(position, radius + 1f, list);
		Vector3 pos = position;
		return from hmap in list
			where ZNetScene.InActiveArea(pos, ZoneSystem.GetZone(hmap.transform.position))
			select hmap.GetAndCreateTerrainCompiler();
	}

	private static IEnumerable<TerrainComp> GetTerrainCompilersWithRect(Vector3 position, float width, float depth, float angle)
	{
		List<Heightmap> list = new List<Heightmap>();
		float num = Mathf.Max(width, depth);
		float num2 = Mathf.Abs(Mathf.Sin(angle)) + Mathf.Abs(Mathf.Cos(angle));
		float num3 = num * num2 / 2f;
		Heightmap.FindHeightmap(position, num3 + 1f, list);
		Vector3 pos = position;
		return from hmap in list
			where ZNetScene.InActiveArea(pos, ZoneSystem.GetZone(hmap.transform.position))
			select hmap.GetAndCreateTerrainCompiler();
	}

	public static Dictionary<TerrainComp, Indices> GetCompilerIndicesWithCircle(Vector3 centerPos, float diameter, BlockCheck blockCheck)
	{
		return (from kvp in GetTerrainCompilersWithCircle(centerPos, diameter / 2f).ToDictionary((TerrainComp comp) => comp, (TerrainComp comp) => new Indices
			{
				HeightIndices = (from index in GetHeightIndicesWithCircle(comp, centerPos, diameter)
					where CheckBlocking(index.Position, blockCheck)
					select index).ToArray(),
				PaintIndices = (from index in GetPaintIndicesWithCircle(comp, centerPos, diameter)
					where CheckBlocking(index.Position, blockCheck)
					select index).ToArray()
			})
			where kvp.Value.HeightIndices.Count() + kvp.Value.PaintIndices.Count() > 0
			select kvp).ToDictionary((KeyValuePair<TerrainComp, Indices> kvp) => kvp.Key, (KeyValuePair<TerrainComp, Indices> kvp) => kvp.Value);
	}

	public static Dictionary<TerrainComp, Indices> GetCompilerIndicesWithRect(Vector3 centerPos, float width, float depth, float angle, BlockCheck blockCheck)
	{
		return (from kvp in GetTerrainCompilersWithRect(centerPos, width, depth, angle).ToDictionary((TerrainComp comp) => comp, (TerrainComp comp) => new Indices
			{
				HeightIndices = (from index in GetHeightIndicesWithRect(comp, centerPos, width, depth, angle)
					where CheckBlocking(index.Position, blockCheck)
					select index).ToArray(),
				PaintIndices = (from index in GetPaintIndicesWithRect(comp, centerPos, width, depth, angle)
					where CheckBlocking(index.Position, blockCheck)
					select index).ToArray()
			})
			where kvp.Value.HeightIndices.Count() + kvp.Value.PaintIndices.Count() > 0
			select kvp).ToDictionary((KeyValuePair<TerrainComp, Indices> kvp) => kvp.Key, (KeyValuePair<TerrainComp, Indices> kvp) => kvp.Value);
	}

	public static void SetTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, float smooth, float delta)
	{
		Action<TerrainComp, HeightIndex> action = delegate(TerrainComp compiler, HeightIndex heightIndex)
		{
			float num = CalculateSmooth(smooth, heightIndex.Distance);
			int index = heightIndex.Index;
			compiler.m_levelDelta[index] = delta * num;
			compiler.m_smoothDelta[index] = 0f;
			compiler.m_modifiedHeight[index] = compiler.m_levelDelta[index] != 0f;
		};
		DoHeightOperation(compilerIndices, pos, radius, action);
	}

	private static float CalculateSmooth(float smooth, float distance)
	{
		if (!(1f - distance >= smooth))
		{
			return (1f - distance) / smooth;
		}
		return 1f;
	}

	private static float CalculateSlope(float angle, float distanceWidth, float distanceDepth)
	{
		return Mathf.Sin(angle) * distanceWidth + Mathf.Cos(angle) * distanceDepth;
	}

	public static void RaiseTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, float smooth, float amount)
	{
		Action<TerrainComp, HeightIndex> action = delegate(TerrainComp compiler, HeightIndex heightIndex)
		{
			float num = CalculateSmooth(smooth, heightIndex.Distance);
			int index = heightIndex.Index;
			compiler.m_levelDelta[index] += num * amount + compiler.m_smoothDelta[index];
			compiler.m_smoothDelta[index] = 0f;
			compiler.m_modifiedHeight[index] = compiler.m_levelDelta[index] != 0f;
		};
		DoHeightOperation(compilerIndices, pos, radius, action);
	}

	public static void LevelTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, float smooth, float altitude)
	{
		Action<TerrainComp, HeightIndex> action = delegate(TerrainComp compiler, HeightIndex heightIndex)
		{
			float num = CalculateSmooth(smooth, heightIndex.Distance);
			int index = heightIndex.Index;
			compiler.m_levelDelta[index] += num * (altitude - compiler.m_hmap.m_heights[index]);
			compiler.m_smoothDelta[index] = 0f;
			compiler.m_modifiedHeight[index] = compiler.m_levelDelta[index] != 0f;
		};
		DoHeightOperation(compilerIndices, pos, radius, action);
	}

	public static void SlopeTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, float angle, float smooth, float altitude, float amount)
	{
		Action<TerrainComp, HeightIndex> action = delegate(TerrainComp compiler, HeightIndex heightIndex)
		{
			float num = altitude + CalculateSlope(angle, heightIndex.DistanceWidth, heightIndex.DistanceDepth) * amount / 2f;
			float num2 = CalculateSmooth(smooth, heightIndex.Distance);
			int index = heightIndex.Index;
			compiler.m_levelDelta[index] += num2 * (num - compiler.m_hmap.m_heights[index]);
			compiler.m_smoothDelta[index] = 0f;
			compiler.m_modifiedHeight[index] = compiler.m_levelDelta[index] != 0f;
		};
		DoHeightOperation(compilerIndices, pos, radius, action);
	}

	public static void ResetTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius)
	{
		List<TerrainModifier> list = new List<TerrainModifier>();
		TerrainModifier.GetModifiers(pos, radius + 1f, list);
		foreach (TerrainModifier item in list)
		{
			if (!(item.m_nview == null))
			{
				item.m_nview.ClaimOwnership();
				ZNetScene.instance.Destroy(item.gameObject);
			}
		}
		Action<TerrainComp, HeightIndex> action = delegate(TerrainComp compiler, HeightIndex heightIndex)
		{
			int index = heightIndex.Index;
			compiler.m_levelDelta[index] = 0f;
			compiler.m_smoothDelta[index] = 0f;
			compiler.m_modifiedHeight[index] = false;
		};
		DoHeightOperation(compilerIndices, pos, radius, action);
		PaintTerrain(compilerIndices, pos, radius, Heightmap.m_paintMaskNothing);
	}

	public static void PaintTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, TerrainModifier.PaintType type)
	{
		PaintTerrain(compilerIndices, pos, radius, type switch
		{
			TerrainModifier.PaintType.Dirt => Heightmap.m_paintMaskDirt,
			TerrainModifier.PaintType.Cultivate => Heightmap.m_paintMaskCultivated,
			TerrainModifier.PaintType.Paved => Heightmap.m_paintMaskPaved,
			TerrainModifier.PaintType.Reset => Heightmap.m_paintMaskNothing,
			_ => throw new ArgumentOutOfRangeException("type", type, "PaintType not supported"),
		});
	}

	public static void PaintTerrain(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, Color color)
	{
		Action<TerrainComp, int> action = delegate(TerrainComp compiler, int index)
		{
			Color color2 = color;
			color2.a = compiler.m_paintMask[index].a;
			compiler.m_paintMask[index] = color2;
			compiler.m_modifiedPaint[index] = true;
		};
		DoPaintOperation(compilerIndices, pos, radius, action);
	}

	public static Dictionary<Vector3, UndoActions.TerrainUndoData> GetData(Dictionary<TerrainComp, Indices> compilerIndices)
	{
		return compilerIndices.ToDictionary((KeyValuePair<TerrainComp, Indices> kvp) => kvp.Key.transform.position, (KeyValuePair<TerrainComp, Indices> kvp) => new UndoActions.TerrainUndoData
		{
			Heights = kvp.Value.HeightIndices.Select((HeightIndex heightIndex) => new UndoActions.HeightUndoData
			{
				Index = heightIndex.Index,
				HeightModified = kvp.Key.m_modifiedHeight[heightIndex.Index],
				Level = kvp.Key.m_levelDelta[heightIndex.Index],
				Smooth = kvp.Key.m_smoothDelta[heightIndex.Index]
			}).ToArray(),
			Paints = kvp.Value.PaintIndices.Select((PaintIndex paintIndex) => new UndoActions.PaintUndoData
			{
				Index = paintIndex.Index,
				PaintModified = kvp.Key.m_modifiedPaint[paintIndex.Index],
				Paint = kvp.Key.m_paintMask[paintIndex.Index]
			}).ToArray()
		});
	}

	private static Vector3 VertexToWorld(Heightmap hmap, int x, int y)
	{
		Vector3 position = hmap.transform.position;
		position.x += (float)(x - hmap.m_width / 2) * hmap.m_scale;
		position.z += (float)(y - hmap.m_width / 2) * hmap.m_scale;
		return position;
	}

	private static void DoHeightOperation(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, Action<TerrainComp, HeightIndex> action)
	{
		if (!PlanAuthority.Terrain || !PrivateArea.CheckAccess(pos, radius, true)) return;
		foreach (var compiler in compilerIndices.Keys)
		{
			var view = compiler.GetComponent<ZNetView>();
			if (!view || !view.IsValid()) return;
			if (!view.IsOwner()) view.ClaimOwnership();
			if (!view.IsOwner()) return;
		}
		Dictionary<Vector3, UndoActions.TerrainUndoData> data = GetData(compilerIndices);
		foreach (KeyValuePair<TerrainComp, Indices> compilerIndex in compilerIndices)
		{
			TerrainComp key = compilerIndex.Key;
			HeightIndex[] heightIndices = compilerIndex.Value.HeightIndices;
			HeightIndex[] array = heightIndices;
			foreach (HeightIndex arg in array)
			{
				action(key, arg);
			}
			Save(key);
		}
		ClutterSystem.instance?.ResetGrass(pos, radius);
		Dictionary<Vector3, UndoActions.TerrainUndoData> data2 = GetData(compilerIndices);
		UndoActions.UndoTerrain action2 = new UndoActions.UndoTerrain(data, data2, pos, radius);
		BlueprintUndo.Add(action2, PlanAction.Terrain, pos, radius);
	}

	private static void DoPaintOperation(Dictionary<TerrainComp, Indices> compilerIndices, Vector3 pos, float radius, Action<TerrainComp, int> action)
	{
		if (!PlanAuthority.Terrain || !PrivateArea.CheckAccess(pos, radius, true)) return;
		foreach (var compiler in compilerIndices.Keys)
		{
			var view = compiler.GetComponent<ZNetView>();
			if (!view || !view.IsValid()) return;
			if (!view.IsOwner()) view.ClaimOwnership();
			if (!view.IsOwner()) return;
		}
		Dictionary<Vector3, UndoActions.TerrainUndoData> data = GetData(compilerIndices);
		foreach (KeyValuePair<TerrainComp, Indices> compilerIndex in compilerIndices)
		{
			TerrainComp key = compilerIndex.Key;
			PaintIndex[] paintIndices = compilerIndex.Value.PaintIndices;
			PaintIndex[] array = paintIndices;
			foreach (PaintIndex paintIndex in array)
			{
				action(key, paintIndex.Index);
			}
			Save(key);
		}
		ClutterSystem.instance?.ResetGrass(pos, radius);
		Dictionary<Vector3, UndoActions.TerrainUndoData> data2 = GetData(compilerIndices);
		UndoActions.UndoTerrain action2 = new UndoActions.UndoTerrain(data, data2, pos, radius);
		BlueprintUndo.Add(action2, PlanAction.Terrain, pos, radius);
	}

	private static bool CheckBlocking(Vector3 position, BlockCheck blockCheck)
	{
		if (blockCheck == BlockCheck.Off)
		{
			return true;
		}
		bool flag = ZoneSystem.instance.IsBlocked(position);
		if (flag && blockCheck == BlockCheck.On)
		{
			return false;
		}
		if (!flag && blockCheck == BlockCheck.Inverse)
		{
			return false;
		}
		return true;
	}

	private static IEnumerable<HeightIndex> GetHeightIndicesWithCircle(TerrainComp compiler, Vector3 centerPos, float diameter)
	{
		List<HeightIndex> list = new List<HeightIndex>();
		float num = diameter / 2f;
		int num2 = compiler.m_width + 1;
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				Vector3 position = VertexToWorld(compiler.m_hmap, j, i);
				float num3 = position.x - centerPos.x;
				float num4 = position.z - centerPos.z;
				float num5 = Mathf.Sqrt(num3 * num3 + num4 * num4);
				if (!(num5 > num))
				{
					list.Add(new HeightIndex
					{
						Index = i * num2 + j,
						Position = position,
						DistanceWidth = num3 / num,
						DistanceDepth = num4 / num,
						Distance = num5 / num
					});
				}
			}
		}
		return list;
	}

	private static float GetX(float x, float y, float angle)
	{
		return Mathf.Cos(angle) * x - Mathf.Sin(angle) * y;
	}

	private static float GetY(float x, float y, float angle)
	{
		return Mathf.Sin(angle) * x + Mathf.Cos(angle) * y;
	}

	private static IEnumerable<HeightIndex> GetHeightIndicesWithRect(TerrainComp compiler, Vector3 centerPos, float width, float depth, float angle)
	{
		List<HeightIndex> list = new List<HeightIndex>();
		float num = width / 2f;
		float num2 = depth / 2f;
		int num3 = compiler.m_width + 1;
		for (int i = 0; i < num3; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				Vector3 position = VertexToWorld(compiler.m_hmap, i, j);
				float x = position.x - centerPos.x;
				float y = position.z - centerPos.z;
				float x2 = GetX(x, y, angle);
				float y2 = GetY(x, y, angle);
				if (!(Mathf.Abs(x2) > num) && !(Mathf.Abs(y2) > num2))
				{
					float num4 = Mathf.Min(num - Mathf.Abs(x2), num2 - Mathf.Abs(y2));
					list.Add(new HeightIndex
					{
						Index = j * num3 + i,
						Position = position,
						DistanceWidth = x2 / num,
						DistanceDepth = y2 / num2,
						Distance = 1f - num4 / Mathf.Min(num, num2)
					});
				}
			}
		}
		return list;
	}

	private static IEnumerable<PaintIndex> GetPaintIndicesWithRect(TerrainComp compiler, Vector3 centerPos, float width, float depth, float angle)
	{
		List<PaintIndex> list = new List<PaintIndex>();
		compiler.m_hmap.WorldToVertexMask(centerPos, out var x, out var y);
		float num = width / 2f / compiler.m_hmap.m_scale;
		float num2 = depth / 2f / compiler.m_hmap.m_scale;
		int num3 = compiler.m_width + 1;
		for (int i = 0; i < num3; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				int num4 = i - x;
				int num5 = j - y;
				float x2 = GetX(num4, num5, angle);
				float y2 = GetY(num4, num5, angle);
				if (!(Mathf.Abs(x2) > num) && !(Mathf.Abs(y2) > num2))
				{
					list.Add(new PaintIndex
					{
						Index = j * num3 + i,
						Position = VertexToWorld(compiler.m_hmap, i, j)
					});
				}
			}
		}
		return list;
	}

	private static IEnumerable<PaintIndex> GetPaintIndicesWithCircle(TerrainComp compiler, Vector3 centerPos, float diameter)
	{
		List<PaintIndex> list = new List<PaintIndex>();
		compiler.m_hmap.WorldToVertexMask(centerPos, out var x, out var y);
		float num = diameter / 2f / compiler.m_hmap.m_scale;
		int num2 = compiler.m_width + 1;
		Vector2 a = new Vector2(x, y);
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				float num3 = Vector2.Distance(a, new Vector2(j, i));
				if (!(num3 > num))
				{
					list.Add(new PaintIndex
					{
						Index = i * num2 + j,
						Position = VertexToWorld(compiler.m_hmap, j, i)
					});
				}
			}
		}
		return list;
	}
}
