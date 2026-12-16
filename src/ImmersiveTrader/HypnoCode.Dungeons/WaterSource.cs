using System;
using System.Collections.Generic;
using System.IO;
using SoftReferenceableAssets;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class WaterSource
{
	private static readonly Dictionary<string, string> KnownIds = new Dictionary<string, string>
	{
		{ "cave", "2c28773ba13374a4f925d20ba5342343" },
		{ "sunkencrypt", "0dc45e2db6b984c9c8262d480909bfaf" }
	};

	private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

	private static readonly HashSet<string> failed = new HashSet<string>();

	internal static string Report = "not tried yet";

	private static Dictionary<string, AssetID> byName;

	private static readonly Dictionary<string, GameObject> loadedByName = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

	internal static GameObject Get(string look)
	{
		string text = ((look == "cave") ? "cave" : "sunkencrypt");
		if (cache.TryGetValue(text, out var value) && value != null)
		{
			return value;
		}
		if (failed.Contains(text))
		{
			return null;
		}
		GameObject gameObject = null;
		try
		{
			gameObject = Load(text);
		}
		catch (Exception ex)
		{
			Report = text + ": " + ex.Message;
			Host.Log.LogError("IT dung water " + text + ": " + ex);
		}
		if (gameObject == null)
		{
			failed.Add(text);
			Host.Log.LogError("IT dung: the game's WaterCube_" + text + " could not be loaded: " + Report);
			return null;
		}
		cache[text] = gameObject;
		return gameObject;
	}

	private static GameObject Load(string key)
	{
		string value = "/watercube_" + key + ".prefab";
		AssetID result = default;
		bool flag = false;
		string text = "";
		foreach (KeyValuePair<string, AssetID> item in Runtime.GetAllAssetPathsInBundleMappedToAssetID())
		{
			if (item.Key.EndsWith(value, StringComparison.OrdinalIgnoreCase))
			{
				result = item.Value;
				flag = true;
				text = "path " + item.Key;
				break;
			}
		}
		if (!flag && KnownIds.TryGetValue(key, out var value2) && AssetID.TryParse(value2, out result))
		{
			flag = true;
			text = "known id " + value2;
		}
		if (!flag)
		{
			Report = key + ": not in the asset manifest";
			return null;
		}
		SoftReference<GameObject> softReference = new SoftReference<GameObject>(result);
		LoadResult loadResult = softReference.Load();
		GameObject asset = softReference.Asset;
		if (asset == null)
		{
			Report = key + ": load result " + loadResult.ToString() + ", no asset (" + text + ")";
			return null;
		}
		Report = key + ": loaded (" + text + ", " + loadResult.ToString() + ")";
		Host.Log.LogInfo("IT dung water " + Report);
		return asset;
	}

	private static void EnsureIndex()
	{
		if (byName != null)
		{
			return;
		}
		byName = new Dictionary<string, AssetID>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, AssetID> item in Runtime.GetAllAssetPathsInBundleMappedToAssetID())
		{
			if (item.Key.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item.Key);
				if (!dictionary.TryGetValue(fileNameWithoutExtension, out var value) || value > item.Key.Length)
				{
					dictionary[fileNameWithoutExtension] = item.Key.Length;
					byName[fileNameWithoutExtension] = item.Value;
				}
			}
		}
	}

	internal static bool PrefabKnown(string name)
	{
		EnsureIndex();
		if (name != null)
		{
			return byName.ContainsKey(name);
		}
		return false;
	}

	internal static GameObject LoadPrefabByName(string name)
	{
		if (loadedByName.TryGetValue(name, out var value))
		{
			return value;
		}
		EnsureIndex();
		if (byName.TryGetValue(name, out var value2))
		{
			SoftReference<GameObject> softReference = new SoftReference<GameObject>(value2);
			softReference.Load();
			value = softReference.Asset;
		}
		loadedByName[name] = value;
		return value;
	}

	internal static GameObject LoadByPath(string suffix)
	{
		foreach (KeyValuePair<string, AssetID> item in Runtime.GetAllAssetPathsInBundleMappedToAssetID())
		{
			if (item.Key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
			{
				SoftReference<GameObject> softReference = new SoftReference<GameObject>(item.Value);
				softReference.Load();
				return softReference.Asset;
			}
		}
		return null;
	}
}
