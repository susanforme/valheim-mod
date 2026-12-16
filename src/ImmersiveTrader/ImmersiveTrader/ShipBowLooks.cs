using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader;

internal sealed class ShipBowLooks : MonoBehaviour
{
	private static readonly Dictionary<string, (Texture2D Texture, int Users)> SharedTextures = new Dictionary<string, (Texture2D, int)>();

	private readonly List<Mesh> _meshes = new List<Mesh>();

	private readonly List<(MeshFilter Filter, Mesh Original, Mesh Replacement)> _cutMeshes = new List<(MeshFilter, Mesh, Mesh)>();

	private readonly List<string> _textureKeys = new List<string>();

	private Material? _metal;

	internal static void Build(Ship ship, Transform parent, int level, Material? hullMaterial)
	{
		if (level >= 1 && level <= 3)
		{
			bool longboat = Utils.GetPrefabName(ship.gameObject) == "VikingShip";
			Transform transform = ship.transform.Find("ship");
			if (!(transform == null))
			{
				GameObject gameObject = new GameObject("IT_Bow_" + level);
				gameObject.transform.SetParent(parent, worldPositionStays: false);
				gameObject.transform.localPosition = transform.localPosition;
				gameObject.transform.localRotation = transform.localRotation;
				gameObject.transform.localScale = transform.localScale;
				gameObject.AddComponent<ShipBowLooks>().Assemble(transform, longboat, level, hullMaterial);
			}
		}
	}

	private void Assemble(Transform hullSpace, bool longboat, int level, Material? hullMaterial)
	{
		string text = (longboat ? "longboat" : "karve");
		string text2 = level switch
		{
			2 => "silver",
			1 => "bronze",
			_ => "blackmetal",
		};
		string text3 = "ImmersiveTrader.ShipBows." + text + "-" + text2;
		string text4 = "ImmersiveTrader.ShipBows." + text2;
		using Stream stream = typeof(ShipBowLooks).Assembly.GetManifestResourceStream(text3 + ".mesh");
		Shader shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Texture");
		if (stream == null || (hullMaterial == null && shader == null))
		{
			Plugin.Log.LogWarning("Bow art unavailable for " + text + "/" + text2 + ": missing resource or shader.");
			return;
		}
		using MemoryStream memoryStream = new MemoryStream();
		using (GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true))
		{
			gZipStream.CopyTo(memoryStream);
		}
		memoryStream.Position = 0L;
		using BinaryReader binaryReader = new BinaryReader(memoryStream);
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		bool flag = memoryStream.Length == 8 + (long)num * 32L + (long)num2 * 2L;
		if (num <= 0 || num > 65000 || num2 <= 0 || num2 % 3 != 0 || (!flag && memoryStream.Length != 8 + (long)num * 20L + (long)num2 * 2L))
		{
			return;
		}
		Vector3[] array = new Vector3[num];
		Vector2[] array2 = new Vector2[num];
		Vector3[] array3 = (flag ? new Vector3[num] : null);
		for (int i = 0; i < num; i++)
		{
			array[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			array2[i] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
			if (array3 != null)
			{
				array3[i] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
			}
		}
		int[] array4 = new int[num2];
		for (int j = 0; j < num2; j++)
		{
			array4[j] = binaryReader.ReadUInt16();
			if (array4[j] >= num)
			{
				return;
			}
		}
		Texture2D texture2D = LoadTexture(text4 + ".color.png", linear: false) ?? LoadTexture(text3 + ".png", linear: false);
		if (texture2D == null)
		{
			Plugin.Log.LogWarning("Bow art unavailable for " + text + "/" + text2 + ": missing color map.");
			return;
		}
		if (!ReplaceStockHead(hullSpace, longboat, longboat ? 3.565f : 2.07f))
		{
			Plugin.Log.LogWarning("Bow art skipped for " + text + "/" + text2 + ": stock figurehead mesh unavailable.");
			return;
		}
		_metal = ((hullMaterial == null) ? new Material(shader) : new Material(hullMaterial));
		_metal.mainTexture = texture2D;
		_metal.mainTextureScale = Vector2.one;
		_metal.mainTextureOffset = Vector2.zero;
		if (_metal.HasProperty("_Color"))
		{
			_metal.color = Color.white;
		}
		bool flag2 = BindMap(text4 + ".normal.png", "_BumpMap", "_NORMALMAP");
		bool flag3 = BindMap(text4 + ".metallic.png", "_MetallicGlossMap", "_METALLICGLOSSMAP");
		if (flag2 && _metal.HasProperty("_BumpScale"))
		{
			_metal.SetFloat("_BumpScale", 1f);
		}
		if (flag3)
		{
			if (_metal.HasProperty("_SmoothnessTextureChannel"))
			{
				_metal.SetFloat("_SmoothnessTextureChannel", 0f);
			}
			_metal.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
		}
		_metal.renderQueue = 2000;
		_metal.SetOverrideTag("RenderType", "Opaque");
		_metal.DisableKeyword("_ALPHATEST_ON");
		float num3 = level switch
		{
			2 => 0.38f,
			1 => 0.35f,
			_ => 0.19f,
		};
		float value = level switch
		{
			2 => 0.44f,
			1 => 0.32f,
			_ => 0.11f,
		};
		if (_metal.HasProperty("_Metallic"))
		{
			_metal.SetFloat("_Metallic", value);
		}
		if (_metal.HasProperty("_Glossiness"))
		{
			_metal.SetFloat("_Glossiness", num3);
		}
		if (_metal.HasProperty("_GlossMapScale"))
		{
			_metal.SetFloat("_GlossMapScale", flag3 ? 1f : num3);
		}
		Mesh mesh = new Mesh
		{
			name = text3,
			vertices = array,
			uv = array2,
			triangles = array4
		};
		if (array3 == null)
		{
			mesh.RecalculateNormals();
		}
		else
		{
			mesh.normals = array3;
		}
		if (flag2)
		{
			mesh.RecalculateTangents();
		}
		mesh.RecalculateBounds();
		_meshes.Add(mesh);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = _metal;
		ShipRamHitbox.Install(transform, hullSpace, level, mesh, _meshes);
		Plugin.Log.LogDebug($"Bow 3D mounted: {text}/{text2} ({num} vertices, {_metal.shader.name}, normal={flag2}, reflectance={flag3}).");
	}

