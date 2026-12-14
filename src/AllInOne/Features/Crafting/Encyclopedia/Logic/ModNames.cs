using System.Collections.Generic;
using BepInEx;
using Jotunn.Utils;

namespace VNEI.Logic;

public class ModNames
{
	private static readonly Dictionary<string, BepInPlugin> SourceMod = new Dictionary<string, BepInPlugin>();

	internal static void Reset() => SourceMod.Clear();

	public static void IndexModNames()
	{
		foreach (IModPrefab prefab in ModQuery.GetPrefabs())
		{
			if (prefab != null && (bool)prefab.Prefab)
			{
				SetModOfPrefab(prefab.Prefab.name, prefab.SourceMod);
			}
		}
	}

	public static void SetModOfPrefab(string prefabName, BepInPlugin mod)
	{
		if (!SourceMod.ContainsKey(prefabName))
		{
			SourceMod[prefabName] = mod;
		}
	}

	public static BepInPlugin GetModByPrefabName(string name)
	{
		if (SourceMod.TryGetValue(name, out var value))
		{
			return value;
		}
		return null;
	}
}
