using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Roots;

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

	private static Mesh crankShaft;

	private static Mesh crankGrip;

	private static Mesh crankBand;

	private static Mesh crankCap;

	private static Mesh soilMesh;

	private static Material soilMaterial;

	private static byte[] Resource(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RNR.GardenGeometry." + name);
		if (stream == null)
		{
			throw new Exception("Missing garden resource: " + name);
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
		if (Models.TryGetValue(name, out var value))
		{
			return value;
		}
		using GZipStream input = new GZipStream(new MemoryStream(Resource(name + ".mesh.gz")), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "RNR2")
		{
			throw new Exception("Unsupported garden mesh format: " + name);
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
		bool flag = name == "P0";
		int num3 = num;
		if (flag)
		{
			Array.Resize(ref array, num * 2);
			Array.Resize(ref array2, num * 2);
			Array.Resize(ref array3, num * 2);
			Array.Resize(ref array4, num * 2);
			for (int l = 0; l < num; l++)
			{
				array[num + l] = array[l];
				array2[num + l] = -array2[l];
				array3[num + l] = array3[l];
				array4[num + l] = Color.white;
			}
			num *= 2;
		}
		Mesh mesh = new Mesh
		{
			name = "RNR garden " + name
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
		for (int m = 0; m < num2; m++)
		{
			array5[m] = Encoding.UTF8.GetString(binaryReader.ReadBytes(binaryReader.ReadInt32()));
			int[] array6 = new int[binaryReader.ReadInt32()];
			for (int n = 0; n < array6.Length; n++)
			{
				array6[n] = binaryReader.ReadInt32();
			}
			if (flag)
			{
				int num4 = array6.Length;
				Array.Resize(ref array6, num4 * 2);
				for (int num5 = 0; num5 + 2 < num4; num5 += 3)
				{
					array6[num4 + num5] = array6[num5] + num3;
					array6[num4 + num5 + 1] = array6[num5 + 2] + num3;
					array6[num4 + num5 + 2] = array6[num5 + 1] + num3;
				}
			}
			mesh.SetTriangles(array6, m);
		}
		if (name == "P1" && num2 > 1)
		{
			mesh.SetTriangles(new int[0], 1);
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
		if (Textures.TryGetValue(name, out var value))
		{
			return value;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
		{
			name = "RNR " + name
		};
		if (!texture2D.LoadImage(Resource("tex_" + name + ".png")))
		{
			throw new Exception("Garden texture failed to load: " + name);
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
		if (Materials.TryGetValue(key, out var value))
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
			material = Retexture(Vanilla("wood_pole", "woodpole"), "RNR garden wood", null, keepNormal: true);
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
		case "g:glow":
			material = new Material(Shader.Find("Sprites/Default"))
			{
				name = "RNR garden glow",
				color = new Color(1f, 0.2f, 0.05f, 0.85f)
			};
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
				material = Retexture(Vanilla("stone_wall_2x1", "stone_mat"), "RNR garden " + text, Texture(text), keepNormal: false);
			}
			else if (key.StartsWith("a:") || key.StartsWith("v:"))
			{
				material = Retexture(Vanilla("BlueberryBush", "Bush01"), "RNR garden " + text, Texture(text), keepNormal: false);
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
					throw new Exception("Unknown garden material key: " + key);
				}
				material = Retexture(Vanilla("stone_wall_2x1", "stone_mat"), "RNR garden " + text, Texture(text + "_color"), keepNormal: false);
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

	private static Mesh Lathe(float[] y, float[] r, bool capBottom, bool capTop, float vScale = 2f)
	{
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<int> list3 = new List<int>();
		for (int i = 0; i < y.Length; i++)
		{
			for (int j = 0; j <= 20; j++)
			{
				float f = (float)j / 20f * MathF.PI * 2f;
				list.Add(new Vector3(Mathf.Cos(f) * r[i], y[i], Mathf.Sin(f) * r[i]));
				list2.Add(new Vector2((float)j / 20f, y[i] * vScale));
			}
		}
		for (int k = 0; k < y.Length - 1; k++)
		{
			for (int l = 0; l < 20; l++)
			{
				int num = k * 21 + l;
				int num2 = num + 20 + 1;
				list3.Add(num);
				list3.Add(num2);
				list3.Add(num + 1);
				list3.Add(num + 1);
				list3.Add(num2);
				list3.Add(num2 + 1);
			}
		}
		if (capTop)
		{
			int count = list.Count;
			int num3 = (y.Length - 1) * 21;
			list.Add(new Vector3(0f, y[^1], 0f));
			list2.Add(new Vector2(0.5f, 0.5f));
			for (int m = 0; m < 20; m++)
			{
				list3.Add(count);
				list3.Add(num3 + m + 1);
				list3.Add(num3 + m);
			}
		}
		if (capBottom)
		{
			int count2 = list.Count;
			list.Add(new Vector3(0f, y[0], 0f));
			list2.Add(new Vector2(0.5f, 0.5f));
			for (int n = 0; n < 20; n++)
			{
				list3.Add(count2);
				list3.Add(n);
				list3.Add(n + 1);
			}
		}
		Mesh mesh = new Mesh();
		mesh.name = "RNR lathe";
		mesh.SetVertices(list);
		mesh.SetUVs(0, list2);
		mesh.SetTriangles(list3, 0);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	internal static void CrankModel(GameObject parent, float scale)
	{
		if (crankShaft == null)
		{
			crankShaft = Lathe(new float[2] { -0.3f, 0.3f }, new float[2] { 0.032f, 0.032f }, capBottom: true, capTop: true);
			crankGrip = Lathe(new float[8] { -0.5f, -0.492f, -0.47f, -0.43f, -0.39f, -0.35f, -0.32f, -0.295f }, new float[8] { 0f, 0.03f, 0.046f, 0.055f, 0.052f, 0.056f, 0.05f, 0.036f }, capBottom: true, capTop: false, 3f);
			crankBand = Lathe(new float[4] { -0.016f, -0.008f, 0.008f, 0.016f }, new float[4] { 0.046f, 0.062f, 0.062f, 0.046f }, capBottom: false, capTop: false);
			crankCap = Lathe(new float[4] { -0.014f, -0.004f, 0.01f, 0.02f }, new float[4] { 0.05f, 0.058f, 0.044f, 0f }, capBottom: true, capTop: false);
		}
		GameObject gameObject = new GameObject("crank");
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject.transform.localScale = Vector3.one * scale;
		GameObject axis = new GameObject("axis");
		axis.transform.SetParent(gameObject.transform, worldPositionStays: false);
		axis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
		axis.transform.localPosition = new Vector3(0f, 0.06f, 0f);
		Mesh(crankShaft, "wood", Vector3.zero);
		Mesh(crankGrip, "dark", Vector3.zero);
		Mesh(crankGrip, "dark", Vector3.zero, 180f);
		float[] array = new float[2] { -1f, 1f };
		foreach (float num in array)
		{
			Mesh(crankBand, "iron", new Vector3(0f, num * 0.295f, 0f));
			Mesh(crankCap, "iron", new Vector3(0f, num * 0.486f, 0f), (num < 0f) ? 0f : 180f);
		}
		Box("wood", Vector3.zero, new Vector3(0.17f, 0.22f, 0.17f));
		Box("iron", new Vector3(0f, 0.075f, 0f), new Vector3(0.19f, 0.03f, 0.19f));
		Box("iron", new Vector3(0f, -0.075f, 0f), new Vector3(0.19f, 0.03f, 0.19f));
		array = new float[2] { -1f, 1f };
		foreach (float num2 in array)
		{
			float[] array2 = new float[2] { -1f, 1f };
			foreach (float num3 in array2)
			{
				GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				UnityEngine.Object.DestroyImmediate(gameObject2.GetComponent<Collider>());
				gameObject2.transform.SetParent(axis.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = new Vector3(0.09f * num2, 0.075f * num3, 0f);
				gameObject2.transform.localScale = Vector3.one * 0.028f;
				gameObject2.GetComponent<Renderer>().sharedMaterial = Material("iron");
			}
		}
		GameObject Box(string key, Vector3 at, Vector3 size)
		{
			GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.DestroyImmediate(gameObject3.GetComponent<Collider>());
			gameObject3.transform.SetParent(axis.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = at;
			gameObject3.transform.localScale = size;
			gameObject3.GetComponent<Renderer>().sharedMaterial = Material(key);
			return gameObject3;
		}
		GameObject Mesh(Mesh mesh, string key, Vector3 at, float flip = 0f)
		{
			GameObject gameObject3 = new GameObject("part");
			gameObject3.transform.SetParent(axis.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = at;
			gameObject3.transform.localRotation = Quaternion.Euler(flip, 0f, 0f);
			gameObject3.AddComponent<MeshFilter>().sharedMesh = mesh;
			gameObject3.AddComponent<MeshRenderer>().sharedMaterial = Material(key);
			return gameObject3;
		}
	}

	internal static void Soil(GameObject parent)
	{
		if (soilMesh == null)
		{
			float num = 0.93f;
			float num2 = 0.41f;
			List<Vector3> list = new List<Vector3>();
			List<Vector2> list2 = new List<Vector2>();
			List<int> list3 = new List<int>();
			for (int i = 0; i <= 18; i++)
			{
				for (int j = 0; j <= 44; j++)
				{
					float num3 = (float)j / 44f;
					float num4 = (float)i / 18f;
					float num5 = Mathf.Lerp(0f - num, num, num3);
					float num6 = Mathf.Lerp(0f - num2, num2, num4);
					float num7 = Mathf.Clamp01(Mathf.Min(num3, 1f - num3, num4, 1f - num4) * 7f);
					float y = 0.335f + num7 * (0.035f + 0.05f * Mathf.PerlinNoise(num5 * 3.1f + 7f, num6 * 3.1f) + 0.03f * Mathf.PerlinNoise(num5 * 10f, num6 * 10f + 3f) + 0.035f * (1f - Mathf.Pow(num6 / num2, 2f)));
					list.Add(new Vector3(num5, y, num6));
					list2.Add(new Vector2(num5 * 1.4f, num6 * 1.4f));
				}
			}
			for (int k = 0; k < 18; k++)
			{
				for (int l = 0; l < 44; l++)
				{
					int num8 = k * 45 + l;
					int item = num8 + 1;
					int num9 = num8 + 44 + 1;
					int item2 = num9 + 1;
					list3.Add(num8);
					list3.Add(num9);
					list3.Add(item);
					list3.Add(item);
					list3.Add(num9);
					list3.Add(item2);
				}
			}
			soilMesh = new Mesh
			{
				name = "RNR planter soil"
			};
			soilMesh.SetVertices(list);
			soilMesh.SetUVs(0, list2);
			soilMesh.SetTriangles(list3, 0);
			soilMesh.RecalculateNormals();
			soilMesh.RecalculateBounds();
		}
		if (soilMaterial == null)
		{
			soilMaterial = new Material(Material("c:dirt"))
			{
				name = "RNR planter soil"
			};
			string[] array = new string[2] { "_Color", "_BaseColor" };
			foreach (string name in array)
			{
				if (soilMaterial.HasProperty(name))
				{
					soilMaterial.SetColor(name, new Color(0.72f, 0.6f, 0.52f));
				}
			}
		}
		GameObject gameObject = new GameObject("soil");
		gameObject.layer = parent.layer;
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = soilMesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = soilMaterial;
	}

	internal static GameObject[] Piece(GameObject parent, int i)
	{
		Attach(parent, "P" + i);
		if (i == 1)
		{
			Soil(parent);
		}
		if (i != 1 && i != 3)
		{
			return new GameObject[2];
		}
		GameObject gameObject = Attach(parent, "P" + i + "_trim");
		GameObject gameObject2 = Attach(parent, "P" + i + "_grown");
		gameObject.SetActive(value: false);
		return new GameObject[2] { gameObject, gameObject2 };
	}

	internal static void Item(GameObject parent, int i)
	{
		Attach(parent, "I" + i);
	}

	internal static GameObject Extra(GameObject parent, string name, bool active = false)
	{
		GameObject gameObject = Attach(parent, name);
		gameObject.SetActive(active);
		return gameObject;
	}
}
