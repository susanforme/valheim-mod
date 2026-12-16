using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal static class GardenVisual
{
	private sealed class Model
	{
		public Mesh Mesh;

		public string[] Keys;
	}

	private static readonly Dictionary<string, Model> Models = new Dictionary<string, Model>();

	private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

	private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

	private static byte[] Resource(string name)
	{
		using Stream stream = Packed.Open(Assembly.GetExecutingAssembly(), "IT.QuestGeometry." + name);
		if (stream == null)
		{
			throw new Exception("Missing quest resource: " + name);
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	internal static Mesh MeshOf(string name)
	{
		return Load(name).Mesh;
	}

	private static Model Load(string name)
	{
		if (Models.TryGetValue(name, out Model value))
		{
			return value;
		}
		using GZipStream input = new GZipStream(new MemoryStream(Resource(name + ".mesh.gz")), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RNR2")
		{
			throw new Exception("Unsupported mesh format: " + name);
		}
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		Vector3[] array = new Vector3[num];
		Vector3[] array2 = new Vector3[num];
		Vector2[] array3 = new Vector2[num];
		Color[] array4 = new Color[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int j = 0; j < num; j++)
		{
			array2[j] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
		}
		for (int k = 0; k < num; k++)
		{
			array3[k] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
			array4[k] = Color.white;
		}
		Mesh mesh = new Mesh
		{
			name = "IT quest " + name
		};
		if (num > 65000)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.vertices = array;
		mesh.normals = array2;
		mesh.uv = array3;
		mesh.colors = array4;
		mesh.subMeshCount = num2;
		string[] array5 = new string[num2];
		for (int l = 0; l < num2; l++)
		{
			array5[l] = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadInt32()));
			int[] array6 = new int[binaryReader.ReadInt32()];
			for (int m = 0; m < array6.Length; m++)
			{
				array6[m] = binaryReader.ReadInt32();
			}
			mesh.SetTriangles(array6, l);
		}
		mesh.RecalculateBounds();
		if (num > 0)
		{
			mesh.RecalculateTangents();
		}
		Model model = new Model
		{
			Mesh = mesh,
			Keys = array5
		};
		Models.Add(name, model);
		return model;
	}

	private static Material Vanilla(string prefab, string material)
	{
		GameObject prefab2 = PrefabManager.Instance.GetPrefab(prefab);
		if (!prefab2)
		{
			throw new Exception("Vanilla prefab missing: " + prefab);
		}
		Renderer[] componentsInChildren = prefab2.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material2 in sharedMaterials)
			{
				if ((bool)material2 && material2.name.Replace(" (Instance)", "") == material)
				{
					return material2;
				}
			}
		}
		throw new Exception("Vanilla material missing: " + prefab + "/" + material);
	}

	private static Texture2D Texture(string name, bool linear = false, bool smooth = false)
	{
		if (Textures.TryGetValue(name, out Texture2D value))
		{
			return value;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
		{
			name = "IT " + name
		};
		if (!texture2D.LoadImage(Resource("tex_" + name + ".png")))
		{
			throw new Exception("Quest texture failed to load: " + name);
		}
		texture2D.filterMode = (smooth ? FilterMode.Bilinear : FilterMode.Point);
		texture2D.wrapMode = (smooth ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
		texture2D.anisoLevel = ((!smooth) ? 1 : 4);
		Textures.Add(name, texture2D);
		return texture2D;
	}

	private static Material Retexture(Material template, string name, Texture texture, bool keepNormal)
	{
		Material material = new Material(template)
		{
			name = name
		};
		if ((bool)texture)
		{
			material.SetTexture("_MainTex", texture);
		}
		material.SetTextureScale("_MainTex", Vector2.one);
		material.SetTextureOffset("_MainTex", Vector2.zero);
		string[] array;
		if (!keepNormal)
		{
			array = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
			foreach (string name2 in array)
			{
				if (material.HasProperty(name2))
				{
					material.SetTexture(name2, null);
				}
			}
			array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
			foreach (string keyword in array)
			{
				material.DisableKeyword(keyword);
			}
		}
		array = new string[2] { "_Color", "_BaseColor" };
		foreach (string name3 in array)
		{
			if (material.HasProperty(name3))
			{
				material.SetColor(name3, Color.white);
			}
		}
		return material;
	}

	private static Material Material(string key)
	{
		if (Materials.TryGetValue(key, out Material value))
		{
			return value;
		}
		Material material;
		switch (key)
		{
		case "stone":
			material = Vanilla("stone_wall_2x1", "stone_mat");
			break;
		case "wood":
			material = Retexture(Vanilla("wood_pole", "woodpole"), "IT quest wood", null, keepNormal: true);
			break;
		case "straw":
			material = Vanilla("wood_roof", "straw_roof");
			break;
		case "straw_a":
			material = Vanilla("wood_roof", "straw_roof_alpha");
			break;
		case "dark":
			material = Vanilla("darkwood_beam", "DarkWood_mat");
			break;
		case "log":
			material = Vanilla("wood_pole_log", "logwall");
			break;
		case "iron":
			material = Vanilla("IronNails", "ironnails");
			break;
		default:
		{
			string text = key.Substring(2);
			if (key.StartsWith("c:"))
			{
				material = Retexture(Vanilla("stone_wall_2x1", "stone_mat"), "IT quest " + text, Texture(text), keepNormal: false);
			}
			else if (key.StartsWith("a:") || key.StartsWith("v:"))
			{
				material = Retexture(Vanilla("BlueberryBush", "Bush01"), "IT quest " + text, Texture(text), keepNormal: false);
				string[] array = new string[2] { "_SwayDistance", "_RippleDistance" };
				foreach (string name in array)
				{
					if (material.HasProperty(name))
					{
						material.SetFloat(name, 0f);
					}
				}
				if (material.HasProperty("_Cutoff"))
				{
					material.SetFloat("_Cutoff", 0.5f);
				}
			}
			else
			{
				if (!key.StartsWith("b:"))
				{
					throw new Exception("Unknown quest material key: " + key);
				}
				material = Retexture(Vanilla("stone_wall_2x1", "stone_mat"), "IT quest " + text, Texture(text + "_color"), keepNormal: false);
			}
			break;
		}
		}
		Materials.Add(key, material);
		return material;
	}

	internal static GameObject PlaceModel(GameObject parent, string name, float scale, Vector3 euler, Vector3 at)
	{
		GameObject gameObject = Attach(parent, name);
		gameObject.transform.localScale = Vector3.one * scale;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localPosition = at;
		return gameObject;
	}

	private static GameObject Attach(GameObject parent, string name)
	{
		Model model = Load(name);
		GameObject gameObject = new GameObject(name);
		gameObject.layer = parent.layer;
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		if (model.Keys.Length == 0)
		{
			return gameObject;
		}
		gameObject.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
		Material[] array = new Material[model.Keys.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Material(model.Keys[i]);
		}
		gameObject.AddComponent<MeshRenderer>().sharedMaterials = array;
		return gameObject;
	}
}
