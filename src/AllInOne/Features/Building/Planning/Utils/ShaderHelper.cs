using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlanBuild.Utils;

public class ShaderHelper
{
	public enum ShaderState
	{
		Supported,
		Floating,
		Skuld
	}

	private static readonly Dictionary<string, Material> OriginalMaterialDict = new Dictionary<string, Material>();

	private static readonly Dictionary<string, Material> SupportedMaterialDict = new Dictionary<string, Material>();

	private static readonly Dictionary<string, Material> UnsupportedMaterialDict = new Dictionary<string, Material>();

	private static Shader _planShader;

	public static Shader PlanShader => _planShader ?? (_planShader = PrefabManager.Cache.GetPrefab<Shader>("Lux Lit Particles/ Bumped"));

	public static void ClearCache()
	{
		UnsupportedMaterialDict.Clear();
		SupportedMaterialDict.Clear();
	}

	public static Texture2D GetTexture(Color color)
	{
		Texture2D texture2D = new Texture2D(1, 1);
		texture2D.SetPixel(0, 0, color);
		return texture2D;
	}

	public static Texture2D CreateScaledTexture(Texture2D texture, int width)
	{
		Texture2D texture2D = new Texture2D(texture.width, texture.height, texture.format, mipChain: false);
		texture2D.SetPixels(texture.GetPixels());
		texture2D.Apply();
		ScaleTexture(texture2D, width);
		return texture2D;
	}

	public static void ScaleTexture(Texture2D texture, int width)
	{
		Texture2D texture2D = new Texture2D(texture.width, texture.height, texture.format, mipChain: false);
		texture2D.SetPixels(texture.GetPixels());
		texture2D.Apply();
		int num = (int)Math.Round((float)width * (float)texture.height / (float)texture.width);
		texture.Reinitialize(width, num);
		texture.Apply();
		Color[] pixels = texture.GetPixels(0);
		float num2 = 1f / (float)width;
		float num3 = 1f / (float)num;
		for (int i = 0; i < pixels.Length; i++)
		{
			pixels[i] = texture2D.GetPixelBilinear(num2 * ((float)i % (float)width), num3 * Mathf.Floor((float)i / (float)width));
		}
		texture.SetPixels(pixels, 0);
		texture.Apply();
		UnityEngine.Object.Destroy(texture2D);
	}

	public static List<Renderer> GetRenderers(GameObject gameObject)
	{
		List<Renderer> list = new List<Renderer>();
		list.AddRange(gameObject.GetComponentsInChildren<MeshRenderer>());
		list.AddRange(gameObject.GetComponentsInChildren<SkinnedMeshRenderer>());
		return list;
	}

