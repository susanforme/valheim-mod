using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class ModResourceLoader
{
	public AssetBundle assetBundle;

	public readonly List<GameObject> itemPrefabs = new List<GameObject>();

	public readonly List<GameObject> otherPrefabs = new List<GameObject>();

	public static List<Sprite> skillIcons = new List<Sprite>();

	public void loadAssets()
	{
		assetBundle = GetAssetBundleFromResources("balrondextraskills");
		if (assetBundle == null)
		{
			AllInOnePlugin.Log.LogWarning(AllInOnePlugin.PluginName + " AssetBundle not found (embedded resource endswith 'BalrondExtraSkills').");
			return;
		}
		string basePath = "Assets/Custom/BalrondExtraSkills/";
		LoadSkillIcons();
		loadItems(basePath);
		loadOther(basePath);
	}

	public void AddPrefabsToZnetScene(ZNetScene zNetScene)
	{
		if (!(zNetScene == null))
		{
			validateAddedPrefabs(itemPrefabs, zNetScene);
			validateAddedPrefabs(otherPrefabs, zNetScene);
		}
	}

	public void AddItemsToObjectDB(ObjectDB db)
	{
		if (db == null || db.m_items == null)
		{
			return;
		}
		for (int i = 0; i < itemPrefabs.Count; i++)
		{
			GameObject go = itemPrefabs[i];
			if (!(go == null) && !(db.m_items.Find((GameObject x) => x != null && x.name == go.name) != null))
			{
				db.m_items.Add(go);
			}
		}
	}

	private void loadItems(string basePath)
	{
		string mainPath = basePath + "Items/";
		string[] nameList = new string[0];
		addNewPrefabToCollection(nameList, mainPath, itemPrefabs, "item", requireZNetView: false);
	}

	private void loadOther(string basePath)
	{
		string mainPath = basePath + "Other/";
		string[] nameList = new string[0];
		addNewPrefabToCollection(nameList, mainPath, otherPrefabs, "other", requireZNetView: false);
	}

	private void validateAddedPrefabs(List<GameObject> list, ZNetScene zNetScene)
	{
		if (list == null || zNetScene == null)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			GameObject gameObject = list[i];
			if (gameObject == null)
			{
				continue;
			}
			int num = SkillHash.StableHash(gameObject.name);
			bool flag = false;
			if (zNetScene.m_prefabs != null)
			{
				for (int j = 0; j < zNetScene.m_prefabs.Count; j++)
				{
					GameObject gameObject2 = zNetScene.m_prefabs[j];
					if (gameObject2 != null && (gameObject2.name == gameObject.name || SkillHash.StableHash(gameObject2.name) == num))
					{
						flag = true;
						break;
					}
				}
			}
			if (flag)
			{
				AllInOnePlugin.Log.LogWarning(AllInOnePlugin.PluginName + " duplicate ZNetScene prefab skipped: " + gameObject.name);
			}
			else if (zNetScene.m_prefabs != null)
			{
				zNetScene.m_prefabs.Add(gameObject);
			}
		}
	}

	private void addNewPrefabToCollection(string[] nameList, string mainPath, List<GameObject> prefabList, string typeName, bool requireZNetView)
	{
		if (assetBundle == null || nameList == null || nameList.Length == 0)
		{
			return;
		}
		foreach (string text in nameList)
		{
			if (!string.IsNullOrEmpty(text))
			{
				GameObject gameObject = assetBundle.LoadAsset<GameObject>(mainPath + text + ".prefab");
				if (gameObject == null)
				{
					AllInOnePlugin.Log.LogWarning("Could not find " + typeName + " with name: " + text + " at " + mainPath);
				}
				else if (requireZNetView && gameObject.GetComponent<ZNetView>() == null)
				{
					AllInOnePlugin.Log.LogWarning("Prefab has no ZNetView (skipped): " + text);
				}
				else
				{
					ShaderReplacment.Replace(gameObject);
					prefabList.Add(gameObject);
				}
			}
		}
	}

	public void LoadSkillIcons()
	{
		skillIcons.Clear();
		if (assetBundle == null)
		{
			return;
		}
		try
		{
			Sprite[] array = assetBundle.LoadAllAssets<Sprite>();
			if (array == null || array.Length == 0)
			{
				AllInOnePlugin.Log.LogWarning(AllInOnePlugin.PluginName + " No Sprite assets found in assetbundle.");
				return;
			}
			foreach (Sprite sprite in array)
			{
				if (!(sprite == null))
				{
					skillIcons.Add(sprite);
				}
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning(AllInOnePlugin.PluginName + " LoadSkillIcons failed: " + ex);
		}
	}

	public static Sprite GetSkillIconByName(string iconName)
	{
		if (string.IsNullOrEmpty(iconName))
		{
			return null;
		}
		for (int i = 0; i < skillIcons.Count; i++)
		{
			Sprite sprite = skillIcons[i];
			if (sprite != null && sprite.name == iconName)
			{
				return sprite;
			}
		}
		return null;
	}

	private static AssetBundle GetAssetBundleFromResources(string filenameSuffix)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = null;
		string[] manifestResourceNames = AllInOne.CommunityPatch.PackAssets.ResourcesFor(executingAssembly);
		foreach (string text2 in manifestResourceNames)
		{
			if (text2.EndsWith(filenameSuffix, StringComparison.OrdinalIgnoreCase))
			{
				text = text2;
				break;
			}
		}
		if (text == null)
		{
			return null;
		}
		using Stream stream = executingAssembly.GetManifestResourceStream(text);
		if (stream == null)
		{
			return null;
		}
		return AssetBundle.LoadFromStream(stream);
	}
}
