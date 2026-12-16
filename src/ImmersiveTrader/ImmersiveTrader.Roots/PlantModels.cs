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

internal static class PlantModels
{
	private static readonly Dictionary<int, Mesh> Meshes = new Dictionary<int, Mesh>();

	private static Material material;

	private static bool loggedFallback;

	private static readonly Dictionary<int, Material> InWind = new Dictionary<int, Material>();

	internal static byte[] Resource(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RNR.Plants." + name);
		if (stream == null)
		{
			throw new Exception("Missing plant resource " + name);
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private static Mesh Model(int index)
	{
		if (Meshes.TryGetValue(index, out var value))
		{
			return value;
		}
		using GZipStream input = new GZipStream(new MemoryStream(Resource(((index >= 100) ? "F" : "P") + (index % 100).ToString("00") + ".mesh.gz")), CompressionMode.Decompress);
		using BinaryReader binaryReader = new BinaryReader(input);
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		Vector3[] array = new Vector3[num];
		Vector3[] array2 = new Vector3[num];
		Vector2[] array3 = new Vector2[num];
		int[] array4 = new int[num2];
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
			array3[k] = new Vector2(binaryReader.ReadSingle(), 1f - binaryReader.ReadSingle());
		}
		for (int l = 0; l < num2; l++)
		{
			array4[l] = binaryReader.ReadInt32();
		}
		Color[] array5 = new Color[num];
		for (int m = 0; m < num; m++)
		{
			array5[m] = Color.white;
		}
		Mesh mesh = new Mesh
		{
			name = "RNR plant model " + index,
			indexFormat = IndexFormat.UInt32
		};
		mesh.vertices = array;
		mesh.normals = array2;
		mesh.colors = array5;
		mesh.uv = array3;
		mesh.triangles = array4;
		mesh.RecalculateBounds();
		Meshes[index] = mesh;
		return mesh;
	}

	internal static GameObject Visual(GameObject parent, int index, float height, bool unhealthy = false, float depth = 1f)
	{
		if (!PlantModels.material)
		{
			PlantModels.material = CreateMaterial(parent);
		}
		GameObject gameObject = new GameObject("RNR Visual " + index);
		gameObject.layer = parent.layer;
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		if (!PlantModels.material)
		{
			return gameObject;
		}
		Mesh mesh = Model(index);
		Mesh mesh2 = null;
		string text = "F" + index.ToString("00") + ".mesh.gz";
		if (Assembly.GetExecutingAssembly().GetManifestResourceInfo("RNR.Plants." + text) != null)
		{
			mesh2 = Model(100 + index);
		}
		Vector3 size = mesh.bounds.size;
		float num = ((height > 0f) ? (height / Math.Max(0.001f, Math.Max(size.x, Math.Max(size.y, size.z)))) : 1f);
		gameObject.transform.localScale = new Vector3(num, num, num);
		Material material = ((index % 4 == 3) ? PlantModels.material : Swaying(index, Mathf.Max(mesh.bounds.max.y, mesh2 ? mesh2.bounds.max.y : 0f)));
		if (unhealthy)
		{
			material = new Material(material);
			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", new Color(0.5f, 0.35f, 0.2f));
			}
		}
		Attach(gameObject, mesh, material, "Foliage");
		if ((bool)mesh2)
		{
			Attach(gameObject, mesh2, material, "Flowers");
		}
		return gameObject;
	}

	private static Material Swaying(int index, float top)
	{
		if (InWind.TryGetValue(index, out var value) && (bool)value)
		{
			return value;
		}
		Material material = new Material(PlantModels.material)
		{
			name = "RNR plants " + index
		};
		if (material.HasProperty("_SwayDistance"))
		{
			material.SetFloat("_SwayDistance", (index % 4 == 2) ? 1.5f : 0.5f);
		}
		if (material.HasProperty("_SwaySpeed"))
		{
			material.SetFloat("_SwaySpeed", 30f);
		}
		if (material.HasProperty("_Height"))
		{
			material.SetFloat("_Height", Mathf.Max(0.1f, top));
		}
		InWind[index] = material;
		return material;
	}

	private static void Attach(GameObject root, Mesh mesh, Material selected, string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = root.layer;
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = selected;
	}

