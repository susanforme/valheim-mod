using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Vapok.Common.Managers.StatusEffects;

internal static class EffectManager
{
	private struct BundleId
	{
		public string assetBundleFileName;

		public string folderName;
	}

	private static bool _initialized;

	private static readonly Dictionary<BundleId, AssetBundle> bundleCache;

	static EffectManager()
	{
		_initialized = false;
		bundleCache = new Dictionary<BundleId, AssetBundle>();
		Harmony harmony = new Harmony("vapok.common.StatusEffectManager");
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ObjectDB), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(EffectManager), "Patch_ObjectDBInit")));
		harmony.Patch(AccessTools.DeclaredMethod(typeof(ZNetScene), "Awake"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(EffectManager), "Patch_ZNetSceneAwake")));
	}

	public static void Init()
	{
		if (!_initialized)
		{
			_initialized = true;
		}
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
				Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AdventureBackpacks" + ((folderName == "") ? "" : ".") + folderName + "." + assetBundleFileName);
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

	public static StatusEffect? RegisterCustomSE(string assetBundleFileName, string customEffectName, string folderName = "assets")
	{
		AssetBundle assetBundle = RegisterAssetBundle(assetBundleFileName, folderName);
		if (!(assetBundle != null))
		{
			return null;
		}
		return RegisterCustomSE(assetBundle, customEffectName);
	}

	public static StatusEffect? RegisterCustomSE(AssetBundle? assets, string customEffectName)
	{
		if (assets == null)
		{
			return null;
		}
		StatusEffect statusEffect = (StatusEffect)assets.LoadAsset<ScriptableObject>(customEffectName);
		if (statusEffect != null)
		{
			CustomSE.CustomSEs.Add(statusEffect);
		}
		return statusEffect;
	}

	public static StatusEffect RegisterCustomSE(StatusEffect customSE, string customEffectName)
	{
		customSE.name = customEffectName;
		CustomSE.CustomSEs.Add(customSE);
		return customSE;
	}

	public static ItemDrop.ItemData AddSEToItem(this ItemDrop.ItemData itemData, CustomSE customSE)
	{
		SE_Item customSE2 = new SE_Item
		{
			Effect = customSE.Effect,
			Type = customSE.Type
		};
		return itemData.AddSEToItem(customSE2);
	}

	private static ItemDrop.ItemData AddSEToItem(this ItemDrop.ItemData itemData, SE_Item customSE)
	{
		switch (customSE.Type)
		{
		case EffectType.Equip:
			itemData.m_shared.m_equipStatusEffect = customSE.Effect;
			break;
		case EffectType.Attack:
			itemData.m_shared.m_attackStatusEffect = customSE.Effect;
			break;
		case EffectType.Consume:
			itemData.m_shared.m_consumeStatusEffect = customSE.Effect;
			break;
		case EffectType.Set:
			itemData.m_shared.m_setSize = 1;
			itemData.m_shared.m_setName = customSE.Effect.name;
			itemData.m_shared.m_setStatusEffect = customSE.Effect;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		return itemData;
	}

	[HarmonyPriority(700)]
	private static void Patch_ObjectDBInit(ObjectDB __instance)
	{
		if (__instance == null || __instance.m_StatusEffects == null || CustomSE.CustomSEs.Count == 0)
		{
			return;
		}
		foreach (StatusEffect customSE in CustomSE.CustomSEs)
		{
			if (!__instance.m_StatusEffects.Contains(customSE))
			{
				__instance.m_StatusEffects.Add(customSE);
			}
		}
		__instance.UpdateRegisters();
	}

	[HarmonyPriority(700)]
	private static void Patch_ZNetSceneAwake(ZNetScene __instance)
	{
		foreach (KeyValuePair<SE_Item, string> addToPrefab in CustomSE.AddToPrefabs)
		{
			try
			{
				GameObject prefab = __instance.GetPrefab(addToPrefab.Value);
				if (!(prefab == null))
				{
					ItemDrop itemDrop = prefab.GetComponent<ItemDrop>();
					if (itemDrop == null)
					{
						itemDrop = prefab.GetComponentInChildren<ItemDrop>();
					}
					Aoe aoe = prefab.GetComponent<Aoe>();
					if (aoe == null)
					{
						aoe = prefab.GetComponentInChildren<Aoe>();
					}
					EffectArea effectArea = prefab.GetComponent<EffectArea>();
					if (effectArea == null)
					{
						effectArea = prefab.GetComponentInChildren<EffectArea>();
					}
					if ((bool)itemDrop)
					{
						itemDrop.m_itemData.AddSEToItem(addToPrefab.Key);
					}
					else if ((bool)aoe)
					{
						aoe.m_statusEffect = addToPrefab.Key.Effect.name;
					}
					else if ((bool)effectArea)
					{
						effectArea.m_statusEffect = addToPrefab.Key.Effect.name;
					}
					else
					{
						LogManager.Log.Warning("The prefab '" + prefab.name + "' does not have an ItemDrop, AOE, or EffectArea component. Cannot add the StatusEffect to the prefab.");
					}
				}
			}
			catch (Exception ex)
			{
				LogManager.Log.Warning("BROKE - " + ex.Message);
			}
		}
	}
}
