using System;
using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch]
public static class ContainerInitialLoot
{
	[HarmonyPatch(typeof(Container), "AddDefaultItems")]
	[HarmonyPrefix]
	private static void AddDefaultItems_Prefix(Container __instance)
	{
		if (__instance == null)
		{
			return;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || !component.IsOwner() || ObjectDB.instance == null)
		{
			return;
		}
		string rikoIdFromContainerPrefab = GetRikoIdFromContainerPrefab(Utils.GetPrefabName(__instance.gameObject.name));
		if (string.IsNullOrEmpty(rikoIdFromContainerPrefab) || !LivingContainerConfig.RikoConfigs.TryGetValue(rikoIdFromContainerPrefab, out var value))
		{
			return;
		}
		DropTable defaultItems = __instance.m_defaultItems;
		if (defaultItems == null)
		{
			return;
		}
		string text = value.LootTable?.Value ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		string[] array = text.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		defaultItems.m_drops.Clear();
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text2 = array2[i].Trim();
			if (string.IsNullOrWhiteSpace(text2) || text2.StartsWith("#") || text2.StartsWith("//"))
			{
				continue;
			}
			string[] array3 = text2.Split(',');
			if (array3.Length < 4)
			{
				continue;
			}
			string name = array3[0].Trim();
			if (int.TryParse(array3[1].Trim(), out var result) && int.TryParse(array3[2].Trim(), out var result2) && float.TryParse(array3[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(name);
				if (!(itemPrefab == null))
				{
					DropTable.DropData item = new DropTable.DropData
					{
						m_item = itemPrefab,
						m_stackMin = Mathf.Max(1, result),
						m_stackMax = Mathf.Max(result, result2),
						m_weight = Mathf.Max(0f, result3),
						m_dontScale = false
					};
					defaultItems.m_drops.Add(item);
				}
			}
		}
	}

	private static string GetRikoIdFromContainerPrefab(string containerPrefabName)
	{
		if (string.IsNullOrEmpty(containerPrefabName))
		{
			return string.Empty;
		}
		if (!containerPrefabName.StartsWith("EncounterCreatureRiko") || !containerPrefabName.EndsWith("_DO"))
		{
			return string.Empty;
		}
		return containerPrefabName.Substring("EncounterCreatureRiko".Length, containerPrefabName.Length - "EncounterCreatureRiko".Length - "_DO".Length);
	}
}
