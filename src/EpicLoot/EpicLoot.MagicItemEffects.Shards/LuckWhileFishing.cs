using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class LuckWhileFishing
{
	[HarmonyPatch(typeof(FishingFloat), "Catch")]
	private static class FishingFloat_Catch_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Fish fish, Character owner, ref string __result)
		{
			Player localPlayer = Player.m_localPlayer;
			if (fish == null || localPlayer == null || owner != localPlayer || ObjectDB.instance == null)
			{
				return;
			}
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.LuckWhileFishing, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				if (Random.value < totalActiveMagicEffectValue && TryRollTreasure(totalActiveMagicEffectValue * 100f, out var prefabName, out var amount))
				{
					__result = GrantTreasure(localPlayer, fish, prefabName, amount, __result);
				}
				if (Random.value < totalActiveMagicEffectValue)
				{
					int extra = ((!(Random.Range(0f, 100f) < GetTripleChance())) ? 1 : 2);
					__result = GrantExtraFish(localPlayer, fish, extra, __result);
				}
			}
		}
	}

	public const string TripleChanceKey = "TripleChance";

	public const string RollBaseKey = "RollBase";

	public const string RollPerValueKey = "RollPerValue";

	public const string RollCurveKey = "RollCurve";

	public const string FloorFractionKey = "FloorFraction";

	private static readonly HashSet<string> ReservedConfigKeys = new HashSet<string> { "TripleChance", "RollBase", "RollPerValue", "RollCurve", "FloorFraction" };

	public const float DefaultTripleChance = 20f;

	public const float DefaultRollBase = 40f;

	public const float DefaultRollPerValue = 12f;

	public const float DefaultRollCurve = 2f;

	public const float DefaultFloorFraction = 0.05f;

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "TripleChance", 20f },
		{ "RollBase", 40f },
		{ "RollPerValue", 12f },
		{ "RollCurve", 2f },
		{ "FloorFraction", 0.05f },
		{ "Flint", 5f },
		{ "Coins", 15f },
		{ "Amber", 40f },
		{ "Ruby", 80f },
		{ "Chitin", 100f },
		{ "AmberPearl", 120f },
		{ "CopperScrap", 180f },
		{ "SilverNecklace", 240f },
		{ "IronScrap", 300f },
		{ "SerpentScale", 360f },
		{ "RunestoneEpic", 500f },
		{ "RunestoneLegendary", 640f }
	};

	private static readonly Dictionary<string, Vector2Int> AmountsByPrefab = new Dictionary<string, Vector2Int>
	{
		{
			"Flint",
			new Vector2Int(1, 3)
		},
		{
			"Coins",
			new Vector2Int(5, 50)
		},
		{
			"AmberPearl",
			new Vector2Int(1, 2)
		},
		{
			"SerpentScale",
			new Vector2Int(1, 3)
		}
	};

	private static readonly Vector2Int SingleUnit = new Vector2Int(1, 1);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.LuckWhileFishing, (float value) => new object[2]
		{
			value,
			GetTripleChance()
		});
	}

	public static bool TryRollTreasure(float value, out string prefabName, out int amount)
	{
		prefabName = null;
		amount = 0;
		List<KeyValuePair<string, float>> list = ResolveTable();
		if (list.Count == 0)
		{
			return false;
		}
		float num = EffectConfig.Get(MagicEffectType.LuckWhileFishing, "RollBase", 40f) + value * EffectConfig.Get(MagicEffectType.LuckWhileFishing, "RollPerValue", 12f);
		float p = Mathf.Max(0.01f, EffectConfig.Get(MagicEffectType.LuckWhileFishing, "RollCurve", 2f));
		float num2 = Mathf.Pow(Random.value, p) * num;
		float num3 = num * EffectConfig.Get(MagicEffectType.LuckWhileFishing, "FloorFraction", 0.05f);
		int num4 = -1;
		int num5 = -1;
		for (int i = 0; i < list.Count; i++)
		{
			float value2 = list[i].Value;
			if (!(value2 < num3))
			{
				if (num5 < 0)
				{
					num5 = i;
				}
				if (value2 > num2)
				{
					break;
				}
				num4 = i;
			}
		}
		if (num4 < 0)
		{
			num4 = num5;
		}
		if (num4 < 0)
		{
			return false;
		}
		prefabName = list[num4].Key;
		Vector2Int vector2Int = (AmountsByPrefab.TryGetValue(prefabName, out var value3) ? value3 : SingleUnit);
		amount = Random.Range(vector2Int.x, vector2Int.y + 1);
		return true;
	}

	public static List<KeyValuePair<string, float>> ResolveTable()
	{
		Dictionary<string, float> dictionary = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.LuckWhileFishing);
		if (dictionary == null || dictionary.Count == 0)
		{
			dictionary = DefaultConfig;
		}
		List<KeyValuePair<string, float>> list = new List<KeyValuePair<string, float>>();
		foreach (KeyValuePair<string, float> item in dictionary)
		{
			if (!ReservedConfigKeys.Contains(item.Key) && !(item.Value <= 0f) && !(ObjectDB.instance == null) && ObjectDB.instance.TryGetItemPrefab(item.Key, out var _))
			{
				list.Add(item);
			}
		}
		list.Sort((KeyValuePair<string, float> a, KeyValuePair<string, float> b) => a.Value.CompareTo(b.Value));
		return list;
	}

	public static float GetTripleChance()
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.LuckWhileFishing);
		if (effectConfig != null && effectConfig.TryGetValue("TripleChance", out var value))
		{
			return Mathf.Clamp(value, 0f, 100f);
		}
		return 20f;
	}

	private static string GrantTreasure(Player player, Fish fish, string prefabName, int amount, string message)
	{
		if (!ObjectDB.instance.TryGetItemPrefab(prefabName, out var prefab) || !prefab.TryGetComponent<ItemDrop>(out var component))
		{
			return message;
		}
		AddOrSpill(player, fish.transform.position, prefab, prefabName, amount, 1, 0);
		return $"{message} & {amount}x {component.m_itemData.m_shared.m_name}";
	}

	private static string GrantExtraFish(Player player, Fish fish, int extra, string message)
	{
		if (!fish.TryGetComponent<ItemDrop>(out var component))
		{
			return message;
		}
		ItemDrop.ItemData itemData = component.m_itemData;
		GameObject dropPrefab = itemData.m_dropPrefab;
		if (dropPrefab == null)
		{
			return message;
		}
		AddOrSpill(player, fish.transform.position, dropPrefab, Utils.GetPrefabName(dropPrefab), extra, itemData.m_quality, itemData.m_variant);
		return $"{message} & {extra}x {itemData.m_shared.m_name}";
	}

	private static void AddOrSpill(Player player, Vector3 position, GameObject prefab, string prefabName, int amount, int quality, int variant)
	{
		int num = amount;
		bool flag = false;
		while (num > 0 && player.GetInventory().AddItem(prefabName, 1, quality, variant, 0L, "", cheated: false, pickedUp: true) != null)
		{
			num--;
		}
		if (num <= 0)
		{
			return;
		}
		flag = true;
		while (num > 0)
		{
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			GameObject gameObject = Object.Instantiate(prefab, position + Vector3.up * 0.5f, rotation);
			if (!gameObject.TryGetComponent<ItemDrop>(out var component))
			{
				Object.Destroy(gameObject);
				return;
			}
			ItemDrop.OnCreateNew(component);
			component.SetQuality(quality);
			component.m_itemData.m_variant = variant;
			int num2 = Mathf.Max(1, Mathf.Min(num, component.m_itemData.m_shared.m_maxStackSize));
			component.SetStack(num2);
			num -= num2;
		}
		if (flag)
		{
			player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$inventory_full"));
		}
	}
}
