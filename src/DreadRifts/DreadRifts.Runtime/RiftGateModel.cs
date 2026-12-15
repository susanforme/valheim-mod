using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreadRifts.Runtime;

internal static class RiftGateModel
{
	private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
	private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
	private static Stream Resource(string name)
	{
		return ValheimCommon.EmbeddedFiles.Open(typeof(Plugin).Assembly, "DreadRifts.Gate." + name, "⟦dr_error_129⟧" + name);
	}

	private static string ReadName(BinaryReader reader)
	{
		return Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
	}

	private static Vector3 Vector(BinaryReader reader)
	{
		return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}

	internal static void Attach(GameObject gate)
	{
		GameObject gameObject = new GameObject("DreadRifts_GateShell");
		gameObject.transform.SetParent(gate.transform, worldPositionStays: false);
		int num = LayerMask.NameToLayer("piece");
		using BinaryReader binaryReader = new BinaryReader(Resource("gate.mesh"));
		if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "DRGM" || binaryReader.ReadInt32() != 1)
		{
			throw new InvalidDataException("⟦dr_error_130⟧");
		}
		int num2 = binaryReader.ReadInt32();
		for (int i = 0; i < num2; i++)
		{
			string text = ReadName(binaryReader);
			int num3 = binaryReader.ReadInt32();
			GameObject gameObject2 = new GameObject(text);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			for (int j = 0; j < num3; j++)
			{
				string name = ReadName(binaryReader);
				int num4 = binaryReader.ReadInt32();
				int num5 = binaryReader.ReadInt32();
				Vector3[] array = new Vector3[num4];
				Vector3[] array2 = new Vector3[num4];
				Vector2[] array3 = new Vector2[num4];
				for (int k = 0; k < num4; k++)
				{
					array[k] = Vector(binaryReader);
					array2[k] = Vector(binaryReader);
					array3[k] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
				}
				int[] array4 = new int[num5];
				for (int l = 0; l < num5; l++)
				{
					array4[l] = binaryReader.ReadInt32();
				}
				Mesh mesh = new Mesh
				{
					name = text + "_" + j,
					indexFormat = IndexFormat.UInt32
				};
				mesh.vertices = array;
				mesh.normals = array2;
				mesh.uv = array3;
				mesh.triangles = array4;
				mesh.RecalculateBounds();
				mesh.RecalculateTangents();
				GameObject gameObject3 = new GameObject("Surface_" + j);
				gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
				gameObject3.layer = ((num >= 0) ? num : gate.layer);
				gameObject3.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = gameObject3.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = MaterialFor(name);
				meshRenderer.shadowCastingMode = ShadowCastingMode.On;
				switch (text)
				{
				case "DR_Shell_Stone":
				case "DR_RearWall":
				case "DR_InteriorStone":
				case "DR_BackClosure":
				case "DR_DoorPockets":
					gameObject3.AddComponent<MeshCollider>().sharedMesh = mesh;
					break;
				}
			}
		}
		if (binaryReader.BaseStream.Position != binaryReader.BaseStream.Length)
		{
			throw new InvalidDataException("⟦dr_error_131⟧");
		}
	}

	private static Texture2D Texture(string name, bool linear = false, bool normal = false)
	{
		if (textures.TryGetValue(name, out var value))
		{
			return value;
		}
		byte[] data = ValheimCommon.EmbeddedFiles.ReadBytes(typeof(Plugin).Assembly, "DreadRifts.Gate." + name, "⟦dr_error_129⟧" + name);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
		{
			name = name,
			wrapMode = TextureWrapMode.Repeat,
			anisoLevel = 4
		};
		if (!AssetUtils.LoadImage(texture2D, data))
		{
			throw new InvalidDataException("⟦dr_error_132⟧" + name);
		}
		if (normal)
		{
			Color[] pixels = texture2D.GetPixels();
			for (int i = 0; i < pixels.Length; i++)
			{
				pixels[i] = new Color(1f, pixels[i].g, 1f, pixels[i].r);
			}
			texture2D.SetPixels(pixels);
			texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: false);
		}
		textures.Add(name, texture2D);
		return texture2D;
	}

	private static Material MaterialFor(string name)
	{
		if (GUIManager.IsHeadless())
		{
			return null;
		}
		if (materials.TryGetValue(name, out var value))
		{
			return value;
		}
		PrefabManager.Instance.GetPrefab("stone_wall_4x2");
		PrefabManager.Instance.GetPrefab("portal_wood");
		Shader[] source = Resources.FindObjectsOfTypeAll<Shader>();
		Shader shader = (from x in source
			where (bool)x && x.isSupported && x.FindPropertyIndex("_MainTex") >= 0 && x.FindPropertyIndex("_BumpMap") >= 0 && x.FindPropertyIndex("_EmissionColor") >= 0 && x.FindPropertyIndex("_MetallicGlossMap") >= 0
			orderby (!(x.name == "Standard")) ? (x.name.Contains("Standard") ? 1 : 2) : 0
			select x).FirstOrDefault();
		if (!shader)
		{
			throw new InvalidOperationException("⟦dr_error_133⟧" + string.Join(",", source.Select((Shader x) => x.name)));
		}
		Material material = new Material(shader)
		{
			name = name,
			color = Color.white
		};
		material.SetFloat("_Mode", 0f);
		material.SetInt("_SrcBlend", 1);
		material.SetInt("_DstBlend", 0);
		material.SetInt("_ZWrite", 1);
		material.DisableKeyword("_ALPHATEST_ON");
		material.DisableKeyword("_ALPHABLEND_ON");
		material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
		material.renderQueue = 2000;
		if (materials.Count == 0)
		{
			Plugin.Instance.LogInfo("Gate material uses " + shader.name);
		}
		if (material.HasProperty("_EmissionColor"))
		{
			material.SetColor("_EmissionColor", Color.black);
		}
		material.SetFloat("_Glossiness", 0.12f);
		switch (name)
		{
		case "DR_Basalt_PBR":
		case "DR_Bronze_PBR":
		{
			string text = ((name == "DR_Basalt_PBR") ? "Basalt" : "Bronze");
			float num = ((text == "Bronze") ? 0.82f : 0f);
			material.mainTexture = Texture("DR_" + text + "_BaseColor.png");
			material.SetTexture("_BumpMap", Texture("DR_" + text + "_Normal.png", linear: true, normal: true));
			material.EnableKeyword("_NORMALMAP");
			material.SetFloat("_BumpScale", 1f);
			Texture2D texture2D = Texture("DR_" + text + "_Roughness.png", linear: true);
			Color[] pixels = texture2D.GetPixels();
			for (int num2 = 0; num2 < pixels.Length; num2++)
			{
				pixels[num2] = new Color(num, num, num, 1f - pixels[num2].r);
			}
			Texture2D texture2D2 = new Texture2D(texture2D.width, texture2D.height, TextureFormat.RGBA32, mipChain: true, linear: true)
			{
				name = "DR_" + text + "_MetallicGloss"
			};
			texture2D2.SetPixels(pixels);
			texture2D2.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			material.SetTexture("_MetallicGlossMap", texture2D2);
			material.EnableKeyword("_METALLICGLOSSMAP");
			material.SetFloat("_GlossMapScale", 1f);
			material.SetFloat("_Metallic", num);
			break;
		}
		case "DR_EmeraldInlay":
		case "DR_RiftViolet":
		{
			Color color = (material.color = ((name == "DR_EmeraldInlay") ? new Color(0.08f, 0.62f, 0.2f) : new Color(0.2f, 0.015f, 0.58f)));
			material.SetColor("_EmissionColor", color * 3.2f);
			material.EnableKeyword("_EMISSION");
			break;
		}
		case "DR_Rift_PBR":
			material.color = new Color(0.0002f, 0.0005f, 0.0003f);
			material.SetTexture("_EmissionMap", Texture("DR_Rift_Emission.png"));
			material.SetColor("_EmissionColor", Color.white * 1.25f);
			material.EnableKeyword("_EMISSION");
			material.SetFloat("_Glossiness", 0f);
			break;
		case "DR_InteriorBronze":
			material.color = new Color(0.085f, 0.042f, 0.014f);
			material.SetFloat("_Metallic", 0.78f);
			material.SetFloat("_Glossiness", 0.42f);
			break;
		default:
			material.color = ((name == "DR_BackClosureMortar") ? new Color(0.017f, 0.023f, 0.024f) : new Color(0.013f, 0.023f, 0.019f));
			break;
		}
		materials.Add(name, material);
		return material;
	}

	internal static Sprite Icon(GameObject gate)
	{
		if (GUIManager.IsHeadless())
		{
			return RenderManager.Instance.Render(gate);
		}
		if (typeof(RiftGateModel).Assembly.GetManifestResourceInfo("DreadRifts.Gate.DreadRifts_GateIcon.png") != null)
		{
			Texture2D texture2D = Texture("DreadRifts_GateIcon.png");
			texture2D.wrapMode = TextureWrapMode.Clamp;
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		}
		return RenderManager.Instance.Render(gate, Quaternion.Euler(8f, -22f, 0f));
	}
}
