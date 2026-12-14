using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace Vapok.Common.Managers.PieceManager;

internal static class MaterialReplacer
{
	public enum ShaderType
	{
		PieceShader,
		VegetationShader,
		RockShader,
		RugShader,
		GrassShader,
		CustomCreature,
		UseUnityShader
	}

	private static readonly Dictionary<GameObject, bool> ObjectToSwap;

	internal static readonly Dictionary<string, Material> OriginalMaterials;

	private static readonly Dictionary<GameObject, ShaderType> ObjectsForShaderReplace;

	private static readonly HashSet<Shader> CachedShaders;

	private static bool hasRun;

	private static bool _initialized;

	static MaterialReplacer()
	{
		CachedShaders = new HashSet<Shader>();
		hasRun = false;
		_initialized = false;
		OriginalMaterials = new Dictionary<string, Material>();
		ObjectToSwap = new Dictionary<GameObject, bool>();
		ObjectsForShaderReplace = new Dictionary<GameObject, ShaderType>();
		new Harmony("vapok.common.PieceManager").Patch(AccessTools.DeclaredMethod(typeof(ZoneSystem), "Start"), null, new HarmonyMethod(typeof(MaterialReplacer), "ReplaceAllMaterialsWithOriginal"));
	}

	public static void RegisterGameObjectForShaderSwap(GameObject go, ShaderType type)
	{
		if (!ObjectsForShaderReplace.ContainsKey(go))
		{
			ObjectsForShaderReplace.Add(go, type);
		}
	}

	public static void RegisterGameObjectForMatSwap(GameObject go, bool isJotunnMock = false)
	{
		if (!ObjectToSwap.ContainsKey(go))
		{
			ObjectToSwap.Add(go, isJotunnMock);
		}
	}

