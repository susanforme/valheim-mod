using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestItemPurge
{
	private struct Span
	{
		internal string Owner;

		internal string Prefab;

		internal long From;

		internal long To;
	}

	private const string Stamp = "it_qs";

	private const string Key = "itdead";

	private const string TakenVar = "taken";

	internal const string World = "it_w";

	private static float nextSweep;

	private static readonly Dictionary<QuestDef, HashSet<string>> itemsOf = new Dictionary<QuestDef, HashSet<string>>();

	private static HashSet<string> rewardOnly;

	private static int declaredItems = -1;

	private static readonly AccessTools.FieldRef<ZoneSystem, HashSet<string>> WorldKeys = AccessTools.FieldRefAccess<ZoneSystem, HashSet<string>>("m_globalKeys");

	private static readonly List<Span> spansKept = new List<Span>();

	private static ZoneSystem spansOf;

	private static int spansCount;

	private static int spansSum;

	private static readonly Dictionary<Container, uint> looked = new Dictionary<Container, uint>();

	private static readonly AccessTools.FieldRef<Container, uint> ContentsOf = AccessTools.FieldRefAccess<Container, uint>("m_lastRevision");

	private static int lookedLimit = 256;

	private static readonly HashSet<ItemDrop> lookedDrops = new HashSet<ItemDrop>();

	private static readonly FieldInfo Drops = AccessTools.Field(typeof(ItemDrop), "s_instances");

	private static long Now()
	{
		if (!(ZNet.instance != null))
		{
			return 0L;
		}
		return (long)ZNet.instance.GetTimeSeconds();
	}

	private static void Fresh()
	{
		int num = ItemKit.Declared.Count();
		if (num != declaredItems)
		{
			declaredItems = num;
			itemsOf.Clear();
			rewardOnly = null;
		}
	}

	private static HashSet<string> ItemsOf(QuestDef q)
	{
		Fresh();
		if (itemsOf.TryGetValue(q, out HashSet<string> value))
		{
			return value;
		}
		HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (RewardDef item in q.GiveOnAccept)
		{
			Add(item.Prefab);
		}
		if (q.Id == "hrothgar_04_firewood")
		{
			QuestHideout.Treasure[] treasures = QuestHideout.Treasures;
			for (int i = 0; i < treasures.Length; i++)
			{
				Add(treasures[i].Item);
			}
		}
		if (q.Id == "hrothgar_05_a_thief_dresses_warm")
		{
			Add("IT_MerchantBanner");
		}
		foreach (ObjectiveDef objective in q.Objectives)
		{
			Add(objective.GiveItem);
			if (objective.Kind == ObjectiveKind.Pickup || objective.Kind == ObjectiveKind.Collect)
			{
				Add(objective.Item);
			}
		}
		return itemsOf[q] = set;
		void Add(string prefab)
		{
			if (!string.IsNullOrEmpty(prefab) && ((ItemKit.BelongsToQuests(prefab) && ItemKit.TryDeclared(prefab, out var role) && role != ItemRole.Loot) || prefab.StartsWith("ImmersiveTrader_", StringComparison.Ordinal)))
			{
				set.Add(prefab);
			}
		}
	}

	internal static void Taken(QuestDef q)
	{
		QuestProgress.SetVar(q, "taken", Now().ToString(CultureInfo.InvariantCulture));
	}

	internal static void Mark(ItemDrop.ItemData item, Player owner)
	{
		if (item != null && !(owner == null) && item.m_customData != null)
		{
			item.m_customData["it_qs"] = owner.GetPlayerID().ToString(CultureInfo.InvariantCulture) + "|" + Now().ToString(CultureInfo.InvariantCulture);
			if (ZNet.World != null)
			{
				item.m_customData["it_w"] = QuestProgress.Tag;
			}
		}
	}

	internal static string WorldOf(Player player, string prefab)
	{
		string tag = QuestProgress.Tag;
		Dictionary<string, string> dictionary = ((player != null) ? player.m_customData : null);
		if (dictionary == null || string.IsNullOrEmpty(prefab))
		{
			return tag;
		}
		string text = null;
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (!ItemsOf(item).Contains(prefab))
			{
				continue;
			}
			if (dictionary.TryGetValue("it.q." + tag + "." + item.Id, out var value) && value == "active")
			{
				return tag;
			}
			if (text != null)
			{
				continue;
			}
			string text2 = "." + item.Id;
			foreach (KeyValuePair<string, string> item2 in dictionary)
			{
				if (item2.Value != "active" || !item2.Key.StartsWith("it.q.", StringComparison.Ordinal) || !item2.Key.EndsWith(text2, StringComparison.Ordinal))
				{
					continue;
				}
				int num = item2.Key.Length - 5 - text2.Length;
				if (num > 0)
				{
					string text3 = item2.Key.Substring(5, num);
					if (text3.IndexOf('.') < 0 && text3 != tag)
					{
						text = text3;
						break;
					}
				}
			}
		}
		return text ?? tag;
	}

	private static void CleanRewards(Inventory inventory)
	{
		int num = 0;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (!Stamped(allItem))
			{
				continue;
			}
			Fresh();
			if (rewardOnly == null)
			{
				HashSet<string> hashSet = new HashSet<string>(from r in QuestCatalog.All.SelectMany((QuestDef q) => q.Rewards)
					select r.Prefab, StringComparer.OrdinalIgnoreCase);
				foreach (QuestDef item in QuestCatalog.All)
				{
					hashSet.ExceptWith(ItemsOf(item));
				}
				rewardOnly = hashSet;
			}
			string text = NameOf(allItem);
			if (text != null && rewardOnly.Contains(text))
			{
				allItem.m_customData.Remove("it_qs");
				allItem.m_customData.Remove("it_w");
				num++;
			}
		}
		if (num > 0)
		{
			Plugin.Instance.LoggerGarden("Quest rewards: the stamp taken off " + num + " stack(s) in the backpack.");
		}
	}

	internal static void Aborted(QuestDef q)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZoneSystem.instance == null)
		{
			return;
		}
		HashSet<string> hashSet = ItemsOf(q);
		if (hashSet.Count == 0)
		{
			return;
		}
		long result = 0L;
		long.TryParse(QuestProgress.Var(q, "taken"), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
		long to = Now();
		string text = localPlayer.GetPlayerID().ToString(CultureInfo.InvariantCulture);
		foreach (string item in hashSet)
		{
			ZoneSystem.instance.SetGlobalKey("itdead_" + text + "_" + to.ToString(CultureInfo.InvariantCulture) + "_" + item + " " + result.ToString(CultureInfo.InvariantCulture));
		}
		int num = 0;
		Inventory inventory = localPlayer.GetInventory();
		foreach (ItemDrop.ItemData item2 in inventory.GetAllItems().ToList())
		{
			string text2 = NameOf(item2);
			if (text2 != null && hashSet.Contains(text2) && ((item2.m_customData != null && item2.m_customData.TryGetValue("it_qs", out var value)) ? Within(value, text, result, to) : ItemKit.BelongsToQuests(text2)))
			{
				localPlayer.UnequipItem(item2, triggerEquipEffects: false);
				inventory.RemoveItem(item2);
				num++;
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + " aborted: " + num + " of its item(s) taken from the backpack; the others (" + string.Join(", ", hashSet) + ") go from chests and the ground wherever they are loaded.");
		nextSweep = Time.unscaledTime + 1f;
	}

	internal static void HandedIn(QuestDef q)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZoneSystem.instance == null)
		{
			return;
		}
		HashSet<string> hashSet = ItemsOf(q);
		if (hashSet.Count == 0)
		{
			return;
		}
		long num = Now() + 1;
		string text = localPlayer.GetPlayerID().ToString(CultureInfo.InvariantCulture);
		foreach (string item in hashSet)
		{
			ZoneSystem.instance.SetGlobalKey("itdead_" + text + "_" + num.ToString(CultureInfo.InvariantCulture) + "_" + item + " 0");
		}
		int num2 = 0;
		Inventory inventory = localPlayer.GetInventory();
		foreach (ItemDrop.ItemData item2 in inventory.GetAllItems().ToList())
		{
			string text2 = NameOf(item2);
			if (text2 != null && hashSet.Contains(text2))
			{
				localPlayer.UnequipItem(item2, triggerEquipEffects: false);
				inventory.RemoveItem(item2);
				num2++;
			}
		}
		ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + " handed in: " + num2 + " of its item(s) left in the backpack taken away; others go from chests and the ground wherever they are loaded.");
		nextSweep = Time.unscaledTime + 1f;
	}

	private static string NameOf(ItemDrop.ItemData item)
	{
		if (!(item?.m_dropPrefab != null))
		{
			return null;
		}
		return item.m_dropPrefab.name;
	}

	private static bool Within(string stamp, string owner, long from, long to)
	{
		string[] array = (stamp ?? "").Split('|');
		if (array.Length == 2 && array[0] == owner && long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && result >= from)
		{
			return result <= to;
		}
		return false;
	}

	private static List<Span> Spans()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return new List<Span>();
		}
		int num = 0;
		int num2 = 0;
		foreach (string item in WorldKeys(instance))
		{
			if (item != null && item.StartsWith("itdead_", StringComparison.Ordinal))
			{
				num++;
				num2 += item.GetHashCode();
			}
		}
		if (instance == spansOf && num == spansCount && num2 == spansSum)
		{
			return spansKept;
		}
		spansOf = instance;
		spansCount = num;
		spansSum = num2;
		spansKept.Clear();
		looked.Clear();
		lookedDrops.Clear();
		foreach (string item2 in WorldKeys(instance))
		{
			if (item2 == null || !item2.StartsWith("itdead_", StringComparison.Ordinal))
			{
				continue;
			}
			int num3 = item2.IndexOf(' ');
			if (num3 >= 0)
			{
				string[] array = item2.Substring(0, num3).Split(new char[1] { '_' }, 4);
				if (array.Length == 4 && long.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				{
					long.TryParse(item2.Substring(num3 + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2);
					spansKept.Add(new Span
					{
						Owner = array[1],
						Prefab = array[3],
						From = result2,
						To = result
					});
				}
			}
		}
		return spansKept;
	}

	private static bool Stamped(ItemDrop.ItemData item)
	{
		if (item?.m_customData != null)
		{
			return item.m_customData.ContainsKey("it_qs");
		}
		return false;
	}

	private static List<ItemDrop.ItemData> DeadIn(Inventory inventory, List<Span> spans)
	{
		List<ItemDrop.ItemData> list = null;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (Stamped(allItem) && Dead(allItem, NameOf(allItem), spans))
			{
				if (list == null)
				{
					list = new List<ItemDrop.ItemData>();
				}
				list.Add(allItem);
			}
		}
		return list;
	}

	private static bool Dead(ItemDrop.ItemData item, string prefab, List<Span> spans)
	{
		if (item?.m_customData == null || prefab == null || !item.m_customData.TryGetValue("it_qs", out var value))
		{
			return false;
		}
		foreach (Span span in spans)
		{
			if (string.Equals(span.Prefab, prefab, StringComparison.OrdinalIgnoreCase) && Within(value, span.Owner, span.From, span.To - 1))
			{
				return true;
			}
		}
		return false;
	}

	internal static List<ItemDrop> Dropped()
	{
		return (Drops?.GetValue(null) as List<ItemDrop>) ?? new List<ItemDrop>();
	}

	internal static void Tick(Player player)
	{
		if (player == null || Time.unscaledTime < nextSweep || ZoneSystem.instance == null)
		{
			return;
		}
		nextSweep = Time.unscaledTime + 4f;
		try
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (QuestDef item in QuestCatalog.All)
			{
				if (QuestProgress.GetState(item) != QuestState.Active)
				{
					continue;
				}
				foreach (string item2 in ItemsOf(item))
				{
					if (ItemKit.BelongsToQuests(item2))
					{
						hashSet.Add(item2);
					}
				}
			}
			Inventory inventory = player.GetInventory();
			if (hashSet.Count > 0)
			{
				foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
				{
					if (allItem.m_customData != null && !allItem.m_customData.ContainsKey("it_qs"))
					{
						string text = NameOf(allItem);
						if (text != null && hashSet.Contains(text))
						{
							Mark(allItem, player);
						}
					}
				}
			}
			CleanRewards(inventory);
			List<Span> list = Spans();
			if (list.Count == 0)
			{
				return;
			}
			int num = 0;
			List<ItemDrop.ItemData> list2 = DeadIn(inventory, list);
			if (list2 != null)
			{
				foreach (ItemDrop.ItemData item3 in list2)
				{
					player.UnequipItem(item3, triggerEquipEffects: false);
					inventory.RemoveItem(item3);
					num++;
				}
			}
			if (looked.Count >= lookedLimit)
			{
				foreach (Container item4 in looked.Keys.Where((Container k) => k == null).ToList())
				{
					looked.Remove(item4);
				}
				lookedLimit = Math.Max(256, looked.Count * 2);
				lookedDrops.RemoveWhere((ItemDrop d) => d == null);
			}
			foreach (Container item5 in Alive<Container>.All())
			{
				uint num2 = ContentsOf(item5);
				if (num2 == uint.MaxValue || (looked.TryGetValue(item5, out var value) && value == num2))
				{
					continue;
				}
				ZNetView componentInParent = item5.GetComponentInParent<ZNetView>();
				if (componentInParent == null || !componentInParent.IsValid() || !componentInParent.IsOwner())
				{
					continue;
				}
				Inventory inventory2 = item5.GetInventory();
				if (inventory2 == null)
				{
					continue;
				}
				List<ItemDrop.ItemData> list3 = DeadIn(inventory2, list);
				if (list3 != null)
				{
					foreach (ItemDrop.ItemData item6 in list3)
					{
						inventory2.RemoveItem(item6);
						num++;
					}
				}
				looked[item5] = ContentsOf(item5);
			}
			if (Drops?.GetValue(null) is List<ItemDrop> list4)
			{
				for (int num3 = list4.Count - 1; num3 >= 0; num3--)
				{
					ItemDrop itemDrop = list4[num3];
					if (!(itemDrop == null) && Stamped(itemDrop.m_itemData) && !lookedDrops.Contains(itemDrop))
					{
						ZNetView component = itemDrop.GetComponent<ZNetView>();
						if (!(component == null) && component.IsValid() && component.IsOwner())
						{
							lookedDrops.Add(itemDrop);
							if (Dead(itemDrop.m_itemData, Utils.GetPrefabName(itemDrop.gameObject), list))
							{
								ZNetScene.instance.Destroy(itemDrop.gameObject);
								num++;
							}
						}
					}
				}
			}
			if (num > 0)
			{
				Plugin.Instance.LoggerGarden("Quest items of aborted runs removed: " + num + ".");
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest item purge: " + ex.Message);
		}
	}
}
