using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class LuckyLoot
{
	[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
	public static class LuckyLoot_CharacterDrop_GenerateDropList_Patch
	{
		[HarmonyPriority(0)]
		[UsedImplicitly]
		private static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
		{
			ClearStaleLatch();
			if (!(__instance == null) && __result != null && !(__instance.m_character == null) && !__instance.m_character.IsTamed() && !CreatureLootGate.IsCancelled(__instance))
			{
				float num = BestNearbyValue(__instance.m_character.transform.position);
				if (!(num <= 0f) && !(Random.value >= num * 0.01f))
				{
					int num2 = Multiplier(num);
					MultiplyDropList(__instance, __result, num2);
					_pendingOwner = __instance;
					_pendingRolls = Random.Range(Mathf.RoundToInt(GetBonusRollsMin()), Mathf.RoundToInt(GetBonusRollsMax()) + 1);
					_pendingStamp = Time.time;
					EpicLoot.Log($"Lucky Loot proc on {__instance.m_character.name}: {num2}x drops, " + $"{_pendingRolls} bonus magic item rolls (value {num}).");
				}
			}
		}
	}

	public const float DefaultBonusRollsMin = 1f;

	public const float DefaultBonusRollsMax = 6f;

	public const int DefaultMaxMultiplier = 10;

	public const int DefaultMaxUnitsPerEntry = 100;

	public const int DefaultMaxAddedUnitsPerDeath = 300;

	private const string BonusRollsMinKey = "BonusRollsMin";

	private const string BonusRollsMaxKey = "BonusRollsMax";

	private const string MaxMultiplierKey = "MaxMultiplier";

	private const string MaxUnitsPerEntryKey = "MaxUnitsPerEntry";

	private const string MaxAddedUnitsPerDeathKey = "MaxAddedUnitsPerDeath";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "BonusRollsMin", 1f },
		{ "BonusRollsMax", 6f },
		{ "MaxMultiplier", 10f },
		{ "MaxUnitsPerEntry", 100f },
		{ "MaxAddedUnitsPerDeath", 300f }
	};

	private const float PlayerScanRange = 100f;

	private const float LatchLifetimeSeconds = 5f;

	public const string ZdoValueKey = "el-lky";

	public const string ZdoBonusRollsKey = "el-lky-rolls";

	private static CharacterDrop _pendingOwner;

	private static int _pendingRolls;

	private static float _pendingStamp;

	private static int GetMaxMultiplier()
	{
		return Mathf.Max(1, Mathf.RoundToInt(GetConfigValue("MaxMultiplier", 10f)));
	}

	private static int GetMaxUnitsPerEntry()
	{
		return Mathf.Max(1, Mathf.RoundToInt(GetConfigValue("MaxUnitsPerEntry", 100f)));
	}

	private static int GetMaxAddedUnitsPerDeath()
	{
		return Mathf.Max(1, Mathf.RoundToInt(GetConfigValue("MaxAddedUnitsPerDeath", 300f)));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.LuckyLoot, (float value) => new object[4]
		{
			value,
			(float)Multiplier(value),
			GetBonusRollsMin(),
			GetBonusRollsMax()
		});
	}

	private static int Multiplier(float value)
	{
		return Mathf.Clamp(1 + Mathf.RoundToInt(value * 0.5f), 1, GetMaxMultiplier());
	}

	private static float BestNearbyValue(Vector3 position)
	{
		List<Player> list = new List<Player>();
		Player.GetPlayersInRange(position, 100f, list);
		float num = 0f;
		foreach (Player item in list)
		{
			ZDO zDO = ((Character)item)?.m_nview?.GetZDO();
			if (zDO != null)
			{
				float num2 = zDO.GetFloat("el-lky");
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		return num;
	}

	private static void MultiplyDropList(CharacterDrop characterDrop, List<KeyValuePair<GameObject, int>> dropList, int multiplier)
	{
		if (multiplier <= 1)
		{
			return;
		}
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
		{
			if (drop != null && drop.m_onePerPlayer && drop.m_prefab != null)
			{
				hashSet.Add(drop.m_prefab);
			}
		}
		int maxAddedUnitsPerDeath = GetMaxAddedUnitsPerDeath();
		int maxUnitsPerEntry = GetMaxUnitsPerEntry();
		int num = 0;
		for (int i = 0; i < dropList.Count; i++)
		{
			if (num >= maxAddedUnitsPerDeath)
			{
				break;
			}
			GameObject key = dropList[i].Key;
			if (!(key == null) && !(key.GetComponent<ItemDrop>() == null) && !hashSet.Contains(key) && !IsProtected(key))
			{
				int value = dropList[i].Value;
				int num2 = Mathf.Min(value * multiplier, maxUnitsPerEntry, value + (maxAddedUnitsPerDeath - num));
				if (num2 > value)
				{
					num += num2 - value;
					dropList[i] = new KeyValuePair<GameObject, int>(key, num2);
				}
			}
		}
	}

	private static bool IsProtected(GameObject prefab)
	{
		if (prefab.name.Equals("Wishbone") || prefab.name.Equals("CryptKey"))
		{
			return true;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component?.m_itemData?.m_shared != null)
		{
			return component.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy;
		}
		return false;
	}

	public static int ConsumePendingRolls(CharacterDrop drop)
	{
		ClearStaleLatch();
		if (drop == null || _pendingOwner != drop)
		{
			return 0;
		}
		int pendingRolls = _pendingRolls;
		_pendingOwner = null;
		_pendingRolls = 0;
		return pendingRolls;
	}

	private static void ClearStaleLatch()
	{
		if (_pendingOwner != null && Time.time - _pendingStamp > 5f)
		{
			_pendingOwner = null;
			_pendingRolls = 0;
		}
	}

	public static void RollBonusEpicLootDrops(string characterName, int level, Vector3 dropPoint, int extraRolls)
	{
		if (extraRolls > 0 && !string.IsNullOrEmpty(characterName))
		{
			EpicLoot.Log($"Lucky Loot: rolling {extraRolls} bonus magic item drops for {characterName}.");
			for (int i = 0; i < extraRolls; i++)
			{
				EpicLootDropsHelper.OnCharacterDeath(characterName, level, dropPoint, allowBonusRolls: false);
			}
		}
	}

	private static float GetBonusRollsMin()
	{
		return GetConfigValue("BonusRollsMin", 1f);
	}

	private static float GetBonusRollsMax()
	{
		return Mathf.Max(GetBonusRollsMin(), GetConfigValue("BonusRollsMax", 6f));
	}

	private static float GetConfigValue(string key, float fallback)
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(MagicEffectType.LuckyLoot);
		if (effectConfig != null && effectConfig.TryGetValue(key, out var value))
		{
			return Mathf.Max(0f, value);
		}
		return fallback;
	}
}