	private static bool IsDedicatedOrHeadless()
	{
		try
		{
			if (GUIManager.IsHeadless())
			{
				return true;
			}
		}
		catch (Exception ex)
		{
			LogManager.Log.Debug("[MaterialReplacer] Graphics check: " + ex.Message);
		}
		try
		{
			if (ZNet.instance != null && ZNet.instance.IsDedicated())
			{
				return true;
			}
		}
		catch (Exception ex2)
		{
			LogManager.Log.Debug("[MaterialReplacer] Dedicated check: " + ex2.Message);
		}
		try
		{
			string commandLine = Environment.CommandLine;
			if (commandLine.IndexOf("-batchmode", StringComparison.OrdinalIgnoreCase) >= 0 || commandLine.IndexOf("-nographics", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		catch (Exception ex3)
		{
			LogManager.Log.Debug("[MaterialReplacer] CommandLine check: " + ex3.Message);
		}
		return false;
	}

	private static void GetAllMaterials()
	{
		try
		{
			Material[] array = Resources.FindObjectsOfTypeAll<Material>();
			foreach (Material material in array)
			{
				if (material != null && !string.IsNullOrEmpty(material.name))
				{
					OriginalMaterials[material.name] = material;
				}
			}
		}
		catch (Exception ex)
		{
			LogManager.Log.Warning("[MaterialReplacer] Exception while retrieving materials: " + ex.Message);
		}
	}

	public static void Init()
	{
		if (!_initialized)
		{
			_initialized = true;
		}
	}

	[HarmonyPriority(700)]
	private static void ReplaceAllMaterialsWithOriginal()
	{
		if (IsDedicatedOrHeadless() || hasRun)
		{
			return;
		}
		if (ObjectToSwap.Count == 0 && ObjectsForShaderReplace.Count == 0)
		{
			hasRun = true;
			return;
		}
		try
		{
			if (OriginalMaterials.Count == 0)
			{
				GetAllMaterials();
			}
			foreach (KeyValuePair<GameObject, bool> item in ObjectToSwap)
			{
				GameObject key = item.Key;
				bool value = item.Value;
				if (key != null)
				{
					ProcessGameObjectMaterials(key, value);
				}
			}
			try
			{
				AssetBundle[] array = Resources.FindObjectsOfTypeAll<AssetBundle>();
				foreach (AssetBundle assetBundle in array)
				{
					if (assetBundle == null)
					{
						continue;
					}
					IEnumerable<Shader> enumerable3;
					try
					{
						IEnumerable<Shader> enumerable2;
						if (!assetBundle.isStreamedSceneAssetBundle || !assetBundle)
						{
							IEnumerable<Shader> enumerable = assetBundle.LoadAllAssets<Shader>();
							enumerable2 = enumerable;
						}
						else
						{
							enumerable2 = from shader in assetBundle.GetAllAssetNames().Select(assetBundle.LoadAsset<Shader>)
								where shader != null
								select shader;
						}
						enumerable3 = enumerable2;
					}
					catch (Exception)
					{
						continue;
					}
					if (enumerable3 == null)
					{
						continue;
					}
					foreach (Shader item2 in enumerable3)
					{
						if (item2 != null)
						{
							CachedShaders.Add(item2);
						}
					}
				}
			}
			catch (Exception ex2)
			{
				LogManager.Log.Warning("[MaterialReplacer] Exception while caching shaders: " + ex2.Message);
			}
			foreach (KeyValuePair<GameObject, ShaderType> item3 in ObjectsForShaderReplace)
			{
				GameObject key2 = item3.Key;
				ShaderType value2 = item3.Value;
				if (key2 != null)
				{
					ProcessGameObjectShaders(key2, value2);
				}
			}
		}
		catch (Exception ex3)
		{
			LogManager.Log.Warning("[MaterialReplacer] Exception in ReplaceAllMaterialsWithOriginal: " + ex3.Message);
		}
		finally
		{
			hasRun = true;
		}
	}

	private static void ProcessGameObjectMaterials(GameObject go, bool isJotunnMock)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer obj in componentsInChildren)
		{
			Material[] sharedMaterials = obj.sharedMaterials.Select((Material material) => ReplaceMaterial(material, isJotunnMock)).ToArray();
			obj.sharedMaterials = sharedMaterials;
		}
	}

	private static Material ReplaceMaterial(Material originalMaterial, bool isJotunnMock)
	{
		string text = (isJotunnMock ? "JVLmock_" : "_REPLACE_");
		if (!originalMaterial.name.StartsWith(text, StringComparison.Ordinal))
		{
			return originalMaterial;
		}
		string text2 = originalMaterial.name.Replace(" (Instance)", "").Replace(text, "");
		if (OriginalMaterials.TryGetValue(text2, out Material value))
		{
			return value;
		}
		LogManager.Log.Warning("No suitable material found to replace: " + text2);
		return originalMaterial;
	}

	private static void ProcessGameObjectShaders(GameObject go, ShaderType shaderType)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (material != null)
				{
					material.shader = GetShaderForType(material.shader, shaderType, material.shader.name);
				}
			}
		}
	}

	private static Shader GetShaderForType(Shader orig, ShaderType shaderType, string originalShaderName)
	{
		return shaderType switch
		{
			ShaderType.PieceShader => FindShaderWithName(orig, "Custom/Piece"),
			ShaderType.VegetationShader => FindShaderWithName(orig, "Custom/Vegetation"),
			ShaderType.RockShader => FindShaderWithName(orig, "Custom/StaticRock"),
			ShaderType.RugShader => FindShaderWithName(orig, "Custom/Rug"),
			ShaderType.GrassShader => FindShaderWithName(orig, "Custom/Grass"),
			ShaderType.CustomCreature => FindShaderWithName(orig, "Custom/Creature"),
			ShaderType.UseUnityShader => FindShaderWithName(orig, (FindShaderWithName(orig, originalShaderName) != null) ? originalShaderName : "ToonDeferredShading2017"),
			_ => FindShaderWithName(orig, "Standard"),
		};
	}

	public static Shader FindShaderWithName(Shader origShader, string name)
	{
		foreach (Shader cachedShader in CachedShaders)
		{
			if (cachedShader.name == name)
			{
				return cachedShader;
			}
		}
		return origShader;
	}
}
