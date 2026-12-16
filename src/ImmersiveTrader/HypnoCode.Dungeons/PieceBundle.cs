using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class PieceBundle
{
	private const string Resource = "jamesdungeon.bundle";

	private const string PieceFolder = "/pieces/";

	private static bool tried;

	private static readonly Dictionary<string, GameObject> byName = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

	internal static GameObject Find(string name)
	{
		if (string.IsNullOrEmpty(name) || !name.StartsWith("piece_", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		Open();
		if (!byName.TryGetValue(name, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Open()
	{
		if (tried)
		{
			return;
		}
		tried = true;
		try
		{
			AssetBundle assetBundle = null;
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets.jamesdungeon.bundle"))
			{
				if (stream == null)
				{
					return;
				}
				byte[] array = new byte[stream.Length];
				int num;
				for (int i = 0; i < array.Length; i += num)
				{
					num = stream.Read(array, i, array.Length - i);
					if (num <= 0)
					{
						break;
					}
				}
				assetBundle = AssetBundle.LoadFromMemory(array);
			}
			string[] allAssetNames;
			if (assetBundle == null)
			{
				foreach (AssetBundle allLoadedAssetBundle in AssetBundle.GetAllLoadedAssetBundles())
				{
					allAssetNames = allLoadedAssetBundle.GetAllAssetNames();
					for (int j = 0; j < allAssetNames.Length; j++)
					{
						if (allAssetNames[j].EndsWith("/piece_cave_new_corridor01.prefab", StringComparison.OrdinalIgnoreCase))
						{
							assetBundle = allLoadedAssetBundle;
							break;
						}
					}
				}
			}
			if (assetBundle == null)
			{
				Host.Log.LogWarning("IT dung pieces: the embedded bundle could not be opened.");
				return;
			}
			int num2 = 0;
			allAssetNames = assetBundle.GetAllAssetNames();
			foreach (string text in allAssetNames)
			{
				if (text.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) && text.IndexOf("/pieces/", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					GameObject gameObject = assetBundle.LoadAsset<GameObject>(text);
					if (!(gameObject == null))
					{
						byName[Path.GetFileNameWithoutExtension(text)] = gameObject;
						PieceShaders.Replace(gameObject);
						num2++;
					}
				}
			}
			PieceShaders.RunMaterialFix();
			Host.Log.LogInfo("IT dung pieces: " + num2 + " piece(s) of the embedded bundle opened (no RavenwoodUnderground needed).");
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung pieces: " + ex);
		}
	}
}
