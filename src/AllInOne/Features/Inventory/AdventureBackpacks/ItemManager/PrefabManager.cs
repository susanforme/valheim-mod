using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Vapok.ItemManager;

internal static class PrefabManager
{
	private struct BundleId
	{
		public string assetBundleFileName;

		public string folderName;
	}

	public static bool Initalized;

	private static readonly Dictionary<BundleId, AssetBundle> bundleCache;

	private static readonly List<GameObject> prefabs;

	private static readonly List<GameObject> ZnetOnlyPrefabs;

	internal static readonly Dictionary<GameObject, Tuple<Trader, global::Trader.TradeItem>> CustomTradeItems;

	static PrefabManager()
	{
		Initalized = false;
		bundleCache = new Dictionary<BundleId, AssetBundle>();
		prefabs = new List<GameObject>();
		ZnetOnlyPrefabs = new List<GameObject>();
		CustomTradeItems = new Dictionary<GameObject, Tuple<Trader, global::Trader.TradeItem>>();
		Harmony harmony = new Harmony("vapok.common.ItemManager");
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "CopyOtherDB"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PrefabManager), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PrefabManager), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "CopyOtherDB"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(FejdStartup), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_FejdStartup")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_ZNetSceneAwake")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PrefabManager), "Patch_ZNetSceneAwake")));
		MethodInfo methodInfo = AccessTools.DeclaredMethod(typeof(InventoryGui), "UpdateRecipe");
		if (methodInfo != null)
		{
			Patches patchInfo = Harmony.GetPatchInfo(methodInfo);
			if (patchInfo == null || !patchInfo.Transpilers.Any((Patch p) => p.owner == harmony.Id || p.owner == "org.bepinex.helpers.ItemManager"))
			{
				harmony.Patch(methodInfo, null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Transpile_InventoryGui")));
			}
		}
		MethodInfo methodInfo2 = AccessTools.DeclaredMethod(typeof(InventoryGui), "SetupRequirementList");
		if (methodInfo2 != null)
		{
			Patches patchInfo2 = Harmony.GetPatchInfo(methodInfo2);
			if (patchInfo2 == null || !patchInfo2.Transpilers.Any((Patch p) => p.owner == harmony.Id || p.owner == "org.bepinex.helpers.ItemManager"))
			{
				harmony.Patch(methodInfo2, null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Transpile_SetupRequirementList")));
			}
		}
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Piece.Requirement), "GetAmount"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_RequirementGetAmount")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Player), "GetAvailableRecipes"), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_GetAvailableRecipesPrefix")), null, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_GetAvailableRecipesFinalizer")), null);
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Recipe), "GetRequiredStationLevel"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_MaximumRequiredStationLevel")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Smelter), "OnAddFuel"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_OnAddSmelterInput")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(Smelter), "OnAddOre"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_OnAddSmelterInput")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(global::Trader), "GetAvailableItems"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Item), "Patch_TraderGetAvailableItems")));
	}

	public static AssetBundle? RegisterAssetBundle(string assetBundleFileName, string folderName = "assets")
	{
		BundleId key = new BundleId
		{
			assetBundleFileName = assetBundleFileName,
			folderName = folderName
		};
		if (!bundleCache.TryGetValue(key, out AssetBundle value) || value == null)
		{
			AssetBundle assetBundle = Resources.FindObjectsOfTypeAll<AssetBundle>().FirstOrDefault((AssetBundle a) => a != null && a.name == assetBundleFileName);
			if (assetBundle != null)
			{
				value = assetBundle;
			}
			else
			{
				Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AdventureBackpacks." + folderName + "." + assetBundleFileName);
				if (manifestResourceStream != null)
				{
					value = AssetBundle.LoadFromStream(manifestResourceStream);
				}
			}
			if (value != null)
			{
				bundleCache[key] = value;
			}
		}
		return value;
	}

	public static GameObject? RegisterPrefab(string assetBundleFileName, string prefabName, string folderName = "assets")
	{
		AssetBundle assetBundle = RegisterAssetBundle(assetBundleFileName, folderName);
		if (!(assetBundle != null))
		{
			return null;
		}
		return RegisterPrefab(assetBundle, prefabName);
	}

	public static GameObject? RegisterPrefab(AssetBundle? assets, string prefabName, bool addToObjectDb = false)
	{
		if (!(assets != null))
		{
			return null;
		}
		return RegisterPrefab(assets.LoadAsset<GameObject>(prefabName), addToObjectDb);
	}

	public static GameObject? RegisterPrefab(GameObject? prefab, bool addToObjectDb = false)
	{
		if (prefab == null)
		{
			return null;
		}
		if (addToObjectDb)
		{
			prefabs.Add(prefab);
		}
		else
		{
			ZnetOnlyPrefabs.Add(prefab);
		}
		return prefab;
	}

	public static void AddItemToTrader(GameObject prefab, Trader trader, uint price, uint stack = 1u, string? requiredGlobalKey = null)
	{
		CustomTradeItems[prefab] = new Tuple<Trader, global::Trader.TradeItem>(trader, new global::Trader.TradeItem
		{
			m_prefab = prefab.GetComponent<ItemDrop>(),
			m_price = (int)price,
			m_stack = (int)stack,
			m_requiredGlobalKey = (requiredGlobalKey ?? "")
		});
	}

	public static void RemoveItemFromTrader(GameObject prefab)
	{
		CustomTradeItems.Remove(prefab);
	}

	[HarmonyPriority(700)]
	private static void Patch_ObjectDBInit(ObjectDB __instance)
	{
		foreach (GameObject prefab in prefabs)
		{
			if (!(prefab == null))
			{
				if (!__instance.m_items.Contains(prefab))
				{
					__instance.m_items.Add(prefab);
				}
				ItemDrop component = prefab.GetComponent<ItemDrop>();
				if (component != null)
				{
					ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
					RegisterStatusEffect(shared.m_attackStatusEffect);
					RegisterStatusEffect(shared.m_consumeStatusEffect);
					RegisterStatusEffect(shared.m_equipStatusEffect);
					RegisterStatusEffect(shared.m_setStatusEffect);
				}
			}
		}
		__instance.UpdateRegisters();
		void RegisterStatusEffect(StatusEffect? statusEffect)
		{
			if (statusEffect != null && !__instance.GetStatusEffect(statusEffect.name.GetStableHashCode()))
			{
				__instance.m_StatusEffects.Add(statusEffect);
			}
		}
	}

	[HarmonyPriority(700)]
	private static void Patch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (GameObject item in prefabs.Concat(ZnetOnlyPrefabs))
		{
			if (item != null && !__instance.m_prefabs.Contains(item))
			{
				__instance.m_prefabs.Add(item);
			}
			else if (item != null)
			{
				Debug.LogWarning("ZNetScene already contains " + item.name + " it cannot be added twice.");
			}
		}
	}
}