	public static void UpdateTextures(GameObject gameObject, ShaderState shaderState)
	{
		if (gameObject.TryGetComponent<WearNTear>(out var component) && component.m_oldMaterials != null)
		{
			component.ResetHighlight();
		}
		foreach (Renderer renderer in GetRenderers(gameObject))
		{
			if (renderer.sharedMaterial != null)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				UpdateMaterials(shaderState, sharedMaterials);
				renderer.sharedMaterials = sharedMaterials;
				renderer.shadowCastingMode = ShadowCastingMode.Off;
			}
		}
	}

	private static string AdjustMaterialName(string name)
	{
		return name.Split(new char[1] { ' ' })[0];
	}

	private static void UpdateMaterials(ShaderState shaderState, Material[] sharedMaterials)
	{
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Material material = sharedMaterials[i];
			if (!(material == null))
			{
				string key = AdjustMaterialName(material.name);
				if (!OriginalMaterialDict.ContainsKey(key))
				{
					OriginalMaterialDict[key] = material;
				}
				sharedMaterials[i] = GetMaterial(shaderState, material);
			}
		}
	}

	private static Material GetMaterial(ShaderState shaderState, Material originalMaterial)
	{
		float value = Config.TransparencyConfig.Value;
		value *= value;
		switch (shaderState)
		{
		case ShaderState.Skuld:
			return OriginalMaterialDict[AdjustMaterialName(originalMaterial.name)];
		case ShaderState.Supported:
		{
			if (!SupportedMaterialDict.TryGetValue(originalMaterial.name, out var value4))
			{
				value4 = new Material(originalMaterial)
				{
					name = originalMaterial.name
				};
				value4.SetOverrideTag("RenderType", "Transparent");
				value4.shader = PlanShader;
				Color value5 = Config.SupportedPlanColorConfig.Value;
				value5.a *= value;
				value4.color = value5;
				value4.EnableKeyword("_EMISSION");
				value4.DisableKeyword("DIRECTIONAL");
				SupportedMaterialDict[originalMaterial.name] = value4;
			}
			return value4;
		}
		case ShaderState.Floating:
		{
			if (!UnsupportedMaterialDict.TryGetValue(originalMaterial.name, out var value2))
			{
				value2 = new Material(originalMaterial)
				{
					name = originalMaterial.name
				};
				value2.SetOverrideTag("RenderType", "Transparent");
				value2.shader = PlanShader;
				Color value3 = Config.UnsupportedColorConfig.Value;
				value3.a *= value;
				value2.color = value3;
				value2.EnableKeyword("_EMISSION");
				value2.DisableKeyword("DIRECTIONAL");
				UnsupportedMaterialDict[originalMaterial.name] = value2;
			}
			return value2;
		}
		default:
			throw new ArgumentException("Unknown shaderState: " + shaderState);
		}
	}

	internal static void SetEmissionColor(GameObject gameObject, Color color)
	{
		foreach (Renderer renderer in GetRenderers(gameObject))
		{
			if (renderer.sharedMaterials.Length != 0)
			{
				SetEmissionColor(renderer.materials, color);
			}
		}
	}

	private static void SetEmissionColor(Material[] sharedMaterials, Color color)
	{
		foreach (Material material in sharedMaterials)
		{
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", color);
			}
		}
	}

	public static Texture2D FromHeightmap(Heightmap terrain)
	{
		return FromHeightmap(terrain, Color.gray, Color.black);
	}

	public static Texture2D FromHeightmap(Heightmap terrain, Color bandColor, Color bkgColor)
	{
		int width = terrain.m_width;
		int width2 = terrain.m_width;
		Texture2D texture2D = new Texture2D(width, width2)
		{
			anisoLevel = 16
		};
		Color[] array = new Color[width * width2];
		for (int i = 0; i < width2; i++)
		{
			for (int j = 0; j < width; j++)
			{
				array[i * width + j] = bkgColor;
			}
		}
		float num = 1f;
		float num2 = 0f;
		for (int k = 0; k < width2; k++)
		{
			for (int l = 0; l < width; l++)
			{
				float height = terrain.GetHeight(l, k);
				if (num > height)
				{
					num = height;
				}
				if (num2 < height)
				{
					num2 = height;
				}
			}
		}
		float num3 = 1f;
		List<float> list = new List<float>();
		for (float num4 = num + num3; num4 < num2; num4 += num3)
		{
			list.Add(num4);
		}
		bool[,] array2 = new bool[width, width2];
		for (int m = 0; m < list.Count; m++)
		{
			for (int n = 0; n < width2; n++)
			{
				for (int num5 = 0; num5 < width; num5++)
				{
					if (terrain.GetHeight(num5, n) >= list[m])
					{
						array2[num5, n] = true;
					}
					else
					{
						array2[num5, n] = false;
					}
				}
			}
			for (int num6 = 1; num6 < width2 - 1; num6++)
			{
				for (int num7 = 1; num7 < width - 1; num7++)
				{
					if (array2[num7, num6] && (!array2[num7 - 1, num6] || !array2[num7 + 1, num6] || !array2[num7, num6 - 1] || !array2[num7, num6 + 1]))
					{
						int num8 = (width2 - num6 - 1) * width + (width - num7 - 1);
						array[num8] = bandColor;
					}
				}
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		return texture2D;
	}
}
