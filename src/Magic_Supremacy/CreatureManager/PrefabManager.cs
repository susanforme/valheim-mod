using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace CreatureManager;

public static class PrefabManager
{
	private static readonly List<GameObject> prefabs;
	static PrefabManager()
	{
		prefabs = new List<GameObject>();
		Harmony harmony = new Harmony("org.bepinex.helpers.CreatureManager");
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PrefabManager), "Patch_ZNetSceneAwake")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Creature.DropList), "AddDropsToCreature")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(SpawnSystem), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Creature), "AddToSpawnSystem")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Creature), "UpdateCreatureAis")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(FejdStartup), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Creature), "Patch_FejdStartup")));
		if (!typeof(Heightmap.Biome).GetCustomAttributes(typeof(FlagsAttribute), inherit: false).Any())
		{
			harmony.Patch(AccessTools.Method(typeof(Heightmap.Biome).GetType(), "GetCustomAttributes", new Type[2]
			{
				typeof(Type),
				typeof(bool)
			}), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PrefabManager), "BiomeIsFlags")));
		}
	}

	private static void BiomeIsFlags(Type __instance, Type attributeType, ref object[] __result)
	{
		if (__instance == typeof(Heightmap.Biome) && attributeType == typeof(FlagsAttribute))
		{
			__result = new object[1]
			{
				new FlagsAttribute()
			};
		}
	}

	public static AssetBundle RegisterAssetBundle(string assetBundleFileName, string folderName = "assets") =>
		ValheimCommon.ItemManager.PrefabManager.RegisterAssetBundle(assetBundleFileName, folderName);

	public static GameObject RegisterPrefab(AssetBundle assets, string prefabName)
	{
		GameObject gameObject = assets.LoadAsset<GameObject>(prefabName);
		prefabs.Add(gameObject);
		return gameObject;
	}

	[HarmonyPriority(700)]
	private static void Patch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (GameObject prefab in prefabs)
		{
			__instance.m_prefabs.Add(prefab);
		}
	}
}
