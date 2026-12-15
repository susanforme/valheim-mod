using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class EpicEquipmentRewards
{
	internal const int Version = 1;
	private static Type roller;
	private static Type rarityType;
	private static Type magicType;
	private static Type extensions;
	private static Type gateHelper;
	private static Type itemInfo;
	private static MethodInfo roll;
	private static MethodInfo save;
	private static MethodInfo flush;
	private static MethodInfo getMagic;
	private static FieldInfo config;
	private static float nextResolve;
	internal static bool Ready()
	{
		if (roller == null)
		{
			if (Time.unscaledTime < nextResolve)
			{
				return false;
			}
			nextResolve = Time.unscaledTime + 5f;
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "EpicLoot");
			if (assembly == null)
			{
				return false;
			}
			roller = assembly.GetType("EpicLoot.LootRoller");
			rarityType = assembly.GetType("EpicLoot.ItemRarity");
			magicType = assembly.GetType("EpicLoot.MagicItem");
			extensions = assembly.GetType("EpicLoot.ItemDataExtensions");
			gateHelper = assembly.GetType("EpicLoot.GatedItemType.GatedItemTypeHelper");
			itemInfo = assembly.GetType("EpicLoot.Data.ItemInfo");
			roll = ((roller == null || rarityType == null) ? null : AccessTools.Method(roller, "RollMagicItem", new Type[4]
			{
				rarityType,
				typeof(ItemDrop.ItemData),
				typeof(float),
				typeof(float)
			}));
			save = ((extensions == null || magicType == null) ? null : AccessTools.Method(extensions, "SaveMagicItem", new Type[2]
			{
				typeof(ItemDrop.ItemData),
				magicType
			}));
			getMagic = ((extensions == null) ? null : AccessTools.Method(extensions, "GetMagicItem", new Type[1] { typeof(ItemDrop.ItemData) }));
			flush = ((itemInfo == null) ? null : AccessTools.Method(itemInfo, "SaveItem", new Type[1] { typeof(ItemDrop.ItemData) }));
			config = ((gateHelper == null) ? null : AccessTools.Field(gateHelper, "GatedConfig"));
		}
		if ((bool)ObjectDB.instance && roll != null && save != null && getMagic != null && flush != null && config?.GetValue(null) != null)
		{
			return AccessTools.Field(roller, "Config")?.GetValue(null) != null;
		}
		return false;
	}

	private static GameObject[] Pool(int stage)
	{
		Expedition.Require(stage >= 0 && stage < StageCatalog.Stages.Length, "⟦dr_error_105⟧");
		string key = StageCatalog.WorldDefeatKeys[stage];
		object value = config.GetValue(null);
		IEnumerable obj = AccessTools.Field(value.GetType(), "ItemInfo").GetValue(value) as IEnumerable;
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (object item2 in obj)
		{
			switch (AccessTools.Field(item2.GetType(), "Type").GetValue(item2) as string)
			{
			case "Tools":
			case "Torches":
			case "Pickaxes":
			case "Utility":
			case "Trinket":
				continue;
			}
			if (!(AccessTools.Field(item2.GetType(), "ItemsByBoss").GetValue(item2) is IDictionary dictionary) || !dictionary.Contains(key))
			{
				continue;
			}
			foreach (string item3 in (IEnumerable)dictionary[key])
			{
				hashSet.Add(item3);
			}
		}
		HashSet<string> allowed = new HashSet<string> { "OneHandedWeapon", "TwoHandedWeapon", "TwoHandedWeaponLeft", "Bow", "Crossbow", "Shield", "Helmet", "Chest", "Legs", "Shoulder" };
		GameObject[] array = (from n in hashSet.OrderBy((string n) => n, StringComparer.Ordinal)
			select ObjectDB.instance.GetItemPrefab(n) into p
			where (bool)p && (bool)p.GetComponent<ItemDrop>() && allowed.Contains(p.GetComponent<ItemDrop>().m_itemData.m_shared.m_itemType.ToString())
			select p).ToArray();
		Expedition.Require(array.Length != 0, "⟦dr_text_035⟧" + StageCatalog.Stages[stage].NameRu + "⟦dr_text_036⟧");
		return array;
	}

	internal static ItemPayload ShopItem(int stage, string product)
	{
		Expedition.Require(Ready(), "⟦dr_text_037⟧");
		GameObject[] array = Pool(stage).Where((GameObject p) =>
		{
			string text = p.GetComponent<ItemDrop>().m_itemData.m_shared.m_itemType.ToString();
			int num;
			switch (text)
			{
			default:
				num = ((text == "Shoulder") ? 1 : 0);
				break;
			case "Helmet":
			case "Chest":
			case "Legs":
				num = 1;
				break;
			}
			bool flag = (byte)num != 0;
			return (!(product == "armor")) ? (!flag) : flag;
		}).ToArray();
		Expedition.Require(array.Length != 0, "⟦dr_shop_unavailable⟧");
		int hashCode = Guid.NewGuid().GetHashCode();
		System.Random random = new System.Random(hashCode);
		string value = (new string[4] { "Epic", "Legendary", "Mythic", "Ancient" })[random.Next(4)];
		object obj = Enum.Parse(rarityType, value);
		GameObject gameObject = array[random.Next(array.Length)];
		ItemDrop.ItemData itemData = gameObject.GetComponent<ItemDrop>().m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		itemData.m_stack = 1;
		itemData.m_equipped = false;
		itemData.m_quality = 1;
		itemData.m_durability = itemData.GetMaxDurability();
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			UnityEngine.Random.InitState(hashCode);
			object obj2 = roll.Invoke(null, new object[4] { obj, itemData, 1f, 1f });
			Expedition.Require(obj2 != null && AccessTools.Field(magicType, "Rarity").GetValue(obj2).Equals(obj), "⟦dr_error_106⟧");
			save.Invoke(null, new object[2] { itemData, obj2 });
			flush.Invoke(null, new object[1] { itemData });
			ItemPayload itemPayload = NativeItems.Encode(itemData);
			object obj3 = getMagic.Invoke(null, new object[1] { NativeItems.Decode(itemPayload) });
			Expedition.Require(obj3 != null && AccessTools.Field(magicType, "Rarity").GetValue(obj3).Equals(obj), "⟦dr_error_107⟧");
			return itemPayload;
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	internal static List<ItemPayload> Generate(RunState run, PersonalReward reward)
	{
		Expedition.Require(Ready(), "⟦dr_text_037⟧");
		MethodInfo methodInfo = AccessTools.Method(roller, "AnyItemSpawnCheatsActive");
		Expedition.Require(methodInfo == null || !(bool)methodInfo.Invoke(null, null), "⟦dr_text_038⟧");
		int stableHashCode = ("dreadrifts-equipment-v1:" + run.Id + ":" + reward.Id).GetStableHashCode();
		System.Random random = new System.Random(stableHashCode);
		Difficulty difficulty = (reward.DifficultyRecorded ? reward.Difficulty : run.Difficulty);
		List<string> list = new List<string>();
		if (difficulty == Difficulty.Infernal)
		{
			list.Add("Legendary");
			if (random.Next(100) < 80)
			{
				list.Add("Mythic");
			}
			if (random.Next(100) < 50)
			{
				list.Add("Ancient");
			}
		}
		else
		{
			list.Add("Epic");
			if (random.Next(100) < ((difficulty == Difficulty.Easy) ? 5 : 50))
			{
				list.Add("Legendary");
			}
			if (random.Next(100) < ((difficulty == Difficulty.Easy) ? 1 : 15))
			{
				list.Add("Mythic");
			}
		}
		GameObject[] array = Pool(reward.Stage);
		List<ItemPayload> list2 = new List<ItemPayload>();
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			UnityEngine.Random.InitState(stableHashCode);
			foreach (string item in list)
			{
				object obj = Enum.Parse(rarityType, item);
				GameObject gameObject = array[random.Next(array.Length)];
				ItemDrop.ItemData itemData = gameObject.GetComponent<ItemDrop>().m_itemData.Clone();
				itemData.m_dropPrefab = gameObject;
				itemData.m_stack = 1;
				itemData.m_equipped = false;
				itemData.m_quality = 1;
				itemData.m_durability = itemData.GetMaxDurability();
				object obj2 = roll.Invoke(null, new object[4] { obj, itemData, 1f, 1f });
				Expedition.Require(obj2 != null && AccessTools.Field(magicType, "Rarity").GetValue(obj2).Equals(obj), "⟦dr_error_106⟧");
				save.Invoke(null, new object[2] { itemData, obj2 });
				flush.Invoke(null, new object[1] { itemData });
				ItemPayload itemPayload = NativeItems.Encode(itemData);
				object obj3 = getMagic.Invoke(null, new object[1] { NativeItems.Decode(itemPayload) });
				Expedition.Require(obj3 != null && AccessTools.Field(magicType, "Rarity").GetValue(obj3).Equals(obj), "⟦dr_error_107⟧");
				list2.Add(itemPayload);
			}
			return list2;
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}
}
