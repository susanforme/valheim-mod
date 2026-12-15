using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace Magic_Supremacy;

internal static class TextureQualitySystem
{
	private const bool EnableDiagnostics = false;
	private const string Prefix = "[TextureQuality] ";
	private static AssetBundle _bundle;
	private static ManualLogSource _log;
	private static string _quality;
	private static bool _initialized;
	private static bool _finished;
	private static readonly Dictionary<string, string> SdPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<string> AmbiguousSdNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<string> KnownHdNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<string> KnownSdNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<string, Texture2D> SdCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<int> VisitedMaterials = new HashSet<int>();
	internal static void Initialize(AssetBundle bundle, ConfigFile config, ManualLogSource logger)
	{
		if (_initialized)
		{
			return;
		}
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		if (config == null)
		{
			throw new ArgumentNullException("config");
		}
		_bundle = bundle;
		_log = logger;
		_quality = config.Bind("General", "Texture Quality", "HD", new ConfigDescription("Select Vanilla-style or HD textures for this mod. Requires a full game restart.", new AcceptableValueList<string>("Vanilla", "HD"), new ConfigurationManagerAttributes
		{
			CustomDrawer = new ValheimCommon.UiText.Options("vc_texture_vanilla", "vc_texture_hd").Draw
		})).Value;
		_initialized = true;
		string[] allAssetNames = bundle.GetAllAssetNames();
		foreach (string text in allAssetNames)
		{
			if (!IsTexturePath(text))
			{
				continue;
			}
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
			if (fileNameWithoutExtension.EndsWith("_SD", StringComparison.OrdinalIgnoreCase))
			{
				KnownSdNames.Add(fileNameWithoutExtension);
				if (SdPaths.ContainsKey(fileNameWithoutExtension))
				{
					AmbiguousSdNames.Add(fileNameWithoutExtension);
				}
				else
				{
					SdPaths.Add(fileNameWithoutExtension, text);
				}
			}
			else if (fileNameWithoutExtension.EndsWith("_HD", StringComparison.OrdinalIgnoreCase))
			{
				KnownHdNames.Add(fileNameWithoutExtension);
			}
		}
		foreach (string ambiguousSdName in AmbiguousSdNames)
		{
			SdPaths.Remove(ambiguousSdName);
		}
		Info($"BUNDLE OPENED | {bundle.name} | mode={_quality} | indexed HD={KnownHdNames.Count}, SD={KnownSdNames.Count} | ambiguous SD={AmbiguousSdNames.Count}");
		Snapshot("BEFORE REGISTRATION");
	}

	internal static void Finish()
	{
		if (!_initialized || _finished)
		{
			return;
		}
		_finished = true;
		Snapshot("AFTER REGISTRATION / BEFORE SWITCH");
		if (!string.Equals(_quality, "Vanilla", StringComparison.OrdinalIgnoreCase))
		{
			Info("HD MODE | native HD materials, no SD LoadAsset calls, no prefab/material scans or modifications by TextureQualitySystem");
			Snapshot("AFTER QUALITY APPLICATION");
			StartDelayedDiagnostics();
			return;
		}
		int materialCount = 0;
		int changedMaterials = 0;
		int changedSlots = 0;
		int num = 0;
		int num2 = 0;
		Material[] array = _bundle.LoadAllAssets<Material>();
		for (int i = 0; i < array.Length; i++)
		{
			ProcessMaterial(array[i], ref materialCount, ref changedMaterials, ref changedSlots);
		}
		GameObject[] array2 = _bundle.LoadAllAssets<GameObject>();
		foreach (GameObject gameObject in array2)
		{
			if (!gameObject)
			{
				continue;
			}
			num++;
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if ((bool)renderer)
				{
					num2++;
					array = renderer.sharedMaterials;
					for (int k = 0; k < array.Length; k++)
					{
						ProcessMaterial(array[k], ref materialCount, ref changedMaterials, ref changedSlots);
					}
				}
			}
		}
		Info($"VANILLA SWITCH | prefabs scanned={num}, renderers scanned={num2}, unique materials scanned={materialCount}, materials changed={changedMaterials}, slots changed={changedSlots}, SD textures explicitly loaded={SdCache.Count}");
		if (changedSlots == 0)
		{
			Warn("VANILLA SWITCH | No HD texture slots were replaced");
		}
		Snapshot("AFTER QUALITY APPLICATION");
		StartDelayedDiagnostics();
	}

	private static void ProcessMaterial(Material material, ref int materialCount, ref int changedMaterials, ref int changedSlots)
	{
		if ((bool)material && VisitedMaterials.Add(material.GetInstanceID()))
		{
			materialCount++;
			int num = SwapMaterial(material);
			if (num > 0)
			{
				changedMaterials++;
				changedSlots += num;
			}
		}
	}

	private static int SwapMaterial(Material material)
	{
		int num = 0;
		string[] texturePropertyNames = material.GetTexturePropertyNames();
		foreach (string name in texturePropertyNames)
		{
			if (!(material.GetTexture(name) is Texture2D texture2D) || !texture2D.name.EndsWith("_HD", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string key = texture2D.name.Substring(0, texture2D.name.Length - 3) + "_SD";
			if (!SdPaths.TryGetValue(key, out var value))
			{
				continue;
			}
			if (!SdCache.TryGetValue(value, out var value2))
			{
				value2 = _bundle.LoadAsset<Texture2D>(value);
				if (!value2)
				{
					Warn("SD texture failed to load: " + value);
					continue;
				}
				SdCache.Add(value, value2);
			}
			material.SetTexture(name, value2);
			num++;
		}
		return num;
	}

	private static bool IsTexturePath(string path)
	{
		switch (Path.GetExtension(path).ToLowerInvariant())
		{
		case ".jpg":
		case ".psd":
		case ".exr":
		case ".tga":
		case ".tif":
		case ".png":
		case ".jpeg":
		case ".tiff":
		case ".asset":
			return true;
		default:
			return false;
		}
	}

	private static void StartDelayedDiagnostics()
	{
	}

	internal static void Snapshot(string stage)
	{
	}

	private static void Info(string message)
	{
	}

	private static void Warn(string message)
	{
	}
}
