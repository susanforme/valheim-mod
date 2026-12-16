using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class LimbRig
{
	internal const int LegL = 0;

	internal const int LegR = 1;

	internal const int ArmL = 2;

	internal const int ArmR = 3;

	internal const int Blade = 4;

	internal const int Count = 5;

	private readonly Vector3[] pivots = new Vector3[5];

	private readonly int[][] indices = new int[5][];

	private readonly float[][] weights = new float[5][];

	private readonly Vector3[] bindVertices;

	private readonly Vector3[] bindNormals;

	private readonly Vector3[] vertices;

	private readonly Vector3[] normals;

	private readonly Mesh mesh;

	private readonly float[] last = new float[5];

	private bool posed;

	private static readonly Dictionary<string, Vector3[]> cachedPivots = new Dictionary<string, Vector3[]>();

	private static readonly Dictionary<string, int[][]> cachedIndices = new Dictionary<string, int[][]>();

	private static readonly Dictionary<string, float[][]> cachedWeights = new Dictionary<string, float[][]>();

	private static readonly int[] Order = new int[5] { 4, 0, 1, 2, 3 };

	internal Mesh Mesh => mesh;

	internal static LimbRig Make(string model, Mesh shared)
	{
		try
		{
			if (shared == null)
			{
				return null;
			}
			int[][] array2;
			float[][] array3;
			if (!cachedPivots.TryGetValue(model, out var value))
			{
				byte[] array = Models.Raw(model + ".limbs");
				if (array == null)
				{
					cachedPivots[model] = null;
					return null;
				}
				value = new Vector3[5];
				array2 = new int[5][];
				array3 = new float[5][];
				using (GZipStream input = new GZipStream(new MemoryStream(array), CompressionMode.Decompress))
				{
					using BinaryReader binaryReader = new BinaryReader(input);
					if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "LMB1")
					{
						throw new Exception("not a limbs file");
					}
					int num = binaryReader.ReadInt32();
					int num2 = binaryReader.ReadInt32();
					if (num != shared.vertexCount || num2 != 5)
					{
						throw new Exception("the limbs do not fit the mesh (" + num + " / " + shared.vertexCount + ")");
					}
					for (int i = 0; i < 5; i++)
					{
						value[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
					}
					for (int j = 0; j < 5; j++)
					{
						byte[] array4 = binaryReader.ReadBytes(num);
						List<int> list = new List<int>();
						List<float> list2 = new List<float>();
						for (int k = 0; k < num; k++)
						{
							if (array4[k] > 4)
							{
								list.Add(k);
								list2.Add((float)(int)array4[k] / 255f);
							}
						}
						array2[j] = list.ToArray();
						array3[j] = list2.ToArray();
					}
				}
				cachedPivots[model] = value;
				cachedIndices[model] = array2;
				cachedWeights[model] = array3;
			}
			else
			{
				if (value == null)
				{
					return null;
				}
				array2 = cachedIndices[model];
				array3 = cachedWeights[model];
			}
			return new LimbRig(shared, value, array2, array3);
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung limbs of " + model + ": " + ex.Message);
			return null;
		}
	}

	private LimbRig(Mesh shared, Vector3[] piv, int[][] idx, float[][] wts)
	{
		mesh = UnityEngine.Object.Instantiate(shared);
		mesh.name = shared.name + " (limbs)";
		mesh.MarkDynamic();
		bindVertices = shared.vertices;
		bindNormals = shared.normals;
		vertices = new Vector3[bindVertices.Length];
		normals = new Vector3[bindNormals.Length];
		Array.Copy(piv, pivots, 5);
		for (int i = 0; i < 5; i++)
		{
			indices[i] = idx[i];
			weights[i] = wts[i];
		}
	}

	internal void Pose(float legL, float legR, float armL, float armR, float blade)
	{
		float[] array = new float[5] { legL, legR, armL, armR, blade };
		if (posed)
		{
			bool flag = true;
			for (int i = 0; i < 5; i++)
			{
				if (Mathf.Abs(array[i] - last[i]) > 0.5f)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return;
			}
		}
		posed = true;
		Array.Copy(array, last, 5);
		Array.Copy(bindVertices, vertices, vertices.Length);
		Array.Copy(bindNormals, normals, normals.Length);
		int[] order = Order;
		foreach (int num in order)
		{
			if (!(Mathf.Abs(array[num]) < 0.05f))
			{
				float f = (0f - array[num]) * (MathF.PI / 180f);
				float num2 = Mathf.Cos(f);
				float num3 = Mathf.Sin(f);
				Vector3 vector = pivots[num];
				int[] array2 = indices[num];
				float[] array3 = weights[num];
				for (int k = 0; k < array2.Length; k++)
				{
					int num4 = array2[k];
					Vector3 vector2 = vertices[num4];
					float num5 = vector2.y - vector.y;
					float num6 = vector2.z - vector.z;
					float num7 = num5 * num2 - num6 * num3 + vector.y;
					float num8 = num5 * num3 + num6 * num2 + vector.z;
					float num9 = array3[k];
					vertices[num4].y += num9 * (num7 - vector2.y);
					vertices[num4].z += num9 * (num8 - vector2.z);
					Vector3 vector3 = normals[num4];
					float num10 = vector3.y * num2 - vector3.z * num3;
					float num11 = vector3.y * num3 + vector3.z * num2;
					normals[num4].y += num9 * (num10 - vector3.y);
					normals[num4].z += num9 * (num11 - vector3.z);
				}
			}
		}
		mesh.vertices = vertices;
		for (int l = 0; l < normals.Length; l++)
		{
			normals[l].Normalize();
		}
		mesh.normals = normals;
		mesh.RecalculateBounds();
	}

	internal void Destroy()
	{
		if (mesh != null)
		{
			UnityEngine.Object.Destroy(mesh);
		}
	}
}
