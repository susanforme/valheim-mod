using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx;
using Newtonsoft.Json;
using SoftReferenceableAssets;
using UnityEngine;

namespace EpicLoot;

[Serializable]
public class CreatureSorterLocationCache
{
	private const int Format = 2;

	public string Key;

	public Dictionary<string, LocationSpawns> Prefabs;

	[JsonIgnore]
	private bool _changed;

	[JsonIgnore]
	private string _modsText;

	[JsonIgnore]
	private string _streamingAssets;

	[JsonIgnore]
	private readonly Dictionary<string, string> _fileStamps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	[JsonIgnore]
	private bool _loaderUnreadable;

	public static string FilePath => Path.Combine(Paths.ConfigPath, "EpicLoot", "creaturesorter-locations.json");

	private static string CurrentKey => $"format {2}";

	private string ModsText => _modsText ?? (_modsText = InstalledMods.Describe());

	public static CreatureSorterLocationCache Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				CreatureSorterLocationCache creatureSorterLocationCache = JsonConvert.DeserializeObject<CreatureSorterLocationCache>(File.ReadAllText(FilePath));
				if (creatureSorterLocationCache?.Key == CurrentKey && creatureSorterLocationCache.Prefabs != null)
				{
					return creatureSorterLocationCache;
				}
			}
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Could not read " + FilePath + ", the location prefabs will be scanned again: " + ex.Message);
		}
		return new CreatureSorterLocationCache
		{
			Key = CurrentKey,
			Prefabs = new Dictionary<string, LocationSpawns>()
		};
	}

	public LocationSpawns Get(string key, string source)
	{
		if (!Prefabs.TryGetValue(key, out var value) || value == null || !(value.Source == source))
		{
			return null;
		}
		return value;
	}

	public void Set(string key, LocationSpawns spawns)
	{
		Prefabs[key] = spawns;
		_changed = true;
	}

	public void SaveIfChanged(ICollection<string> keysInUse)
	{
		foreach (string item in Prefabs.Keys.Where((string key) => !keysInUse.Contains(key)).ToList())
		{
			Prefabs.Remove(item);
			_changed = true;
		}
		if (!_changed)
		{
			return;
		}
		try
		{
			File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
			_changed = false;
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Could not write " + FilePath + ": " + ex.Message);
		}
	}

	public string SourceOf(AssetID assetID, out bool isVanilla)
	{
		isVanilla = false;
		string text = null;
		if (!_loaderUnreadable)
		{
			try
			{
				text = BundleFiles(assetID, out isVanilla);
			}
			catch (Exception ex)
			{
				_loaderUnreadable = true;
				EpicLoot.LogWarning("Creature sorter could not read the asset loader (" + ex.GetType().Name + "); location prefabs are cached against the installed mods instead.");
			}
		}
		if (text == null)
		{
			isVanilla = false;
			return "mods " + InstalledMods.Hash(ModsText);
		}
		if (!isVanilla)
		{
			return "files+mods " + InstalledMods.Hash(text + ModsText);
		}
		return "files " + InstalledMods.Hash(text);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private string BundleFiles(AssetID assetID, out bool isVanilla)
	{
		isVanilla = false;
		SoftReferenceableAssets.AssetBundleLoader instance = SoftReferenceableAssets.AssetBundleLoader.Instance;
		if (instance == null || !instance.Initialized || instance.m_assetIDToLoaderIndex == null || !instance.m_assetIDToLoaderIndex.TryGetValue(assetID, out var value))
		{
			return null;
		}
		int bundleLoaderIndex = instance.m_assetLoaders[value].m_bundleLoaderIndex;
		if (string.IsNullOrEmpty(instance.m_bundleLoaders[bundleLoaderIndex].m_bundlePath))
		{
			return null;
		}
		int[] array = instance.m_bundleLoaders[bundleLoaderIndex].BundleLoaderIndices ?? new int[1] { bundleLoaderIndex };
		if (_streamingAssets == null)
		{
			_streamingAssets = Path.GetFullPath(Application.streamingAssetsPath);
		}
		isVanilla = true;
		StringBuilder stringBuilder = new StringBuilder();
		int[] array2 = array;
		foreach (int num in array2)
		{
			string bundlePath = instance.m_bundleLoaders[num].m_bundlePath;
			if (!string.IsNullOrEmpty(bundlePath))
			{
				if (!_fileStamps.TryGetValue(bundlePath, out var value2))
				{
					string fullPath = Path.GetFullPath(bundlePath);
					StringBuilder stringBuilder2 = new StringBuilder(Path.GetFileName(fullPath));
					InstalledMods.AppendFileStamp(stringBuilder2, fullPath);
					value2 = (fullPath.StartsWith(_streamingAssets, StringComparison.OrdinalIgnoreCase) ? "game " : "mod ") + stringBuilder2;
					_fileStamps[bundlePath] = value2;
				}
				isVanilla &= value2.StartsWith("game ", StringComparison.Ordinal);
				stringBuilder.Append(value2).Append('\n');
			}
		}
		return stringBuilder.ToString();
	}
}
