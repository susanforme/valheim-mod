using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Util;

internal static class ShaderLibrary
{
	private static readonly Dictionary<string, Shader?> Cache = new Dictionary<string, Shader>();

	private static Dictionary<string, Shader>? _fromBundles;

	public static Shader? Find(string name)
	{
		if (Cache.TryGetValue(name, out Shader value))
		{
			return value;
		}
		Shader shader = Shader.Find(name);
		if (shader == null)
		{
			Shader[] array = Resources.FindObjectsOfTypeAll<Shader>();
			foreach (Shader shader2 in array)
			{
				if (shader2 != null && shader2.name == name)
				{
					shader = shader2;
					break;
				}
			}
		}
		if (shader == null && All().TryGetValue(name, out Shader value2))
		{
			shader = value2;
		}
		Cache[name] = shader;
		return shader;
	}

	private static Dictionary<string, Shader> All()
	{
		if (_fromBundles != null)
		{
			return _fromBundles;
		}
		Dictionary<string, Shader> dictionary = new();
		Shader[] array = Resources.FindObjectsOfTypeAll<Shader>();
		foreach (Shader shader in array)
		{
			if (shader != null)
			{
				dictionary[shader.name] = shader;
			}
		}
		AssetBundle[] array2 = Resources.FindObjectsOfTypeAll<AssetBundle>();
		foreach (AssetBundle assetBundle in array2)
		{
			if (assetBundle == null || assetBundle.isStreamedSceneAssetBundle)
			{
				continue;
			}
			try
			{
				array = assetBundle.LoadAllAssets<Shader>();
				foreach (Shader shader2 in array)
				{
					if (shader2 != null)
					{
						dictionary[shader2.name] = shader2;
					}
				}
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.Debug?.Write(string.Format("Skipped shaders in {0} ({1})", assetBundle.name, ex.Message));
			}
		}
		AllInOnePlugin.Log.Debug?.Write(string.Format("Shader library built: {0} shaders", dictionary.Count));
		_fromBundles = dictionary;
		return dictionary;
	}

	internal static void Reset()
	{
		Cache.Clear(); _fromBundles = null;
	}
}