	private Texture2D? LoadTexture(string name, bool linear)
	{
		if (SharedTextures.TryGetValue(name, out (Texture2D, int) value))
		{
			SharedTextures[name] = (value.Item1, value.Item2 + 1);
			_textureKeys.Add(name);
			return value.Item1;
		}
		using Stream stream = typeof(ShipBowLooks).Assembly.GetManifestResourceStream(name);
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear);
		if (!texture2D.LoadImage(memoryStream.ToArray(), markNonReadable: true))
		{
			Object.Destroy(texture2D);
			return null;
		}
		texture2D.name = name;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Trilinear;
		texture2D.anisoLevel = 8;
		SharedTextures.Add(name, (texture2D, 1));
		_textureKeys.Add(name);
		return texture2D;
	}

	private bool BindMap(string name, string property, string keyword)
	{
		if (_metal == null || !_metal.HasProperty(property))
		{
			return false;
		}
		Texture2D texture2D = LoadTexture(name, linear: true);
		_metal.SetTexture(property, texture2D);
		if (texture2D != null)
		{
			_metal.EnableKeyword(keyword);
		}
		else
		{
			_metal.DisableKeyword(keyword);
		}
		return texture2D != null;
	}

	private bool ReplaceStockHead(Transform hullSpace, bool longboat, float height)
	{
		bool result = false;
		MeshFilter[] componentsInChildren = hullSpace.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (sharedMesh == null || !sharedMesh.isReadable)
			{
				continue;
			}
			bool num;
			if (!longboat)
			{
				if (meshFilter.name != "hull")
				{
					continue;
				}
				num = sharedMesh.name != "boat";
			}
			else
			{
				if (meshFilter.name != "skull_head")
				{
					continue;
				}
				num = sharedMesh.name != "skull_head";
			}
			if (num)
			{
				continue;
			}
			Matrix4x4 matrix4x = hullSpace.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Vector3[] vertices = sharedMesh.vertices;
			List<Vector3> vertices2 = new List<Vector3>(vertices);
			List<Vector3> normals = new List<Vector3>(sharedMesh.normals);
			List<Vector4> tangents = new List<Vector4>(sharedMesh.tangents);
			List<Vector2> uv = new List<Vector2>(sharedMesh.uv);
			Vector3[] cut = vertices.Select(((Matrix4x4)matrix4x).MultiplyPoint3x4).ToArray();
			Mesh mesh = Object.Instantiate(sharedMesh);
			List<int[]> list = new List<int[]>();
			for (int j = 0; j < sharedMesh.subMeshCount; j++)
			{
				int[] triangles = sharedMesh.GetTriangles(j);
				List<int> list2 = new List<int>(triangles.Length);
				for (int k = 0; k < triangles.Length; k += 3)
				{
					int num2 = triangles[k];
					int num3 = triangles[k + 1];
					int num4 = triangles[k + 2];
					if (Mathf.Max(cut[num2].z, cut[num3].z, cut[num4].z) < (longboat ? 12f : 4.2f) || Mathf.Max(cut[num2].y, cut[num3].y, cut[num4].y) <= height)
					{
						list2.Add(num2);
						list2.Add(num3);
						list2.Add(num4);
						continue;
					}
					List<int> list3 = new List<int>(4);
					AddEdge(num2, num3, list3);
					AddEdge(num3, num4, list3);
					AddEdge(num4, num2, list3);
					for (int l = 1; l + 1 < list3.Count; l++)
					{
						list2.Add(list3[0]);
						list2.Add(list3[l]);
						list2.Add(list3[l + 1]);
					}
				}
				list.Add(list2.ToArray());
			}
			mesh.SetVertices(vertices2);
			if (normals.Count == vertices2.Count)
			{
				mesh.SetNormals(normals);
			}
			if (tangents.Count == vertices2.Count)
			{
				mesh.SetTangents(tangents);
			}
			if (uv.Count == vertices2.Count)
			{
				mesh.SetUVs(0, uv);
			}
			for (int m = 0; m < list.Count; m++)
			{
				mesh.SetTriangles(list[m], m, calculateBounds: false);
			}
			mesh.RecalculateBounds();
			meshFilter.sharedMesh = mesh;
			_cutMeshes.Add((meshFilter, sharedMesh, mesh));
			result = true;
			void AddEdge(int from, int to, List<int> polygon)
			{
				bool flag = cut[from].y <= height;
				if (flag)
				{
					polygon.Add(from);
				}
				if (flag != cut[to].y <= height)
				{
					float t = (height - cut[from].y) / (cut[to].y - cut[from].y);
					polygon.Add(vertices2.Count);
					vertices2.Add(Vector3.Lerp(vertices2[from], vertices2[to], t));
					if (normals.Count != 0)
					{
						normals.Add(Vector3.Lerp(normals[from], normals[to], t).normalized);
					}
					if (uv.Count != 0)
					{
						uv.Add(Vector2.Lerp(uv[from], uv[to], t));
					}
					if (tangents.Count != 0)
					{
						tangents.Add(Vector4.Lerp(tangents[from], tangents[to], t));
					}
				}
			}
		}
		return result;
	}

	internal void RestoreHull()
	{
		ShipRamHitbox.Disable(transform);
		foreach (var (meshFilter, sharedMesh, mesh) in _cutMeshes)
		{
			if (meshFilter != null && meshFilter.sharedMesh == mesh)
			{
				meshFilter.sharedMesh = sharedMesh;
			}
			Object.Destroy(mesh);
		}
		_cutMeshes.Clear();
	}

	private void OnDestroy()
	{
		RestoreHull();
		foreach (Mesh mesh in _meshes)
		{
			Object.Destroy(mesh);
		}
		if (_metal != null)
		{
			Object.Destroy(_metal);
		}
		foreach (string textureKey in _textureKeys)
		{
			(Texture2D, int) tuple = SharedTextures[textureKey];
			if (tuple.Item2 > 1)
			{
				SharedTextures[textureKey] = (tuple.Item1, tuple.Item2 - 1);
				continue;
			}
			SharedTextures.Remove(textureKey);
			Object.Destroy(tuple.Item1);
		}
		_textureKeys.Clear();
	}
}
