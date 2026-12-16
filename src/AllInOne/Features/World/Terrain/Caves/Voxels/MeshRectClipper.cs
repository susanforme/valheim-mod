using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class MeshRectClipper
{
	private struct ClipVertex
	{
		public Vector3 Position;

		public Vector3 Normal;

		public Vector2 TextureCoordinates;

		public Color32 Color;

		public bool Pristine;
	}

	private readonly struct VertexKey(ClipVertex vertex) : IEquatable<VertexKey>
	{
		private readonly Vector3 _position = vertex.Position;

		private readonly Vector3 _normal = vertex.Normal;

		private readonly Vector2 _textureCoordinates = vertex.TextureCoordinates;

		public bool Equals(VertexKey other)
		{
			if (_position.Equals(other._position) && _normal.Equals(other._normal))
			{
				return _textureCoordinates.Equals(other._textureCoordinates);
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is VertexKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return (((_position.GetHashCode() * 397) ^ _normal.GetHashCode()) * 397) ^ _textureCoordinates.GetHashCode();
		}
	}

	private const int MaxPolygonVertices = 12;

	private static readonly ClipVertex[] PrimaryPolygonBuffer = new ClipVertex[12];

	private static readonly ClipVertex[] SecondaryPolygonBuffer = new ClipVertex[12];

	private static readonly List<Vector3> OutputVertices = new();

	private static readonly List<Vector3> OutputNormals = new();

	private static readonly List<Vector2> OutputTextureCoordinates = new();

	private static readonly List<Color32> OutputColors = new();

	private static readonly List<int> OutputTriangles = new();

	private static readonly List<bool> OutputPristine = new();

	private static readonly Dictionary<VertexKey, int> VertexIndices = new();

	private static int[] _sourceIndices = Array.Empty<int>();

	public static void Clip(List<Vector3> vertices, List<Vector3> normals, List<Vector2> textureCoordinates, List<Color32> colors, List<bool> pristine, List<int> triangles, float minX, float maxX, float minZ, float maxZ)
	{
		OutputPristine.Clear();
		OutputVertices.Clear();
		OutputNormals.Clear();
		OutputTextureCoordinates.Clear();
		OutputColors.Clear();
		OutputTriangles.Clear();
		VertexIndices.Clear();
		if (_sourceIndices.Length < vertices.Count)
		{
			_sourceIndices = new int[vertices.Count];
		}
		for (int i = 0; i < vertices.Count; i++)
		{
			_sourceIndices[i] = -1;
		}
		for (int j = 0; j + 2 < triangles.Count; j += 3)
		{
			ClipVertex[] first = PrimaryPolygonBuffer;
			ClipVertex[] second = SecondaryPolygonBuffer;
			int count = 3;
			bool flag = true;
			for (int k = 0; k < 3; k++)
			{
				int index = triangles[j + k];
				Vector3 position = vertices[index];
				flag &= position.x >= minX && position.x <= maxX && position.z >= minZ && position.z <= maxZ;
				first[k] = new ClipVertex
				{
					Position = position,
					Normal = normals[index],
					TextureCoordinates = textureCoordinates[index],
					Color = colors[index],
					Pristine = pristine[index]
				};
			}
			if (flag)
			{
				if (CoplanarWithMin(first, 3, minX, minZ) || Vector3.Cross(first[1].Position - first[0].Position, first[2].Position - first[0].Position).sqrMagnitude < 1E-10f)
				{
					continue;
				}
				for (int l = 0; l < 3; l++)
				{
					int num = triangles[j + l];
					if (_sourceIndices[num] < 0)
					{
						_sourceIndices[num] = Add(first[l]);
					}
					OutputTriangles.Add(_sourceIndices[num]);
				}
				continue;
			}
			count = ClipPlane(first, count, second, axisX: true, minX, keepGreater: true);
			Swap(ref first, ref second);
			count = ClipPlane(first, count, second, axisX: true, maxX, keepGreater: false);
			Swap(ref first, ref second);
			count = ClipPlane(first, count, second, axisX: false, minZ, keepGreater: true);
			Swap(ref first, ref second);
			count = ClipPlane(first, count, second, axisX: false, maxZ, keepGreater: false);
			Swap(ref first, ref second);
			if (count >= 3 && !CoplanarWithMin(first, count, minX, minZ))
			{
				for (int m = 1; m + 1 < count; m++)
				{
					Emit(first[0], first[m], first[m + 1]);
				}
			}
		}
		vertices.Clear();
		vertices.AddRange(OutputVertices);
		normals.Clear();
		normals.AddRange(OutputNormals);
		textureCoordinates.Clear();
		textureCoordinates.AddRange(OutputTextureCoordinates);
		colors.Clear();
		colors.AddRange(OutputColors);
		triangles.Clear();
		triangles.AddRange(OutputTriangles);
		pristine.Clear();
		pristine.AddRange(OutputPristine);
	}

	private static int ClipPlane(ClipVertex[] input, int count, ClipVertex[] output, bool axisX, float bound, bool keepGreater)
	{
		if (count == 0)
		{
			return 0;
		}
		int num = 0;
		ClipVertex clipVertex = input[count - 1];
		bool flag = Inside(clipVertex, axisX, bound, keepGreater);
		for (int i = 0; i < count; i++)
		{
			ClipVertex clipVertex2 = input[i];
			bool flag2 = Inside(clipVertex2, axisX, bound, keepGreater);
			if (flag2 != flag && num < 12)
			{
				output[num++] = Intersect(clipVertex, clipVertex2, axisX, bound);
			}
			if (flag2 && num < 12)
			{
				output[num++] = clipVertex2;
			}
			clipVertex = clipVertex2;
			flag = flag2;
		}
		return num;
	}

	private static bool Inside(ClipVertex vertex, bool axisX, float bound, bool keepGreater)
	{
		float num = (axisX ? vertex.Position.x : vertex.Position.z);
		if (!keepGreater)
		{
			return num <= bound;
		}
		return num >= bound;
	}

	private static ClipVertex Intersect(ClipVertex firstVertex, ClipVertex secondVertex, bool axisX, float bound)
	{
		float num = (axisX ? firstVertex.Position.x : firstVertex.Position.z);
		float num2 = (axisX ? secondVertex.Position.x : secondVertex.Position.z);
		ClipVertex clipVertex = ((num <= num2) ? firstVertex : secondVertex);
		ClipVertex clipVertex2 = ((num <= num2) ? secondVertex : firstVertex);
		float num3 = Mathf.Min(num, num2);
		float num4 = Mathf.Max(num, num2);
		float t = ((num4 - num3 > 1E-09f) ? ((bound - num3) / (num4 - num3)) : 0f);
		Vector3 position = Vector3.Lerp(clipVertex.Position, clipVertex2.Position, t);
		if (axisX)
		{
			position.x = bound;
		}
		else
		{
			position.z = bound;
		}
		return new ClipVertex
		{
			Position = position,
			Normal = Vector3.Slerp(clipVertex.Normal, clipVertex2.Normal, t),
			TextureCoordinates = Vector2.Lerp(clipVertex.TextureCoordinates, clipVertex2.TextureCoordinates, t),
			Color = Color32.Lerp(clipVertex.Color, clipVertex2.Color, t),
			Pristine = (clipVertex.Pristine && clipVertex2.Pristine)
		};
	}

	private static bool CoplanarWithMin(ClipVertex[] polygon, int count, float minX, float minZ)
	{
		bool flag = true;
		bool flag2 = true;
		for (int i = 0; i < count; i++)
		{
			flag &= polygon[i].Position.x == minX;
			flag2 &= polygon[i].Position.z == minZ;
		}
		return flag | flag2;
	}

	private static void Emit(ClipVertex firstVertex, ClipVertex secondVertex, ClipVertex thirdVertex)
	{
		if (!(Vector3.Cross(secondVertex.Position - firstVertex.Position, thirdVertex.Position - firstVertex.Position).sqrMagnitude < 1E-10f))
		{
			OutputTriangles.Add(Add(firstVertex));
			OutputTriangles.Add(Add(secondVertex));
			OutputTriangles.Add(Add(thirdVertex));
		}
	}

	private static int Add(ClipVertex vertex)
	{
		VertexKey key = new VertexKey(vertex);
		if (VertexIndices.TryGetValue(key, out var value))
		{
			return value;
		}
		int count = OutputVertices.Count;
		OutputVertices.Add(vertex.Position);
		OutputNormals.Add(vertex.Normal);
		OutputTextureCoordinates.Add(vertex.TextureCoordinates);
		OutputColors.Add(vertex.Color);
		OutputPristine.Add(vertex.Pristine);
		VertexIndices.Add(key, count);
		return count;
	}

	private static void Swap(ref ClipVertex[] first, ref ClipVertex[] second)
	{
		ClipVertex[] array = second;
		ClipVertex[] array2 = first;
		first = array;
		second = array2;
	}
}
