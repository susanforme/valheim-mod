using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestProgress
{
	private static string tag;

	private static long tagUid;

	private static string prefix;

	private static string prefixTag;

	private static readonly Dictionary<string, string> idKeys = new Dictionary<string, string>();

	private static readonly Dictionary<(string, string), string> varKeys = new Dictionary<(string, string), string>();

	private static Player migratedFor;

	private static readonly Dictionary<string, KeyValuePair<float, int>> repCache = new Dictionary<string, KeyValuePair<float, int>>();

	private static readonly Dictionary<string, int> chainPos = new Dictionary<string, int>();

	private static readonly Dictionary<string, int> AddedStep = new Dictionary<string, int>
	{
		["mokra_03_who_slept"] = 1,
		["encek_01_man_who_came_back"] = 1,
		["encek_04_name_on_stone"] = 1
	};

	private static string trackedLine;

	private static string[] trackedParts = new string[0];

	internal static int Refusals;

	private static readonly Dictionary<string, string> LanternOf = new Dictionary<string, string>
	{
		["grimvald_q5_ingredients"] = "IT_Ship_lantern_1",
		["ylva_05_what_the_mountain_answered"] = "IT_Ship_lantern_dn_1",
		["ragnar_05_book_at_the_bottom"] = "IT_Ship_lantern_hooded_1"
	};

	internal const string ClanQuest = "troldad_03_clan_remains";

	internal const string RockQuest = "hrothgar_01_eyes_in_the_walls";

	internal const float RoundItselfRadius = 12f;

	internal static string Tag
	{
		get
		{
			try
			{
				World world = ZNet.World;
				if (world != null)
				{
					if (tag == null || tagUid != world.m_uid)
					{
						tagUid = world.m_uid;
						tag = tagUid.ToString("x");
					}
					return tag;
				}
			}
			catch (Exception)
			{
			}
			return "0";
		}
	}

	private static string P
	{
		get
		{
			string text = Tag;
			if (prefix == null || text != prefixTag)
			{
				prefixTag = text;
				prefix = "it.q." + text + ".";
				idKeys.Clear();
				varKeys.Clear();
			}
			return prefix;
		}
	}

	private static Dictionary<string, string> Data => Player.m_localPlayer?.m_customData;

	private static string K(string id)
	{
		string p = P;
		if (!idKeys.TryGetValue(id, out string value))
		{
			value = (idKeys[id] = p + id);
		}
		return value;
	}

	private static string K(string id, string name)
	{
		string p = P;
		if (!varKeys.TryGetValue((id, name), out string value))
		{
			value = (varKeys[(id, name)] = p + id + "." + name);
		}
		return value;
	}

	internal static void MigrateLegacy()
	{
		Dictionary<string, string> data = Data;
		if (data == null || migratedFor == Player.m_localPlayer)
		{
			return;
		}
		migratedFor = Player.m_localPlayer;
		foreach (string item in data.Keys.Where((string k) => k.StartsWith("rnr.")).ToList())
		{
			string key = "it." + item.Substring(4);
			if (!data.ContainsKey(key))
			{
				data[key] = data[item];
			}
			data.Remove(item);
		}
	}

	private static string Get(string key)
	{
		Dictionary<string, string> data = Data;
		if (data == null || !data.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Set(string key, string value)
	{
		Dictionary<string, string> data = Data;
		if (data != null)
		{
			data[key] = value;
		}
	}

	internal static int RepLevel(string trader)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return 0;
		}
		if (repCache.TryGetValue(trader, out var value) && Time.unscaledTime - value.Key < 3f)
		{
			return value.Value;
		}
		int level = TraderReputation.GetLevel(localPlayer, trader);
		repCache[trader] = new KeyValuePair<float, int>(Time.unscaledTime, level);
		return level;
	}

	internal static QuestState GetState(QuestDef q)
	{
		if (Data == null)
		{
			return QuestState.Locked;
		}
		string text = Get(K(q.Id));
		if (text == "done")
		{
			return QuestState.Done;
		}
		if (text == "active")
		{
			return QuestState.Active;
		}
		if (!TraderOpen(q.TraderId))
		{
			return QuestState.Locked;
		}
		if (RepLevel(q.TraderId) < NeededReputation(q))
		{
			return QuestState.Locked;
		}
		if (!string.IsNullOrEmpty(q.PreReqId) && !(Get(K(q.PreReqId)) == "done"))
		{
			return QuestState.Locked;
		}
		return QuestState.Available;
	}

	internal static int NeededReputation(QuestDef q)
	{
		int num = ChainPosition(q);
		return Math.Max((num <= 3) ? 1 : (num switch
		{
			5 => 3,
			4 => 2,
			_ => 4,
		}), q.MinReputation);
	}

	private static int ChainPosition(QuestDef q)
	{
		if (chainPos.TryGetValue(q.Id, out var value))
		{
			return value;
		}
		int num = 1;
		QuestDef questDef = q;
		while (!string.IsNullOrEmpty(questDef.PreReqId) && num < 30)
		{
			questDef = QuestCatalog.Get(questDef.PreReqId);
			if (questDef == null)
			{
				break;
			}
			num++;
		}
		chainPos[q.Id] = num;
		return num;
	}

	internal static bool IsReputationLocked(QuestDef q)
	{
		if (Data == null)
		{
			return false;
		}
		string text = Get(K(q.Id));
		if (text == "done" || text == "active")
		{
			return false;
		}
		if (!string.IsNullOrEmpty(q.PreReqId) && Get(K(q.PreReqId)) != "done")
		{
			return false;
		}
		if (!TraderOpen(q.TraderId))
		{
			return false;
		}
		return RepLevel(q.TraderId) < NeededReputation(q);
	}

	internal static bool TraderOpen(string traderId)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == traderId);
		if (!(traderDefinition == null))
		{
			return ProgressionGate.CanAccessTrader(localPlayer, traderDefinition);
		}
		return true;
	}

	internal static int Step(QuestDef q)
	{
		int.TryParse(Get(K(q.Id, "s")), out var result);
		return result;
	}

	internal static void MoveSteps()
	{
		RiteRestart();
		RiteSummit();
		foreach (KeyValuePair<string, int> item in AddedStep)
		{
			QuestDef questDef = QuestCatalog.Get(item.Key);
			if (questDef != null && GetState(questDef) == QuestState.Active && Var(questDef, "as") == null)
			{
				int num = Step(questDef);
				if (num >= item.Value)
				{
					SetStep(questDef, num + 1);
				}
				SetVar(questDef, "as", "1");
			}
		}
	}

	private static void RiteSummit()
	{
		QuestDef questDef = QuestCatalog.Get("ylva_05_what_the_mountain_answered");
		if (questDef != null && GetState(questDef) == QuestState.Active && Var(questDef, "peak") == null && Step(questDef) <= 2 && WorldGenerator.instance != null)
		{
			Vector2? vector = Vec(questDef, "o");
			Vector2? vector2 = Vec(questDef, "site");
			if (vector.HasValue && vector2.HasValue)
			{
				QuestSites.PutAltar(questDef, vector.Value, QuestSites.Climb(vector2.Value, vector.Value));
			}
		}
	}

	private static void RiteRestart()
	{
		QuestDef questDef = QuestCatalog.Get("ylva_05_what_the_mountain_answered");
		if (questDef == null || GetState(questDef) != QuestState.Active || Var(questDef, "rite") != null || !ObjectDB.instance || !ObjectDB.instance.GetItemPrefab("IT_MountainSpirit"))
		{
			return;
		}
		Vector2? vector = Vec(questDef, "o");
		if (Step(questDef) > 2 || !vector.HasValue)
		{
			SetVar(questDef, "rite", "1");
			return;
		}
		string value = Var(questDef, "o");
		QuestObjectives.DespawnAll(questDef);
		Reset(questDef);
		Set(P + questDef.Id, "active");
		Set(P + questDef.Id + ".s", "0");
		Set(P + questDef.Id + ".o", value);
		Set(P + questDef.Id + ".rite", "1");
		QuestItemPurge.Taken(questDef);
		if (QuestObjectives.ItemCount("IT_MountainSpirit") < 1)
		{
			GiveOne("IT_MountainSpirit");
		}
		QuestWorld.Begin(questDef, new Vector3(vector.Value.x, 0f, vector.Value.y));
		Notify(Tr.F("Quest accepted: {0}", questDef.Title));
	}

	internal static void SetStep(QuestDef q, int step)
	{
		Set(K(q.Id, "s"), step.ToString());
	}

	internal static string Var(QuestDef q, string name)
	{
		return Get(K(q.Id, name));
	}

	internal static void MarkKilled(string zdo)
	{
		Dictionary<string, string> data = Data;
		if (data == null)
		{
			return;
		}
		foreach (string item in (from kv in data
			where kv.Value == zdo && kv.Key.StartsWith(P) && !kv.Key.EndsWith(".seen") && !kv.Key.EndsWith(".killed")
			select kv.Key).ToList())
		{
			data[item + ".killed"] = "1";
			data[item + ".seen"] = "1";
		}
	}

	internal static void MarkStolen(string zdo)
	{
		Dictionary<string, string> data = Data;
		if (data == null)
		{
			return;
		}
		foreach (string item in (from kv in data
			where kv.Value == zdo && kv.Key.StartsWith(P) && !kv.Key.EndsWith(".seen") && !kv.Key.EndsWith(".killed") && !kv.Key.EndsWith(".stolen")
			select kv.Key).ToList())
		{
			data[item + ".stolen"] = "1";
		}
	}

	internal static void SetVar(QuestDef q, string name, string value)
	{
		Dictionary<string, string> data = Data;
		if (data != null)
		{
			if (value == null)
			{
				data.Remove(K(q.Id, name));
			}
			else
			{
				data[K(q.Id, name)] = value;
			}
		}
	}

	internal static Vector2? Vec(QuestDef q, string name)
	{
		string text = Var(q, name);
		if (text == null)
		{
			return null;
		}
		string[] array = text.Split(';');
		if (array.Length != 2)
		{
			return null;
		}
		if (!float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return null;
		}
		return new Vector2(result, result2);
	}

	internal static void SetVec(QuestDef q, string name, Vector2 v)
	{
		SetVar(q, name, v.x.ToString("R", CultureInfo.InvariantCulture) + ";" + v.y.ToString("R", CultureInfo.InvariantCulture));
	}

	private static List<string> TrackedIds()
	{
		string text = Get(K("tracked"));
		if (string.IsNullOrEmpty(text))
		{
			return new List<string>();
		}
		if (text != trackedLine)
		{
			trackedLine = text;
			trackedParts = text.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		}
		return new List<string>(trackedParts);
	}

	internal static List<QuestDef> TrackedList()
	{
		return (from q in TrackedIds().Select(QuestCatalog.Get)
			where q != null && GetState(q) == QuestState.Active
			select q).Distinct().ToList();
	}

	internal static QuestDef Tracked()
	{
		return TrackedList().LastOrDefault();
	}

	internal static bool IsTracked(QuestDef q)
	{
		return TrackedIds().Contains(q.Id);
	}

	internal static void Track(QuestDef q)
	{
		List<string> list = TrackedIds();
		list.Remove(q.Id);
		list.Add(q.Id);
		Set(P + "tracked", string.Join(",", list));
	}

	internal static void Untrack(QuestDef q)
	{
		List<string> list = TrackedIds();
		list.Remove(q.Id);
		Set(P + "tracked", string.Join(",", list));
	}

	internal static bool Blocked(IEnumerable<RewardDef> give, IEnumerable<RewardDef> take = null)
	{
		if (Room(give, take))
		{
			return false;
		}
		Refusals++;
		Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("Make room in your inventory"));
		return true;
	}

	internal static bool HasRoom(IEnumerable<RewardDef> give, IEnumerable<RewardDef> take = null)
	{
		return Room(give, take);
	}

	internal static List<RewardDef> AcceptGifts(QuestDef q)
	{
		return q.GiveOnAccept.Where((RewardDef r) => (!(r.Prefab == "IT_MidkaSupplies") && !(r.Prefab == "IT_GrelkaFirebug")) || QuestObjectives.ItemCount(r.Prefab) < 1).ToList();
	}

	private static bool Room(IEnumerable<RewardDef> give, IEnumerable<RewardDef> take)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ObjectDB.instance)
		{
			return true;
		}
		Inventory inventory = localPlayer.GetInventory();
		Dictionary<ItemDrop.ItemData, int> dictionary = new Dictionary<ItemDrop.ItemData, int>();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			dictionary[allItem] = allItem.m_stack;
		}
		int num = inventory.GetEmptySlots();
		foreach (RewardDef item in take ?? Enumerable.Empty<RewardDef>())
		{
			ItemDrop.ItemData.SharedData shared = SharedOf(item.Prefab);
			if (shared == null)
			{
				continue;
			}
			int num2 = item.Amount;
			foreach (ItemDrop.ItemData item2 in dictionary.Keys.Where((ItemDrop.ItemData i) => i.m_shared.m_name == shared.m_name).ToList())
			{
				int num3 = Math.Min(num2, dictionary[item2]);
				if (num3 > 0)
				{
					dictionary[item2] -= num3;
					num2 -= num3;
					if (dictionary[item2] == 0)
					{
						num++;
					}
				}
			}
		}
		foreach (IGrouping<string, RewardDef> item3 in from r in give
			where !RnrLink.IsRnrItem(r.Prefab) || RnrLink.QuestRewardsEnabled()
			group r by r.Prefab)
		{
			ItemDrop.ItemData.SharedData shared2 = SharedOf(item3.Key);
			if (shared2 == null)
			{
				continue;
			}
			int num4 = item3.Sum((RewardDef r) => r.Amount);
			int max = Math.Max(1, shared2.m_maxStackSize);
			if (max > 1)
			{
				num4 -= dictionary.Where((KeyValuePair<ItemDrop.ItemData, int> p) => p.Value > 0 && p.Key.m_shared.m_name == shared2.m_name && p.Key.m_quality == 1 && p.Key.m_worldLevel == Game.m_worldLevel).Sum((KeyValuePair<ItemDrop.ItemData, int> p) => Math.Max(0, max - p.Value));
			}
			if (num4 > 0)
			{
				num -= (num4 + max - 1) / max;
			}
			if (num < 0)
			{
				return false;
			}
		}
		return true;
	}

	private static ItemDrop.ItemData.SharedData SharedOf(string prefab)
	{
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefab);
		ItemDrop itemDrop = (itemPrefab ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (!itemDrop)
		{
			return null;
		}
		return itemDrop.m_itemData.m_shared;
	}

	internal static List<RewardDef> StepGives(QuestDef q, ObjectiveDef o)
	{
		List<RewardDef> list = new List<RewardDef>();
		if (!string.IsNullOrEmpty(o.GiveItem))
		{
			list.Add(new RewardDef(o.GiveItem, Mathf.Max(1, o.GiveCount)));
		}
		if (Step(q) + 1 >= q.Objectives.Count)
		{
			list.AddRange(q.Rewards);
		}
		return list;
	}

	internal static bool Accept(QuestDef q, Vector3 origin)
	{
		if (GetState(q) != QuestState.Available)
		{
			return false;
		}
		List<RewardDef> list = AcceptGifts(q);
		if (Blocked(list, QuestObjectives.FoundLeft(q)))
		{
			return false;
		}
		QuestObjectives.TakeFound(q);
		Set(P + q.Id, "active");
		Set(P + q.Id + ".s", "0");
		if (AddedStep.ContainsKey(q.Id))
		{
			Set(P + q.Id + ".as", "1");
		}
		if (q.Id == "ylva_05_what_the_mountain_answered")
		{
			Set(P + q.Id + ".rite", "1");
		}
		QuestItemPurge.Taken(q);
		Set(P + q.Id + ".o", origin.x.ToString("R", CultureInfo.InvariantCulture) + ";" + origin.z.ToString("R", CultureInfo.InvariantCulture));
		Track(q);
		Notify(Tr.F("Quest accepted: {0}", q.Title));
		Give(list);
		QuestWorld.Begin(q, origin);
		return true;
	}

	internal static void CompleteDirect(QuestDef q)
	{
		if (GetState(q) == QuestState.Available)
		{
			Give(q.GiveOnAccept);
			SetVar(q, "shortcut", "1");
			Complete(q);
		}
	}

	internal static List<string> VarNames(QuestDef q)
	{
		Dictionary<string, string> data = Data;
		string pre = P + q.Id + ".";
		if (data != null)
		{
			return (from k in data.Keys
				where k.StartsWith(pre)
				select k.Substring(pre.Length)).ToList();
		}
		return new List<string>();
	}

	internal static void Abort(QuestDef q)
	{
		if (GetState(q) == QuestState.Active)
		{
			QuestItemPurge.Aborted(q);
			if (q.Id == "midka_q5_ectoplasm")
			{
				QuestDungeon.EctoBack(q);
			}
			QuestObjectives.DespawnAll(q);
			if (IsTracked(q))
			{
				Untrack(q);
			}
			Reset(q);
			if (q.Id == "midka_q2_miki")
			{
				Set(P + "again." + q.Id, "1");
			}
			Notify(Tr.F("Quest aborted: {0}", q.Title));
		}
	}

	internal static bool TakenAgain(QuestDef q)
	{
		return Get(P + "again." + q.Id) != null;
	}

	internal static void Advance(QuestDef q)
	{
		if (GetState(q) == QuestState.Active)
		{
			int num = Step(q) + 1;
			if (num >= q.Objectives.Count)
			{
				Complete(q);
			}
			else
			{
				Set(P + q.Id + ".s", num.ToString());
			}
		}
	}

	internal static void Complete(QuestDef q)
	{
		if (IsTracked(q))
		{
			Untrack(q);
		}
		Set(P + q.Id, "done");
		Notify(Tr.F("Quest completed: {0}", q.Title));
		if (q.Id == "hrothgar_04_firewood" || q.Id == "hrothgar_05_a_thief_dresses_warm")
		{
			QuestItemPurge.HandedIn(q);
		}
		GiveRewards(q);
		foreach (QuestDef item in QuestCatalog.All.Where((QuestDef n) => n.PreReqId == q.Id))
		{
			Notify(Tr.F("New quest available: {0}", item.Title));
		}
	}

	internal static void PayLanterns(string traderId)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || Data == null || !ObjectDB.instance)
		{
			return;
		}
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (!(item.TraderId != traderId) && LanternOf.TryGetValue(item.Id, out string value) && !(Get(P + item.Id) != "done") && !(Get(P + item.Id + ".lantern") == "paid"))
			{
				List<RewardDef> list = new List<RewardDef>
				{
					new RewardDef(value, 1)
				};
				if (!Blocked(list))
				{
					Set(P + item.Id + ".lantern", "paid");
					Give(list, stamp: false);
					localPlayer.Message(MessageHud.MessageType.Center, Tr.T("You receive the lantern you were still owed."));
				}
			}
		}
	}

	private static void GiveRewards(QuestDef q)
	{
		Give(q.Rewards, stamp: false);
		if (q.Rewards.Any((RewardDef r) => LanternOf.ContainsValue(r.Prefab)))
		{
			Set(P + q.Id + ".lantern", "paid");
		}
		if (q.Rewards.Any((RewardDef r) => RnrLink.IsRnrItem(r.Prefab)))
		{
			Set(P + q.Id + ".rnr", RnrLink.QuestRewardsEnabled() ? "paid" : "owed");
		}
	}

	internal static int PayOwed(string traderId)
	{
		PayLanterns(traderId);
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || Data == null || !ObjectDB.instance || !RnrLink.QuestRewardsEnabled())
		{
			return 0;
		}
		int num = 0;
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (item.TraderId != traderId || Get(P + item.Id) != "done" || Get(P + item.Id + ".rnr") == "paid")
			{
				continue;
			}
			List<RewardDef> list = item.Rewards.Where((RewardDef r) => RnrLink.IsRnrItem(r.Prefab)).ToList();
			if (list.Count != 0 && !Blocked(list))
			{
				Set(P + item.Id + ".rnr", "paid");
				Give(list, stamp: false);
				num += list.Sum((RewardDef r) => r.Amount);
				Plugin.Instance.LoggerGarden("Quest " + item.Id + ": garden rewards handed over afterwards (" + string.Join(", ", list.Select((RewardDef r) => r.Amount + " " + r.Prefab)) + ").");
			}
		}
		if (num > 0)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.T("You receive the quest rewards you were still owed."));
		}
		return num;
	}

	internal static void GiveOne(string prefab)
	{
		Give(new List<RewardDef>
		{
			new RewardDef(prefab, 1)
		});
	}

	internal static void GiveSome(string prefab, int count)
	{
		Give(new List<RewardDef>
		{
			new RewardDef(prefab, Mathf.Max(1, count))
		});
	}

	private static void Give(List<RewardDef> items, bool stamp = true)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !ObjectDB.instance)
		{
			return;
		}
		foreach (RewardDef item in items)
		{
			if (RnrLink.IsRnrItem(item.Prefab) && !RnrLink.QuestRewardsEnabled())
			{
				continue;
			}
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.Prefab);
			if (!itemPrefab)
			{
				Plugin.Instance.LoggerGarden("Quest reward prefab not found: " + item.Prefab);
				continue;
			}
			ItemDrop.ItemData itemData = localPlayer.GetInventory().AddItem(item.Prefab, item.Amount, 1, 0, 0L, "", cheated: false);
			if (itemData == null)
			{
				ItemDrop component = UnityEngine.Object.Instantiate(itemPrefab, localPlayer.transform.position + Vector3.up * 1.5f, Quaternion.identity).GetComponent<ItemDrop>();
				if ((bool)component)
				{
					if (stamp)
					{
						QuestItemPurge.Mark(component.m_itemData, localPlayer);
					}
					component.SetStack(item.Amount);
				}
			}
			else if (stamp)
			{
				QuestItemPurge.Mark(itemData, localPlayer);
			}
		}
	}

	internal static void Reset(QuestDef q)
	{
		Dictionary<string, string> data = Data;
		if (data == null)
		{
			return;
		}
		foreach (string item in data.Keys.Where((string k) => k == P + q.Id || k.StartsWith(P + q.Id + ".")).ToList())
		{
			data.Remove(item);
		}
	}

	internal static void ResetAll()
	{
		Dictionary<string, string> data = Data;
		if (data == null)
		{
			return;
		}
		foreach (string item in data.Keys.Where((string k) => k.StartsWith(P)).ToList())
		{
			data.Remove(item);
		}
	}

	internal static bool LeadsTrail(QuestDef q, int i)
	{
		if (i >= 0 && i + 1 < q.Objectives.Count && q.Objectives[i].Kind == ObjectiveKind.Marker && q.Objectives[i + 1].Kind == ObjectiveKind.Trail)
		{
			return q.Id != "troldad_05_former_home";
		}
		return false;
	}

	internal static Vector3? Zone(QuestDef q, int i)
	{
		if (i < 0 || i >= q.Objectives.Count)
		{
			return null;
		}
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (LeadsTrail(q, i))
		{
			return Zone(q, i + 1);
		}
		Vector2? vector = ((objectiveDef.Kind == ObjectiveKind.EnterDungeon || objectiveDef.InDungeon || (objectiveDef.Kind == ObjectiveKind.Pickup && q.Id == "midka_q2_miki")) ? Vec(q, "d") : ((Vector2?)null));
		Vector2 vector2;
		if (vector.HasValue)
		{
			vector2 = vector.Value;
		}
		else if (QuestObjectives.IsSitePhase(objectiveDef.Kind))
		{
			Vector2? vector3 = Vec(q, objectiveDef.SiteKey);
			if (!vector3.HasValue && (objectiveDef.InDungeon || objectiveDef.Kind == ObjectiveKind.NearSite))
			{
				vector3 = Vec(q, "t");
			}
			if (!vector3.HasValue)
			{
				return null;
			}
			vector2 = vector3.Value;
		}
		else if (objectiveDef.Kind == ObjectiveKind.Trail)
		{
			int result = 0;
			int.TryParse(Var(q, "ti" + i), out result);
			Vector2? vector4 = Vec(q, "tp" + (objectiveDef.TrailFrom + result));
			if (!vector4.HasValue)
			{
				return null;
			}
			vector2 = vector4.Value;
			if (objectiveDef.Investigate)
			{
				Vector2? vector5 = Vec(q, "tc" + (objectiveDef.TrailFrom + result));
				if (vector5.HasValue)
				{
					vector2 = vector5.Value;
				}
			}
		}
		else if (objectiveDef.Kind == ObjectiveKind.Collect)
		{
			Vector2? vector6 = Vec(q, "bc" + QuestObjectives.CollectIndex(q, objectiveDef));
			if (!vector6.HasValue)
			{
				return null;
			}
			vector2 = vector6.Value;
		}
		else if (objectiveDef.Kind == ObjectiveKind.LightBeacons)
		{
			Vector2? vector7 = null;
			for (int j = 0; j < objectiveDef.Count; j++)
			{
				if (vector7.HasValue)
				{
					break;
				}
				if (Var(q, "fwdone" + j) == null)
				{
					vector7 = Vec(q, "fw" + j);
				}
			}
			if (!vector7.HasValue)
			{
				return null;
			}
			vector2 = vector7.Value;
		}
		else
		{
			Vector2? vector8 = ((QuestObjectives.HasCircle(objectiveDef) || objectiveDef.Kind == ObjectiveKind.GoToZone || QuestObjectives.IsEncounter(objectiveDef.Kind)) ? Vec(q, "c" + i) : ((Vector2?)null));
			if (!vector8.HasValue && objectiveDef.Kind == ObjectiveKind.GoToTrader && !string.IsNullOrEmpty(objectiveDef.TargetTrader))
			{
				if (ItBridge.TryTraderPosition(objectiveDef.TargetTrader, out var position))
				{
					vector8 = new Vector2(position.x, position.z);
				}
				else
				{
					ItBridge.AskForCamps();
				}
			}
			if (!vector8.HasValue && objectiveDef.Kind == ObjectiveKind.SeaGauntlet && ItBridge.TryTraderPosition(q.TraderId, out var position2))
			{
				vector8 = new Vector2(position2.x, position2.z);
			}
			if (!vector8.HasValue && QuestObjectives.Guided(objectiveDef))
			{
				if (ItBridge.TryTraderPosition((objectiveDef.Kind == ObjectiveKind.Deliver && !string.IsNullOrEmpty(objectiveDef.TargetTrader)) ? objectiveDef.TargetTrader : q.TraderId, out var position3))
				{
					vector8 = new Vector2(position3.x, position3.z);
				}
				else
				{
					ItBridge.AskForCamps();
				}
			}
			if (!vector8.HasValue && objectiveDef.Kind == ObjectiveKind.PlaceAtRoots)
			{
				Vector2? vector9 = Vec(q, objectiveDef.SiteKey);
				if (vector9.HasValue)
				{
					vector8 = vector9;
				}
			}
			if (objectiveDef.OwnSite)
			{
				Vector2? vector10 = Vec(q, objectiveDef.SiteKey);
				if (vector10.HasValue && (!vector8.HasValue || Vector2.Distance(vector8.Value, vector10.Value) > objectiveDef.Radius * 0.8f))
				{
					vector8 = QuestFind.Offset(vector10.Value, objectiveDef.Radius);
					SetVec(q, "c" + i, vector8.Value);
				}
			}
			if (!vector8.HasValue && QuestObjectives.HasCircle(objectiveDef))
			{
				vector8 = Vec(q, "c0");
			}
			if (vector8.HasValue)
			{
				vector2 = vector8.Value;
			}
			else
			{
				if (objectiveDef.Kind != ObjectiveKind.GoToZone && objectiveDef.Kind != ObjectiveKind.Encounter)
				{
					return null;
				}
				Vector2? vector11 = Vec(q, "o");
				if (!vector11.HasValue)
				{
					return null;
				}
				vector2 = new Vector2(vector11.Value.x + objectiveDef.OffsetX, vector11.Value.y + objectiveDef.OffsetZ);
			}
		}
		Vector3 vector12 = new Vector3(vector2.x, 0f, vector2.y);
		if ((bool)ZoneSystem.instance)
		{
			vector12.y = ZoneSystem.instance.GetGroundHeight(vector12);
		}
		return vector12;
	}

	internal static bool ClanCircleKept(QuestDef q, int i, out int fight)
	{
		fight = -1;
		if (q.Id != "troldad_03_clan_remains" || i < 0 || i >= q.Objectives.Count || q.Objectives[i].Kind != ObjectiveKind.Inspect)
		{
			return false;
		}
		for (int j = 0; j < i; j++)
		{
			if (q.Objectives[j].Kind == ObjectiveKind.KillGroup)
			{
				fight = j;
			}
		}
		if (fight < 0)
		{
			return false;
		}
		Vector3? vector = Zone(q, i);
		Vector3? vector2 = CircleCenter(q, fight);
		if (!vector.HasValue || !vector2.HasValue)
		{
			return false;
		}
		Vector3 vector3 = vector2.Value - vector.Value;
		vector3.y = 0f;
		return vector3.magnitude <= QuestObjectives.CircleRadius(q, fight) - 1f;
	}

	private static bool AtPlace(ObjectiveDef o)
	{
		if (!o.InDungeon)
		{
			if (!QuestObjectives.IsSitePhase(o.Kind) && o.Kind != ObjectiveKind.ReachNear && o.Kind != ObjectiveKind.ReachAtNight)
			{
				return o.Kind == ObjectiveKind.PlaceAtRoots;
			}
			return true;
		}
		return false;
	}

	internal static bool SearchCircleKept(QuestDef q, int i, out int search)
	{
		search = -1;
		if (i <= 0 || i >= q.Objectives.Count)
		{
			return false;
		}
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (!AtPlace(objectiveDef) || objectiveDef.OwnSite || objectiveDef.Kind == ObjectiveKind.PlaceAtRoots)
		{
			return false;
		}
		int num = -1;
		int num2 = i;
		for (int num3 = i - 1; num3 >= 0; num3--)
		{
			ObjectiveDef objectiveDef2 = q.Objectives[num3];
			if (objectiveDef2.Kind == ObjectiveKind.Marker)
			{
				num = num3;
				break;
			}
			if (objectiveDef2.OwnSite)
			{
				if (objectiveDef2.SiteKey == objectiveDef.SiteKey)
				{
					num = num3;
				}
				break;
			}
			if (!AtPlace(objectiveDef2))
			{
				break;
			}
			num2 = num3;
		}
		if (num < 0)
		{
			if (num2 == i)
			{
				return false;
			}
			num = num2;
		}
		Vector3? vector = CircleCenter(q, num);
		Vector3? vector2 = Zone(q, i);
		if (!vector.HasValue || !vector2.HasValue)
		{
			return false;
		}
		Vector3 vector3 = vector.Value - vector2.Value;
		vector3.y = 0f;
		if (vector3.magnitude > QuestObjectives.CircleRadius(q, num) + 1f)
		{
			return false;
		}
		search = num;
		return true;
	}

	internal static bool RoundItself(QuestDef q, int i)
	{
		if (q.Id == "hrothgar_01_eyes_in_the_walls" && i >= 0 && i < q.Objectives.Count)
		{
			return q.Objectives[i].Kind == ObjectiveKind.Inspect;
		}
		return false;
	}

	internal static Vector3? CircleCenter(QuestDef q, int i)
	{
		Vector3? result = Zone(q, i);
		if (!result.HasValue)
		{
			return null;
		}
		if (RoundItself(q, i))
		{
			return result;
		}
		if (q.Id == "troldad_05_former_home" && Var(q, "v3") == "1")
		{
			Vector2? vector = Vec(q, "c0");
			if (vector.HasValue)
			{
				Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
				if ((bool)ZoneSystem.instance)
				{
					vector2.y = ZoneSystem.instance.GetGroundHeight(vector2);
				}
				return vector2;
			}
		}
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (SearchCircleKept(q, i, out var search))
		{
			return CircleCenter(q, search);
		}
		if (ClanCircleKept(q, i, out var fight))
		{
			return CircleCenter(q, fight);
		}
		if (!QuestObjectives.IsSitePhase(objectiveDef.Kind) && objectiveDef.Kind != ObjectiveKind.LightBeacons && !objectiveDef.InDungeon && objectiveDef.Kind != ObjectiveKind.EnterDungeon && (objectiveDef.Kind != ObjectiveKind.Pickup || !(q.Id == "midka_q2_miki")))
		{
			return result;
		}
		float num = QuestObjectives.CircleRadius(q, i);
		float num2 = ((q.Id == "troldad_03_clan_remains" && objectiveDef.Kind == ObjectiveKind.KillGroup) ? (num - 15f) : (num * 0.8f));
		Vector2? vector3 = null;
		for (int num3 = i - 1; num3 >= 0; num3--)
		{
			if (q.Objectives[num3].Kind == ObjectiveKind.Marker)
			{
				vector3 = Vec(q, "c" + num3);
				break;
			}
		}
		Vector2?[] array = new Vector2?[2]
		{
			vector3,
			Vec(q, "c0")
		};
		for (int j = 0; j < array.Length; j++)
		{
			Vector2? vector4 = array[j];
			if (!vector4.HasValue)
			{
				continue;
			}
			Vector3 vector5 = new Vector3(vector4.Value.x, 0f, vector4.Value.y);
			Vector3 vector6 = vector5 - result.Value;
			vector6.y = 0f;
			if (vector6.magnitude <= num2)
			{
				if ((bool)ZoneSystem.instance)
				{
					vector5.y = ZoneSystem.instance.GetGroundHeight(vector5);
				}
				return vector5;
			}
		}
		uint num4 = 2166136261u;
		string id = q.Id;
		foreach (char c in id)
		{
			num4 ^= c;
			num4 *= 16777619;
		}
		num4 ^= (uint)Mathf.RoundToInt(result.Value.x);
		num4 *= 16777619;
		num4 ^= (uint)Mathf.RoundToInt(result.Value.z);
		num4 *= 16777619;
		float f = (float)(num4 % 360) * (MathF.PI / 180f);
		float num5 = num * (0.3f + 0.25f * (float)((num4 >> 9) % 100) / 100f);
		Vector3 vector7 = result.Value + new Vector3(Mathf.Cos(f) * num5, 0f, Mathf.Sin(f) * num5);
		if ((bool)ZoneSystem.instance)
		{
			vector7.y = ZoneSystem.instance.GetGroundHeight(vector7);
		}
		return vector7;
	}

	internal static Vector3? Target(QuestDef q, int i)
	{
		Vector3? result = Zone(q, i);
		if (!result.HasValue || i < 0 || i >= q.Objectives.Count)
		{
			return result;
		}
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (LeadsTrail(q, i))
		{
			return result;
		}
		Vector2? vector = null;
		bool flag = objectiveDef.Kind == ObjectiveKind.Marker || objectiveDef.Kind == ObjectiveKind.ReachNear || objectiveDef.Kind == ObjectiveKind.Near || objectiveDef.Kind == ObjectiveKind.Pickup || objectiveDef.Kind == ObjectiveKind.EnterByBoat || objectiveDef.Kind == ObjectiveKind.ReachAtNight;
		if (Vec(q, "bt0").HasValue && (flag || objectiveDef.Kind == ObjectiveKind.Collect))
		{
			vector = Vec(q, "bt" + ((q.Objectives.Count > 1 && q.Objectives[1].Kind == ObjectiveKind.Collect) ? QuestObjectives.CollectIndex(q, q.Objectives[1]) : 0));
		}
		else if (flag && !objectiveDef.InDungeon && objectiveDef.Kind != ObjectiveKind.Pickup)
		{
			vector = ((objectiveDef.Kind == ObjectiveKind.ReachNear) ? Vec(q, objectiveDef.PlaceKey) : Vec(q, "t"));
		}
		if (!vector.HasValue)
		{
			return result;
		}
		Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
		if ((bool)ZoneSystem.instance)
		{
			vector2.y = ZoneSystem.instance.GetGroundHeight(vector2);
		}
		return vector2;
	}

	private static void Notify(string text)
	{
		if ((bool)Player.m_localPlayer)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, text);
		}
	}
}
