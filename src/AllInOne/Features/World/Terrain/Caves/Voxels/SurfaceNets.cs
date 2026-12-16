using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class SurfaceNets
{
	private const float PristineBorderSink = 0.03f;

	private const float CarvedBorderSink = 0.05f;

	private const float CeilingNormalY = -0.55f;

	private static readonly float CeilingNormalXZ = Mathf.Sqrt(0.6975f);

	private static readonly List<Vector3> Vertices = new();

	private static readonly List<Vector3> Normals = new();

	private static readonly List<Color32> Colors = new();

	private static readonly List<Vector2> TextureCoordinates = new();

	private static readonly List<int> Triangles = new();

	public static readonly List<bool> Pristine = new();

	private static int[] _cellVertices = Array.Empty<int>();

	private static Vector3Int _cellMinimum;

	private static Vector3Int _cellMaximum;

	private static int _sizeX;

	private static int _sizeZ;

	private static readonly float[] CornerDensities = new float[8];

	private static readonly int[,] CornerOffset = new int[8, 3]
	{
		{ 0, 0, 0 },
		{ 1, 0, 0 },
		{ 0, 1, 0 },
		{ 1, 1, 0 },
		{ 0, 0, 1 },
		{ 1, 0, 1 },
		{ 0, 1, 1 },
		{ 1, 1, 1 }
	};

	private static readonly int[,] CellEdges = new int[12, 2]
	{
		{ 0, 1 },
		{ 2, 3 },
		{ 4, 5 },
		{ 6, 7 },
		{ 0, 2 },
		{ 1, 3 },
		{ 4, 6 },
		{ 5, 7 },
		{ 0, 4 },
		{ 1, 5 },
		{ 2, 6 },
		{ 3, 7 }
	};

	private static bool _allPristine;

	private static float[] _samples = Array.Empty<float>();

	private static int _sampleStrideY;

	private static int _sampleStrideZ;

	public static bool Build(VoxelZone zone, Vector3Int sampleMin, Vector3Int sampleMax, bool allPristine, out List<Vector3> vertices, out List<Vector3> normals, out List<Color32> colors, out List<Vector2> uvs, out List<int> triangles)
	{
		_allPristine = allPristine;
		vertices = Vertices;
		normals = Normals;
		colors = Colors;
		uvs = TextureCoordinates;
		triangles = Triangles;
		Vertices.Clear();
		Normals.Clear();
		Colors.Clear();
		TextureCoordinates.Clear();
		Triangles.Clear();
		Pristine.Clear();
		if (sampleMin.x >= sampleMax.x || sampleMin.y >= sampleMax.y || sampleMin.z >= sampleMax.z)
		{
			return false;
		}
		_cellMinimum = new Vector3Int(Mathf.Max(0, sampleMin.x - 1), Mathf.Max(0, sampleMin.y - 1), Mathf.Max(0, sampleMin.z - 1));
		_cellMaximum = new Vector3Int(Mathf.Min(zone.NX - 2, sampleMax.x - 1), Mathf.Min(zone.NY - 2, sampleMax.y - 1), Mathf.Min(zone.NZ - 2, sampleMax.z - 1));
		_sizeX = _cellMaximum.x - _cellMinimum.x + 1;
		_sizeZ = _cellMaximum.z - _cellMinimum.z + 1;
		int num = _sizeX * (_cellMaximum.y - _cellMinimum.y + 1) * _sizeZ;
		if (_cellVertices.Length < num)
		{
			_cellVertices = new int[num];
		}
		for (int i = 0; i < num; i++)
		{
			_cellVertices[i] = -1;
		}
		CacheSamples(zone);
		PlaceVertices(zone);
		if (Vertices.Count == 0)
		{
			return false;
		}
		EmitQuads(sampleMin, sampleMax);
		return Triangles.Count > 0;
	}

	private static void CacheSamples(VoxelZone zone)
	{
		_sampleStrideZ = _sizeX + 1;
		_sampleStrideY = _sampleStrideZ * (_sizeZ + 1);
		int num = _sampleStrideY * (_cellMaximum.y - _cellMinimum.y + 2);
		if (_samples.Length < num)
		{
			_samples = new float[num];
		}
		int num2 = 0;
		for (int i = _cellMinimum.y; i <= _cellMaximum.y + 1; i++)
		{
			for (int j = _cellMinimum.z; j <= _cellMaximum.z + 1; j++)
			{
				for (int k = _cellMinimum.x; k <= _cellMaximum.x + 1; k++)
				{
					_samples[num2++] = zone.D(k, i, j);
				}
			}
		}
	}

	private static int SampleIndex(int sampleX, int sampleY, int sampleZ)
	{
		return (sampleY - _cellMinimum.y) * _sampleStrideY + (sampleZ - _cellMinimum.z) * _sampleStrideZ + (sampleX - _cellMinimum.x);
	}

	private static void PlaceVertices(VoxelZone zone)
	{
		for (int i = _cellMinimum.y; i <= _cellMaximum.y; i++)
		{
			for (int j = _cellMinimum.z; j <= _cellMaximum.z; j++)
			{
				for (int k = _cellMinimum.x; k <= _cellMaximum.x; k++)
				{
					float[] cornerDensities = CornerDensities;
					float[] samples = _samples;
					int num = SampleIndex(k, i, j);
					int num2 = num + _sampleStrideY;
					cornerDensities[0] = samples[num];
					cornerDensities[1] = samples[num + 1];
					cornerDensities[2] = samples[num2];
					cornerDensities[3] = samples[num2 + 1];
					cornerDensities[4] = samples[num + _sampleStrideZ];
					cornerDensities[5] = samples[num + _sampleStrideZ + 1];
					cornerDensities[6] = samples[num2 + _sampleStrideZ];
					cornerDensities[7] = samples[num2 + _sampleStrideZ + 1];
					int num3 = 0;
					for (int l = 0; l < 8; l++)
					{
						if (cornerDensities[l] > 0f)
						{
							num3 |= 1 << l;
						}
					}
					if (num3 != 0 && num3 != 255)
					{
						Vector3 vector = AverageEdgeCrossing(cornerDensities) + new Vector3(k, i, j);
						Vector3 vector2 = new Vector3(vector.x * zone.HorizontalSpacing, vector.y * 1f, vector.z * zone.HorizontalSpacing);
						bool flag = _allPristine || zone.IsPristineCell(k, i, j);
						if (flag && zone.TryVanillaSurfaceHeight(zone.Origin.x + vector2.x, zone.Origin.z + vector2.z, out var height))
						{
							vector2.y = height - zone.Origin.y;
						}
						if ((k == 0 && !zone.HasNeighborNX) || (k == zone.NX - 2 && !zone.HasNeighborPX) || (j == 0 && !zone.HasNeighborNZ) || (j == zone.NZ - 2 && !zone.HasNeighborPZ))
						{
							vector2.y -= (flag ? 0.03f : 0.05f);
						}
						zone.GetSurfaceAttributes(zone.Origin + vector2, out var textureCoordinates, out var surfaceColor);
						if (!flag)
						{
							surfaceColor = zone.UndergroundColor(surfaceColor, zone.Origin + vector2, textureCoordinates);
						}
						_cellVertices[CellIndex(k, i, j)] = Vertices.Count;
						Vertices.Add(vector2);
						Pristine.Add(flag);
						Normals.Add(CellNormal(zone, cornerDensities));
						Colors.Add(surfaceColor);
						TextureCoordinates.Add(textureCoordinates);
					}
				}
			}
		}
	}

	private static Vector3 AverageEdgeCrossing(float[] cornerDensities)
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		for (int i = 0; i < 12; i++)
		{
			int num2 = CellEdges[i, 0];
			int num3 = CellEdges[i, 1];
			if (cornerDensities[num2] > 0f != cornerDensities[num3] > 0f)
			{
				float num4 = cornerDensities[num2] / (cornerDensities[num2] - cornerDensities[num3]);
				zero += new Vector3((float)CornerOffset[num2, 0] + num4 * (float)(CornerOffset[num3, 0] - CornerOffset[num2, 0]), (float)CornerOffset[num2, 1] + num4 * (float)(CornerOffset[num3, 1] - CornerOffset[num2, 1]), (float)CornerOffset[num2, 2] + num4 * (float)(CornerOffset[num3, 2] - CornerOffset[num2, 2]));
				num++;
			}
		}
		return zero / num;
	}

	private static Vector3 CellNormal(VoxelZone zone, float[] cornerDensities)
	{
		float num = (cornerDensities[1] + cornerDensities[3] + cornerDensities[5] + cornerDensities[7] - cornerDensities[0] - cornerDensities[2] - cornerDensities[4] - cornerDensities[6]) * 0.25f;
		float num2 = (cornerDensities[2] + cornerDensities[3] + cornerDensities[6] + cornerDensities[7] - cornerDensities[0] - cornerDensities[1] - cornerDensities[4] - cornerDensities[5]) * 0.25f;
		float num3 = (cornerDensities[4] + cornerDensities[5] + cornerDensities[6] + cornerDensities[7] - cornerDensities[0] - cornerDensities[1] - cornerDensities[2] - cornerDensities[3]) * 0.25f;
		Vector3 vector = new Vector3(num / zone.HorizontalSpacing, num2 / 1f, num3 / zone.HorizontalSpacing);
		Vector3 result = ((vector.sqrMagnitude > 1E-08f) ? (-vector).normalized : Vector3.up);
		if (result.y < -0.55f)
		{
			Vector3 vector2 = new Vector3(result.x, 0f, result.z);
			if (vector2.sqrMagnitude < 1E-06f)
			{
				vector2 = new Vector3(0.7f, 0f, 0.7f);
			}
			vector2.Normalize();
			result = new Vector3(vector2.x * CeilingNormalXZ, -0.55f, vector2.z * CeilingNormalXZ);
		}
		return result;
	}

	private static void EmitQuads(Vector3Int sampleMin, Vector3Int sampleMax)
	{
		float[] samples = _samples;
		for (int i = sampleMin.y; i < sampleMax.y; i++)
		{
			for (int j = sampleMin.z; j < sampleMax.z; j++)
			{
				for (int k = sampleMin.x; k < sampleMax.x; k++)
				{
					int num = SampleIndex(k, i, j);
					bool flag = samples[num] > 0f;
					if (samples[num + 1] > 0f != flag)
					{
						EmitQuad(flag, new Vector3Int(k, i - 1, j - 1), new Vector3Int(k, i, j - 1), new Vector3Int(k, i, j), new Vector3Int(k, i - 1, j));
					}
					if (samples[num + _sampleStrideY] > 0f != flag)
					{
						EmitQuad(flag, new Vector3Int(k - 1, i, j - 1), new Vector3Int(k - 1, i, j), new Vector3Int(k, i, j), new Vector3Int(k, i, j - 1));
					}
					if (samples[num + _sampleStrideZ] > 0f != flag)
					{
						EmitQuad(flag, new Vector3Int(k - 1, i - 1, j), new Vector3Int(k, i - 1, j), new Vector3Int(k, i, j), new Vector3Int(k - 1, i, j));
					}
				}
			}
		}
	}

	private static void EmitQuad(bool solidLower, Vector3Int firstCell, Vector3Int secondCell, Vector3Int thirdCell, Vector3Int fourthCell)
	{
		int num = CellVert(firstCell);
		int num2 = CellVert(secondCell);
		int num3 = CellVert(thirdCell);
		int num4 = CellVert(fourthCell);
		if (num >= 0 && num2 >= 0 && num3 >= 0 && num4 >= 0)
		{
			Triangles.Add(num);
			if (solidLower)
			{
				Triangles.Add(num2);
				Triangles.Add(num3);
				Triangles.Add(num);
				Triangles.Add(num3);
				Triangles.Add(num4);
			}
			else
			{
				Triangles.Add(num3);
				Triangles.Add(num2);
				Triangles.Add(num);
				Triangles.Add(num4);
				Triangles.Add(num3);
			}
		}
	}

	private static int CellVert(Vector3Int cell)
	{
		if (cell.x < _cellMinimum.x || cell.y < _cellMinimum.y || cell.z < _cellMinimum.z || cell.x > _cellMaximum.x || cell.y > _cellMaximum.y || cell.z > _cellMaximum.z)
		{
			return -1;
		}
		return _cellVertices[CellIndex(cell.x, cell.y, cell.z)];
	}

	private static int CellIndex(int cellX, int cellY, int cellZ)
	{
		return ((cellY - _cellMinimum.y) * _sizeZ + (cellZ - _cellMinimum.z)) * _sizeX + (cellX - _cellMinimum.x);
	}
}