	private static Material CreateMaterial(GameObject parent)
	{
		Material material = null;
		string name = null;
		StringBuilder stringBuilder = new StringBuilder();
		string[] array = new string[4] { "Pickable_Carrot", "sapling_carrot", "BlueberryBush", "wood_floor" };
		foreach (string text in array)
		{
			if ((bool)material)
			{
				break;
			}
			GameObject prefab = PrefabManager.Instance.GetPrefab(text);
			if (!prefab)
			{
				stringBuilder.Append(text).Append(": no prefab; ");
				continue;
			}
			stringBuilder.Append(text).Append(": ");
			Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Material[] sharedMaterials = componentsInChildren[j].sharedMaterials;
				foreach (Material material2 in sharedMaterials)
				{
					if (!material2 || !material2.shader)
					{
						stringBuilder.Append(material2 ? "material without shader " : "empty slot ");
						continue;
					}
					stringBuilder.Append(material2.shader.name).Append(' ');
					if (text != "wood_floor" && material2.shader.name != "Custom/Vegetation")
					{
						continue;
					}
					string[] array2 = new string[3] { "_MainTex", "_BaseMap", "_BaseColorMap" };
					foreach (string text2 in array2)
					{
						if (material2.HasProperty(text2))
						{
							material = material2;
							name = text2;
							break;
						}
					}
					if ((bool)material)
					{
						break;
					}
				}
				if ((bool)material)
				{
					break;
				}
			}
		}
		if (!material)
		{
			if (!loggedFallback)
			{
				loggedFallback = true;
				RootsModule.Log("No vanilla crop material found (" + stringBuilder.ToString().Trim() + "): plain material used for the plants.");
			}
			Shader shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Hidden/InternalErrorShader");
			if (!shader)
			{
				return null;
			}
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			if (!texture2D.LoadImage(Resource("atlas.png")))
			{
				throw new Exception("Plant atlas failed");
			}
			texture2D.filterMode = FilterMode.Point;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			Material material3 = new Material(shader)
			{
				name = "RNR plants (plain)"
			};
			if (material3.HasProperty("_MainTex"))
			{
				material3.SetTexture("_MainTex", texture2D);
			}
			return material3;
		}
		Texture2D texture2D2 = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		if (!texture2D2.LoadImage(Resource("atlas.png")))
		{
			throw new Exception("Plant atlas failed");
		}
		texture2D2.filterMode = FilterMode.Point;
		texture2D2.wrapMode = TextureWrapMode.Clamp;
		Material material4 = new Material(material)
		{
			name = "RNR plants"
		};
		material4.SetTexture(name, texture2D2);
		material4.SetTextureScale(name, Vector2.one);
		material4.SetTextureOffset(name, Vector2.zero);
		array = new string[2] { "_Color", "_BaseColor" };
		foreach (string name2 in array)
		{
			if (material4.HasProperty(name2))
			{
				material4.SetColor(name2, Color.white);
			}
		}
		array = new string[6] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap", "_SkinBumpMap", "_MossTex" };
		foreach (string name3 in array)
		{
			if (material4.HasProperty(name3))
			{
				material4.SetTexture(name3, null);
			}
		}
		if (material4.HasProperty("_EmissionColor"))
		{
			material4.SetColor("_EmissionColor", Color.black);
		}
		array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array)
		{
			material4.DisableKeyword(keyword);
		}
		array = new string[4] { "_Metallic", "_Glossiness", "_Smoothness", "_BumpScale" };
		foreach (string name4 in array)
		{
			if (material4.HasProperty(name4))
			{
				material4.SetFloat(name4, 0f);
			}
		}
		array = new string[3] { "_SwayDistance", "_RippleDistance", "_Cull" };
		foreach (string name5 in array)
		{
			if (material4.HasProperty(name5))
			{
				material4.SetFloat(name5, 0f);
			}
		}
		if (material4.HasProperty("_Cutoff"))
		{
			material4.SetFloat("_Cutoff", 0.5f);
		}
		if (material4.HasProperty("_TwoSidedNormals"))
		{
			material4.SetFloat("_TwoSidedNormals", 1f);
		}
		return material4;
	}

	internal static Sprite Icon(int index, Sprite original)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		texture2D.LoadImage(Resource("P" + index.ToString("00") + ".png"));
		Sprite sprite = IconSizing.Fit(texture2D, original, 0.94f);
		if (sprite.texture != texture2D)
		{
			UnityEngine.Object.Destroy(texture2D);
		}
		return sprite;
	}

	internal static void HideOriginal(GameObject obj)
	{
		LODGroup[] componentsInChildren = obj.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Renderer[] componentsInChildren2 = obj.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
	}
}
