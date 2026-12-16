using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class ExternalAssets
{
	private const string Prefix = "ImmersiveTrader.Armor.bundles.";

	private static readonly Dictionary<string, AssetBundle> loaded = new Dictionary<string, AssetBundle>();

	private static readonly List<Stream> streams = new List<Stream>();

	internal static Stream Open(string file)
	{
		return ValheimCommon.EmbeddedFiles.Open(typeof(ExternalAssets).Assembly, Prefix + file, "missing embedded asset bundle " + file);
	}

	internal static IEnumerable<string> Names(string suffix)
	{
		return (from n in Assembly.GetExecutingAssembly().GetManifestResourceNames()
			where n.StartsWith("ImmersiveTrader.Armor.bundles.", StringComparison.Ordinal) && n.EndsWith(suffix, StringComparison.Ordinal)
			select n.Substring("ImmersiveTrader.Armor.bundles.".Length)).OrderBy((string n) => n, StringComparer.Ordinal).ToList();
	}

	internal static string Text(string file)
	{
		using Stream stream = Open(file);
		using StreamReader streamReader = new StreamReader(stream);
		return streamReader.ReadToEnd();
	}

	internal static AssetBundle Bundle(string file)
	{
		if (loaded.TryGetValue(file, out AssetBundle value) && value != null)
		{
			return value;
		}
		foreach (AssetBundle allLoadedAssetBundle in AssetBundle.GetAllLoadedAssetBundles())
		{
			if (allLoadedAssetBundle != null && allLoadedAssetBundle.name == file)
			{
				loaded[file] = allLoadedAssetBundle;
				return allLoadedAssetBundle;
			}
		}
		return Load(file);
	}

	internal static AssetBundle File(string file, string probe = null)
	{
		if (loaded.TryGetValue(file, out AssetBundle value) && value != null)
		{
			return value;
		}
		if (!string.IsNullOrEmpty(probe))
		{
			foreach (AssetBundle allLoadedAssetBundle in AssetBundle.GetAllLoadedAssetBundles())
			{
				try
				{
					if (allLoadedAssetBundle != null && allLoadedAssetBundle.LoadAsset<UnityEngine.Object>(probe) != null)
					{
						loaded[file] = allLoadedAssetBundle;
						return allLoadedAssetBundle;
					}
				}
				catch (InvalidOperationException)
				{
				}
			}
		}
		return Load(file);
	}

	private static AssetBundle Load(string file)
	{
		Stream stream = Open(file);
		streams.Add(stream);
		AssetBundle assetBundle = AssetBundle.LoadFromStream(stream);
		if (assetBundle == null)
		{
			throw new InvalidDataException("cannot load asset bundle " + file);
		}
		loaded[file] = assetBundle;
		return assetBundle;
	}

	internal static byte[] Blob(AssetBundle bundle, string asset)
	{
		TextAsset textAsset = bundle.LoadAsset<TextAsset>(asset);
		if (!(textAsset == null))
		{
			return textAsset.bytes;
		}
		return null;
	}
}
