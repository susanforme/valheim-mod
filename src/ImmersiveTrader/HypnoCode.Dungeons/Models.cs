using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class Models
{
	private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

	private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

	private static Dictionary<string, float[]> info;

	internal static Material Template;

	private static readonly Dictionary<string, Texture2D> smooth = new Dictionary<string, Texture2D>();

	private static byte[] Resource(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets." + name);
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	internal static float[] Info(string name)
	{
		if (info == null)
		{
			info = new Dictionary<string, float[]>();
			byte[] array = Resource("models.txt");
			if (array != null)
			{
				string[] array2 = Encoding.UTF8.GetString(array).Split('\n');
				for (int i = 0; i < array2.Length; i++)
				{
					string[] array3 = array2[i].Trim().Split(' ');
					if (array3.Length >= 7)
					{
						float[] array4 = new float[6];
						for (int j = 0; j < 6; j++)
						{
							float.TryParse(array3[1 + j], NumberStyles.Float, CultureInfo.InvariantCulture, out array4[j]);
						}
						info[array3[0]] = array4;
					}
				}
			}
		}
		if (!info.TryGetValue(name, out var value))
		{
			return new float[6];
		}
		return value;
	}

	internal static byte[] Raw(string name)
	{
		return Resource(name);
	}

	internal static Mesh Mesh(string name)
	{
		if (meshes.TryGetValue(name, out var value))
		{
			return value;
		}
		byte[] array = Resource(name + ".mesh.gz");
		if (array == null)
		{
			Host.Log.LogWarning("IT dung model missing: " + name);
			meshes[name] = null;
			return null;
		}
		using GZipStream input = new GZipStream(new MemoryStream(array), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RNR2")
		{
			throw new Exception("Unsupported mesh format: " + name);
		}
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		Vector3[] array2 = new Vector3[num];
		Vector3[] array3 = new Vector3[num];
		Vector2[] array4 = new Vector2[num];
		for (int i = 0; i < num; i++)
		{
			array2[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int j = 0; j < num; j++)
		{
			array3[j] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int k = 0; k < num; k++)
		{
			array4[k] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		Mesh mesh = new Mesh
		{
			name = "IT dung " + name
		};
		if (num > 65000)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.vertices = array2;
		mesh.normals = array3;
		mesh.uv = array4;
		mesh.subMeshCount = num2;
		for (int l = 0; l < num2; l++)
		{
			binaryReader.ReadBytes(binaryReader.ReadInt32());
			int[] array5 = new int[binaryReader.ReadInt32()];
			for (int m = 0; m < array5.Length; m++)
			{
				array5[m] = binaryReader.ReadInt32();
			}
			mesh.SetTriangles(array5, l);
		}
		mesh.RecalculateBounds();
		meshes[name] = mesh;
		return mesh;
	}

	internal static Material Material(string texture)
	{
		if (materials.TryGetValue(texture, out var value))
		{
			return value;
		}
		byte[] array = Resource("tex_" + texture + "_color.png");
		Material material = ((Template != null) ? Template : Scenery.Stone());
		if (array == null || material == null)
		{
			Host.Log.LogWarning("IT dung texture/material missing: " + texture);
			materials[texture] = material;
			return material;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT dung " + texture
		};
		texture2D.LoadImage(array);
		texture2D.filterMode = FilterMode.Point;
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.anisoLevel = 1;
		Material material2 = new Material(material)
		{
			name = "IT dung " + texture
		};
		material2.SetTexture("_MainTex", texture2D);
		material2.SetTextureScale("_MainTex", Vector2.one);
		material2.SetTextureOffset("_MainTex", Vector2.zero);
		string[] array2 = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name in array2)
		{
			if (material2.HasProperty(name))
			{
				material2.SetTexture(name, null);
			}
		}
		array2 = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array2)
		{
			material2.DisableKeyword(keyword);
		}
		array2 = new string[2] { "_Color", "_BaseColor" };
		foreach (string name2 in array2)
		{
			if (material2.HasProperty(name2))
			{
				material2.SetColor(name2, Color.white);
			}
		}
		materials[texture] = material2;
		return material2;
	}

	internal static Texture2D SmoothTexture(string texture)
	{
		if (smooth.TryGetValue(texture, out var value) && value != null)
		{
			return value;
		}
		byte[] array = Resource("tex_" + texture + "_color.png");
		if (array == null)
		{
			Host.Log.LogWarning("IT dung texture missing: " + texture);
			return null;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT dung " + texture
		};
		texture2D.LoadImage(array);
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.anisoLevel = 2;
		smooth[texture] = texture2D;
		return texture2D;
	}

	internal static GameObject Make(string mesh, string texture, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, string colliderLayer = null)
	{
		Mesh mesh2 = Mesh(mesh);
		GameObject gameObject = new GameObject(mesh);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.transform.localRotation = localRotation;
		gameObject.transform.localScale = localScale;
		if (mesh2 == null)
		{
			return gameObject;
		}
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = Material(texture);
		if (colliderLayer != null)
		{
			int num = LayerMask.NameToLayer(colliderLayer);
			if (num >= 0)
			{
				gameObject.layer = num;
			}
			gameObject.AddComponent<MeshCollider>().sharedMesh = mesh2;
		}
		return gameObject;
	}
}
