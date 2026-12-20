using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
public static class Riches_CharacterDrop_GenerateDropList_Patch
{
	public const string ZdoValueKey = "el-rich";

	private const float PlayerScanRange = 100f;

	public static readonly Dictionary<string, float> DefaultRichesTable = new Dictionary<string, float>
	{
		{ "SilverNecklace", 30f },
		{ "Ruby", 20f },
		{ "AmberPearl", 10f },
		{ "Amber", 5f },
		{ "Coins", 1f }
	};

	public static Dictionary<GameObject, int> RichesTable = new Dictionary<GameObject, int>();

	public static KeyValuePair<GameObject, int> LowestCostEntry = new KeyValuePair<GameObject, int>(null, 0);

	public static void UpdateRichesOnEffectSetup()
	{
		if (!SceneManager.GetActiveScene().name.Equals("main"))
		{
			return;
		}
		if (MagicItemEffectDefinitions.AllDefinitions.Count > 0 && MagicItemEffectDefinitions.AllDefinitions.ContainsKey(MagicEffectType.Riches) && MagicItemEffectDefinitions.AllDefinitions[MagicEffectType.Riches].Config != null && MagicItemEffectDefinitions.AllDefinitions[MagicEffectType.Riches].Config.Count > 0)
		{
			Dictionary<string, float> config = MagicItemEffectDefinitions.AllDefinitions[MagicEffectType.Riches].Config;
			if (config.Count > 0)
			{
				UpdateRichesTable(config);
			}
		}
		if (RichesTable.Count == 0)
		{
			UpdateRichesTable(DefaultRichesTable);
		}
	}

	public static void UpdateRichesTable(Dictionary<string, float> config)
	{
		Dictionary<GameObject, int> dictionary = new Dictionary<GameObject, int>();
		LowestCostEntry = new KeyValuePair<GameObject, int>(null, 100);
		foreach (KeyValuePair<string, float> item in config)
		{
			if (ObjectDB.instance.TryGetItemPrefab(item.Key, out var prefab))
			{
				dictionary.Add(prefab, Mathf.RoundToInt(item.Value));
				if (item.Value < (float)LowestCostEntry.Value)
				{
					LowestCostEntry = new KeyValuePair<GameObject, int>(prefab, Mathf.RoundToInt(item.Value));
				}
			}
		}
		if (dictionary.Count == 0)
		{
			EpicLoot.LogWarning("Riches table is empty after update, using default riches table.");
			return;
		}
		RichesTable.Clear();
		RichesTable = dictionary;
	}

	[UsedImplicitly]
	private static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
	{
		if (CreatureLootGate.IsCancelled(__instance))
		{
			return;
		}
		List<Player> list = new List<Player>();
		Player.GetPlayersInRange(__instance.transform.position, 100f, list);
		float num = 0f;
		foreach (Player item in list)
		{
			ZDO zDO = ((Character)item)?.m_nview?.GetZDO();
			if (zDO != null)
			{
				num += zDO.GetFloat("el-rich") * 0.01f;
			}
		}
		if (num <= 0f || (num < 1f && Random.value >= num))
		{
			return;
		}
		float num2 = Random.Range(0f, 1f) * 100f * Mathf.Max(1f, num);
		if (RichesTable.Count == 0)
		{
			UpdateRichesOnEffectSetup();
			if (RichesTable.Count == 0)
			{
				return;
			}
		}
		int index = Random.Range(0, RichesTable.Count);
		float num3 = RichesTable[RichesTable.Keys.ElementAt(index)];
		float num4 = num2 / num3;
		int num5 = ((!(num4 < 1f)) ? Mathf.RoundToInt(num4) : 0);
		GameObject key = RichesTable.Keys.ElementAt(index);
		if (num5 == 0 && LowestCostEntry.Key != null)
		{
			num5 = Mathf.RoundToInt(num2 / (float)LowestCostEntry.Value);
			key = LowestCostEntry.Key;
		}
		if (num5 >= 1)
		{
			__result.Add(new KeyValuePair<GameObject, int>(key, num5));
		}
	}
}
