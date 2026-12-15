using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public class ShaderReplacment
{
	public static List<GameObject> prefabsToReplaceShader = new List<GameObject>();

	public static List<Material> materialsInPrefabs = new List<Material>();

	private static readonly PropertyInfo MaterialShaderProperty = typeof(Material).GetProperty("shader", BindingFlags.Instance | BindingFlags.Public);

	public static void Replace(GameObject gameObject)
	{
		prefabsToReplaceShader.Add(gameObject);
		GetMaterialsInPrefab(gameObject);
	}

	public static void GetMaterialsInPrefab(GameObject gameObject)
	{
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		Renderer[] array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			if (sharedMaterials == null || sharedMaterials.Length == 0)
			{
				continue;
			}
			Material[] array2 = sharedMaterials;
			foreach (Material material in array2)
			{
				if (material != null)
				{
					materialsInPrefabs.Add(material);
				}
			}
		}
	}

	public static void runMaterialFix()
	{
		if (AllInOne.Settings.Dedicated) return;
		foreach (Material materialsInPrefab in materialsInPrefabs)
		{
			Shader shader = materialsInPrefab.shader;
			if (!(shader == null))
			{
				string name = shader.name;
				if (!(name == "Standard") && !name.Contains("ScrollingTex") && name.Contains("Balrond"))
				{
					setProperValue(materialsInPrefab, name);
				}
			}
		}
	}

	private static void setProperValue(Material material, string shaderName)
	{
		string name = shaderName.Replace("Balrond", "Custom");
		name = checkNaming(name);
		Shader shaderByName = AllInOne.CommunityPatch.PackAssets.FindShader(name.Trim());
		if (!(shaderByName == null))
		{
			TryAssignShader(material, shaderByName);
		}
	}

	private static void TryAssignShader(Material material, Shader shader)
	{
		if (material == null || shader == null || MaterialShaderProperty == null || !MaterialShaderProperty.CanWrite)
		{
			return;
		}
		try
		{
			MaterialShaderProperty.SetValue(material, shader, null);
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("[BalrondExtraSkills] Shader replacement failed for material '" + material.name + "': " + ex.Message);
		}
	}

	private static string checkNaming(string name)
	{
		string result = name;
		if (name.Contains("Bumped"))
		{
			result = name.Replace("Custom", "Lux Lit Particles");
		}
		if (name.Contains("Tess Bumped"))
		{
			result = name.Replace("Custom", "Lux Lit Particles");
		}
		if (name.Contains("Standard Surface"))
		{
			result = name.Replace("Custom", "Particles");
			result = result.Replace("Standard Surface2", "Standard Surface");
		}
		if (name.Contains("Standard Unlit"))
		{
			result = name.Replace("Custom", "Particles");
			result = result.Replace("Standard Unlit", "Standard Unlit2");
			result = result.Replace("Standard Unlit22", "Standard Unlit2");
		}
		return result;
	}
}
