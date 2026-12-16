using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Quests.Wyrm;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestObjectives
{
	private static readonly HashSet<string> InParts = new HashSet<string> { "midka_q3_rudy", "midka_q4_matcha", "rudy_06_swamp_salve", "encek_03_arm_the_living", "mokra_01_something_that_stinks", "grimvald_q5_ingredients", "ragnar_01_bubbles_and_dwarves", "bjarki_05_hut_for_the_crops", "ylva_04_roots_for_the_rite" };

	private static float nextBoss;

	private const float CampWait = 60f;

	private static float campUnknownSince = -1f;

	private static Player campUnknownFor;

	private static readonly Dictionary<string, float> reachTraceAt = new Dictionary<string, float>();

	private static readonly HashSet<string> respawnSpentTold = new HashSet<string>();

	private static readonly HashSet<string> aliveThisSession = new HashSet<string>();

	private static Player judgedFor;

	private static float judgedSince;

	private const float PlaceScan = 2f;

	private const float PlaceLift = 0.3f;

	private const float PlaceRoom = 0.22f;

	private const float CrateNear = 60f;

	private const float CrateInside = 12f;

	private const float CrateBeside = 20f;

	private const float CrateTop = 1.5f;

	private const float CrateWait = 30f;

	private const float BookTop = 2f;

	private const float BookFell = 0.7f;

	private static float nextCrateTry;

	private static float crateWaitSince = -1f;

	private const float BarrelDrift = 10f;

	private const float BarrelSunk = 2f;

	private static string Book => "IT_FishermanBook";

	private static string Barrel => "IT_KelpBarrel";

	internal static int ItemCount(string prefab)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || string.IsNullOrEmpty(prefab))
		{
			return 0;
		}
		Inventory inventory = localPlayer.GetInventory();
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		int num = allItems.Where((ItemDrop.ItemData i) => (bool)i.m_dropPrefab && i.m_dropPrefab.name == prefab && (!WornStays(prefab) || !i.m_equipped)).Sum((ItemDrop.ItemData i) => i.m_stack);
		string name = SharedName(prefab);
		if (name == null)
		{
			return num;
		}
		int b = inventory.CountItems(name, -1, matchWorldLevel: false) - allItems.Where((ItemDrop.ItemData i) => i.m_shared.m_name == name).Sum((ItemDrop.ItemData i) => i.m_stack);
		return num + Mathf.Max(0, b);
	}

	private static string SharedName(string prefab)
	{
		GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(prefab) : null);
		if (!gameObject)
		{
			return null;
		}
		return gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
	}

	internal static float Flat(Vector3 a, Vector3 b)
	{
		a.y = 0f;
		b.y = 0f;
		return (a - b).magnitude;
	}

	internal static bool OnBoat(Player p)
	{
		if (!(p.GetControlledShip() != null))
		{
			return p.GetStandingOnShip() != null;
		}
		return true;
	}

	internal static bool Guided(ObjectiveDef o)
	{
		if (o.Kind != ObjectiveKind.TurnIn)
		{
			return o.Kind == ObjectiveKind.Deliver;
		}
		return true;
	}

	internal static bool InDomeAt(Vector3 camp, Vector3 player)
	{
		if (TraderSafeZone.TryNearest(camp, 80f, out var centre, out var radius))
		{
			return Flat(centre, player) <= radius;
		}
		return false;
	}

	internal static bool Ringed(QuestDef q, int i)
	{
		if (!Searched(q, i) && !MokraRing(q, i) && (q.Objectives[i].Kind != ObjectiveKind.KillGroup || q.Objectives[i].AnyKills.Count <= 0 || !HasCircle(q.Objectives[i])))
		{
			if (q.Objectives[i].Kind == ObjectiveKind.Collect && string.IsNullOrEmpty(q.Objectives[i].Look))
			{
				return HasCircle(q.Objectives[i]);
			}
			return false;
		}
		return true;
	}

	private static bool MokraRing(QuestDef q, int i)
	{
		if (q.Id != "mokra_02_juicy_rumor" && q.Id != "mokra_03_who_slept" && q.Id != "mokra_04_beautiful_smell" && q.Id != "mokra_05_gossip_of_the_dead" && q.Id != "encek_01_man_who_came_back" && q.Id != "encek_04_name_on_stone" && q.Id != "encek_02_stolen_standard" && q.Id != "hrothgar_02_paper_cuts_deeper" && q.Id != "ylva_03_the_words_for_calm")
		{
			return false;
		}
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (!objectiveDef.InDungeon && HasCircle(objectiveDef))
		{
			if (!IsSitePhase(objectiveDef.Kind))
			{
				return objectiveDef.Kind == ObjectiveKind.EnterDungeon;
			}
			return true;
		}
		return false;
	}

	internal static bool Searched(QuestDef q, int i)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		if ((objectiveDef.Kind == ObjectiveKind.Marker || objectiveDef.Kind == ObjectiveKind.ReachNear || objectiveDef.Kind == ObjectiveKind.Near || objectiveDef.Kind == ObjectiveKind.Pickup || objectiveDef.Kind == ObjectiveKind.EnterByBoat || objectiveDef.Kind == ObjectiveKind.ReachAtNight || (objectiveDef.Kind == ObjectiveKind.Trail && objectiveDef.Investigate) || (objectiveDef.Kind == ObjectiveKind.Inspect && objectiveDef.Search)) && HasCircle(objectiveDef) && !objectiveDef.InDungeon)
		{
			if (objectiveDef.Kind == ObjectiveKind.Pickup)
			{
				return !(q.Id == "midka_q2_miki");
			}
			return true;
		}
		return false;
	}

	internal static bool HasCircle(ObjectiveDef o)
	{
		if (o.Circle)
		{
			if (o.Kind != ObjectiveKind.Marker && o.Kind != ObjectiveKind.Near && o.Kind != ObjectiveKind.EnterByBoat && o.Kind != ObjectiveKind.Collect && o.Kind != ObjectiveKind.ReachAtNight && o.Kind != ObjectiveKind.Pickup && o.Kind != ObjectiveKind.ReachNear && o.Kind != ObjectiveKind.GoToTrader && o.Kind != ObjectiveKind.EnterDungeon && o.Kind != ObjectiveKind.Trail && o.Kind != ObjectiveKind.KillBoss && o.Kind != ObjectiveKind.SeaGauntlet && o.Kind != ObjectiveKind.LightBeacons && !IsSitePhase(o.Kind))
			{
				if (o.Kind == ObjectiveKind.KillTracked)
				{
					return !o.NeedInterior;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static IEnumerable<RewardDef> ItemsOf(ObjectiveDef o)
	{
		if (o.Needs.Count <= 0)
		{
			return string.IsNullOrEmpty(o.Item) ? new RewardDef[0] : new RewardDef[1]
			{
				new RewardDef(o.Item, o.Count)
			};
		}
		return o.Needs;
	}

	internal static bool NeedsMet(ObjectiveDef o)
	{
		return ItemsOf(o).All((RewardDef n) => ItemCount(n.Prefab) >= n.Amount);
	}

	private static bool Handed(QuestDef q, string prefab)
	{
		return QuestProgress.Var(q, "gv_" + prefab) != null;
	}

	private static int PartStep(QuestDef q)
	{
		if (q == null || !InParts.Contains(q.Id))
		{
			return -1;
		}
		for (int i = 1; i < q.Objectives.Count; i++)
		{
			if (Guided(q.Objectives[i]))
			{
				return i;
			}
		}
		return -1;
	}

	private static IEnumerable<RewardDef> Left(QuestDef q, ObjectiveDef o)
	{
		int num = PartStep(q);
		if (num >= 0 && q.Objectives.IndexOf(o) <= num)
		{
			return from n in ItemsOf(o)
				where !Handed(q, n.Prefab)
				select n;
		}
		return ItemsOf(o);
	}

	private static bool NeedsMet(QuestDef q, ObjectiveDef o)
	{
		return Left(q, o).All((RewardDef n) => ItemCount(n.Prefab) >= n.Amount);
	}

	private static List<RewardDef> Ready(QuestDef q, string traderId, out int h)
	{
		h = PartStep(q);
		if (h < 0 || QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) > h)
		{
			return new List<RewardDef>();
		}
		ObjectiveDef objectiveDef = q.Objectives[h];
		if (((objectiveDef.Kind == ObjectiveKind.Deliver) ? objectiveDef.TargetTrader : q.TraderId) != traderId)
		{
			return new List<RewardDef>();
		}
		return (from n in Left(q, objectiveDef)
			where !n.Keep && ItemCount(n.Prefab) >= n.Amount
			select n).ToList();
	}

	internal static bool HandOverParts(string traderId, out string dialogue)
	{
		dialogue = null;
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return false;
		}
		List<string> list = new List<string>();
		foreach (QuestDef item in QuestCatalog.All)
		{
			List<RewardDef> list2 = Ready(item, traderId, out var h);
			if (list2.Count == 0)
			{
				continue;
			}
			ObjectiveDef objectiveDef = item.Objectives[h];
			bool flag = Left(item, objectiveDef).Count() == list2.Count;
			bool flag2 = objectiveDef.Kind == ObjectiveKind.Deliver;
			if ((flag & flag2) && !string.IsNullOrEmpty(objectiveDef.GiveItem) && QuestProgress.Blocked(new RewardDef[1]
			{
				new RewardDef(objectiveDef.GiveItem, Mathf.Max(1, objectiveDef.GiveCount))
			}, list2))
			{
				continue;
			}
			foreach (RewardDef item2 in list2)
			{
				Take(item2.Prefab, item2.Amount);
				QuestProgress.SetVar(item, "gv_" + item2.Prefab, "1");
				list.Add(item2.Amount + " " + DisplayName(item2.Prefab));
			}
			ImmersiveTrader.Plugin.Log.Check("Quest " + item.Id + ": handed over to " + traderId + ": " + string.Join(", ", list2.Select((RewardDef n) => n.Amount + " " + n.Prefab)) + (flag ? " (the whole list is in)" : "") + ".");
			if (!flag)
			{
				continue;
			}
			QuestProgress.SetStep(item, h);
			if (flag2)
			{
				dialogue = objectiveDef.Dialogue;
				if (!string.IsNullOrEmpty(objectiveDef.GiveItem))
				{
					QuestProgress.GiveSome(objectiveDef.GiveItem, objectiveDef.GiveCount);
				}
				QuestProgress.Advance(item);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		localPlayer.Message(MessageHud.MessageType.Center, Tr.F("Handed over: {0}", string.Join(", ", list)));
		return true;
	}

	private static bool WornStays(string prefab)
	{
		switch (prefab)
		{
		default:
			return prefab == "ArmorBronzeLegs";
		case "MaceBronze":
		case "ShieldBronzeBuckler":
		case "HelmetBronze":
		case "ArmorBronzeChest":
			return true;
		}
	}

	internal static void Take(string prefab, int n)
	{
		Player localPlayer = Player.m_localPlayer;
		string name = SharedName(prefab);
		if (!localPlayer || name == null)
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (!WornStays(prefab))
		{
			inventory.RemoveItem(name, n);
			return;
		}
		foreach (ItemDrop.ItemData item in (from i in inventory.GetAllItems()
			where !i.m_equipped && i.m_shared.m_name == name
			select i).ToList())
		{
			if (n <= 0)
			{
				return;
			}
			int num = Mathf.Min(item.m_stack, n);
			inventory.RemoveItem(item, num);
			n -= num;
		}
		if (n <= 0)
		{
			return;
		}
		List<KeyValuePair<ItemDrop.ItemData, int>> list = (from i in inventory.GetAllItems()
			where i.m_equipped && i.m_shared.m_name == name
			select new KeyValuePair<ItemDrop.ItemData, int>(i, i.m_worldLevel)).ToList();
		foreach (KeyValuePair<ItemDrop.ItemData, int> item2 in list)
		{
			item2.Key.m_worldLevel = -1;
		}
		try
		{
			inventory.RemoveItem(name, n);
		}
		finally
		{
			foreach (KeyValuePair<ItemDrop.ItemData, int> item3 in list)
			{
				item3.Key.m_worldLevel = item3.Value;
			}
		}
	}

	internal static string DisplayName(string prefab)
	{
		string text = SharedName(prefab);
		if (text != null)
		{
			return Localization.instance.Localize(text);
		}
		return prefab;
	}

	internal static string TextOf(QuestDef q, int i)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		string text = QuestProgress.Var(q, "outcome");
		if (q.Id == "midka_q2_miki" && objectiveDef.Kind == ObjectiveKind.Pickup && (bool)Player.m_localPlayer && !Player.m_localPlayer.InInterior())
		{
			return Tr.T("Go back to the dungeon and find Miki");
		}
		if (objectiveDef.InDungeon && (bool)Player.m_localPlayer && !Player.m_localPlayer.InInterior() && text == null)
		{
			return Tr.F("Go back to the dungeon: {0}", objectiveDef.Text);
		}
		if (text == null || !objectiveDef.TextByOutcome.TryGetValue(text, out string value))
		{
			return objectiveDef.Text;
		}
		return Tr.T(value);
	}

	internal static IEnumerable<(string text, bool full)> SubLines(QuestDef q, int i)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		if (objectiveDef.Kind == ObjectiveKind.KillTally)
		{
			foreach (var item in QuestTally.Lines(q, i))
			{
				yield return item;
			}
			yield break;
		}
		int num = PartStep(q);
		if (num >= 0 && i <= num && (objectiveDef.Kind == ObjectiveKind.Gather || (QuestProgress.GetState(q) == QuestState.Active && QuestProgress.Step(q) == i)))
		{
			foreach (RewardDef item2 in ItemsOf(q.Objectives[num]))
			{
				if (Handed(q, item2.Prefab))
				{
					yield return (text: DisplayName(item2.Prefab) + " " + item2.Amount + "/" + item2.Amount + " " + Tr.T("(done)"), full: true);
				}
				else
				{
					int num2 = Mathf.Min(ItemCount(item2.Prefab), item2.Amount);
					yield return (text: DisplayName(item2.Prefab) + " " + num2 + "/" + item2.Amount, full: num2 >= item2.Amount);
				}
			}
		}
		else
		{
			if (objectiveDef.Kind != ObjectiveKind.Gather)
			{
				yield break;
			}
			foreach (RewardDef need in objectiveDef.Needs)
			{
				int num3 = Mathf.Min(ItemCount(need.Prefab), need.Amount);
				yield return (text: DisplayName(need.Prefab) + " " + num3 + "/" + need.Amount, full: num3 >= need.Amount);
			}
		}
	}

	internal static int CollectIndex(QuestDef q, ObjectiveDef o)
	{
		if (!string.IsNullOrEmpty(o.Look))
		{
			for (int i = 0; i < o.Count; i++)
			{
				if (QuestProgress.Var(q, "bf" + i) == null)
				{
					return i;
				}
			}
			return Mathf.Max(0, o.Count - 1);
		}
		return Mathf.Clamp(ItemCount(o.Item), 0, Mathf.Max(0, o.Count - 1));
	}

	internal static bool Revealed(QuestDef q, int i)
	{
		if (q.Objectives[i].Kind == ObjectiveKind.Encounter)
		{
			return SeaEncounterRunner.Revealed(q);
		}
		return true;
	}

	internal static string Suffix(QuestDef q, int i, Vector3? playerPos)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		string text = QuestSites.Suffix(q, i);
		if (text.Length > 0)
		{
			return text;
		}
		if (objectiveDef.Kind == ObjectiveKind.Collect)
		{
			return " " + Mathf.Min(ItemCount(objectiveDef.Item), objectiveDef.Count) + "/" + objectiveDef.Count;
		}
		if ((objectiveDef.Kind == ObjectiveKind.ReachAtNight || (objectiveDef.Kind == ObjectiveKind.Pickup && q.Id == "grimvald_q1_recipe")) && !EnvMan.IsNight())
		{
			Vector2? vector = QuestProgress.Vec(q, "t");
			if (vector.HasValue && playerPos.HasValue && Flat(new Vector3(vector.Value.x, 0f, vector.Value.y), playerPos.Value) < 120f)
			{
				return Tr.T(" (wait for nightfall)");
			}
		}
		if (objectiveDef.Kind == ObjectiveKind.EnterDungeon && (bool)Player.m_localPlayer && Player.m_localPlayer.InInterior() && !InTargetDungeon(Player.m_localPlayer, q))
		{
			return Tr.T(" (this is not the marked dungeon)");
		}
		if (HasCircle(objectiveDef) && !QuestProgress.Zone(q, i).HasValue && i == 0)
		{
			return " (locating...)";
		}
		return "";
	}

	internal static void Tick(Player player, QuestDef q, int step)
	{
		if (q.Id == "encek_04_name_on_stone" && QuestProgress.Var(q, "boss") == null && Time.time > nextBoss)
		{
			bool flag = nextBoss == 0f;
			nextBoss = Time.time + 30f;
			if (!flag)
			{
				QuestFind.RequestExtra(q, player.transform.position, "boss");
			}
		}
		if (q.Id == "encek_05_proof_of_worth")
		{
			bool flag2 = ItemCount("TrophyBonemass") > 0;
			if (flag2 && step < 3)
			{
				QuestProgress.SetStep(q, 3);
				return;
			}
			if (!flag2 && step == 3)
			{
				QuestProgress.SetStep(q, 1);
				return;
			}
		}
		QuestDungeon.WatchDoor(player, q);
		QuestDungeon.WatchEntry(player, q);
		QuestDungeon.WatchGone(player, q, step);
		if (q.Id == "bjarki_03_kelp_barrels")
		{
			OwnBarrels(q);
		}
		if (q.Id == "midka_q3_rudy" && !QuestProgress.Vec(q, "t").HasValue)
		{
			QuestWorld.RudyCamp(q);
		}
		ObjectiveDef objectiveDef = q.Objectives[step];
		Vector3? vector = QuestProgress.Zone(q, step);
		Vector3 position = player.transform.position;
		switch (objectiveDef.Kind)
		{
		case ObjectiveKind.GoToZone:
			if (vector.HasValue && Flat(vector.Value, position) <= objectiveDef.Radius)
			{
				Done(q);
			}
			break;
		case ObjectiveKind.Marker:
		{
			if (q.Id == "hrothgar_02_paper_cuts_deeper")
			{
				Vector2? vector4 = QuestProgress.Vec(q, "d") ?? QuestProgress.Vec(q, "t");
				if (vector4.HasValue && Flat(new Vector3(vector4.Value.x, 0f, vector4.Value.y), position) <= 20f)
				{
					Done(q);
				}
				break;
			}
			Vector3? vector5 = QuestSites.Sought(q, step);
			bool num;
			if (!vector5.HasValue)
			{
				if (!vector.HasValue)
				{
					break;
				}
				num = Flat(vector.Value, position) <= (QuestProgress.LeadsTrail(q, step) ? CircleRadius(q, step) : objectiveDef.Radius);
			}
			else
			{
				num = Flat(vector5.Value, position) <= 20f;
			}
			if (num)
			{
				Done(q);
			}
			break;
		}
		case ObjectiveKind.Near:
			if (vector.HasValue && Flat(vector.Value, position) <= objectiveDef.Radius + objectiveDef.NearBuffer)
			{
				Done(q);
			}
			break;
		case ObjectiveKind.EnterByBoat:
		{
			Vector2? vector6 = QuestProgress.Vec(q, "t");
			Vector3 a = (vector6.HasValue ? new Vector3(vector6.Value.x, 0f, vector6.Value.y) : (vector ?? position));
			if (Flat(a, position) <= objectiveDef.Observe)
			{
				for (int num2 = step + 1; num2 < q.Objectives.Count && IsEncounter(q.Objectives[num2].Kind); num2++)
				{
					QuestProgress.SetVec(q, "c" + num2, new Vector2(a.x, a.z));
				}
				Done(q);
			}
			break;
		}
		case ObjectiveKind.Gather:
			if (NeedsMet(q, objectiveDef))
			{
				Done(q);
			}
			break;
		case ObjectiveKind.Deliver:
			if (q.Id == "grimvald_q6_rations" && !NeedsMet(q.Objectives[0]))
			{
				QuestProgress.SetStep(q, 0);
			}
			if (q.Id == "midka_q3_rudy" && !NeedsMet(q, q.Objectives[0]))
			{
				QuestProgress.SetStep(q, 0);
			}
			break;
		case ObjectiveKind.TurnIn:
			if (step > 0 && q.Objectives[step - 1].Kind == ObjectiveKind.Gather && q.Id != "hrothgar_04_firewood" && !NeedsMet(q, q.Objectives[step - 1]))
			{
				QuestProgress.SetStep(q, step - 1);
			}
			else if (q.Id == "grimvald_q2_barrels" && !NeedsMet(objectiveDef))
			{
				QuestProgress.SetStep(q, step - 1);
			}
			break;
		case ObjectiveKind.ReachAtNight:
		{
			Vector2? vector2 = QuestProgress.Vec(q, "t");
			if (q.Id == "mokra_05_gossip_of_the_dead")
			{
				if (vector.HasValue && EnvMan.IsNight() && Flat(vector.Value, position) <= CircleRadius(q, step))
				{
					Done(q);
				}
				break;
			}
			Vector3? vector3 = ((QuestProgress.SearchCircleKept(q, step, out var search) && q.Objectives[search].Kind != ObjectiveKind.Marker) ? QuestProgress.CircleCenter(q, step) : ((Vector3?)null));
			if (vector2.HasValue && EnvMan.IsNight() && (Flat(new Vector3(vector2.Value.x, 0f, vector2.Value.y), position) <= 30f || (vector3.HasValue && Flat(vector3.Value, position) <= CircleRadius(q, step))))
			{
				Done(q);
			}
			break;
		}
		case ObjectiveKind.Pickup:
			if (ItemCount(objectiveDef.Item) >= objectiveDef.Count)
			{
				Done(q);
			}
			break;
		case ObjectiveKind.Collect:
			if (ItemCount(objectiveDef.Item) >= objectiveDef.Count)
			{
				Done(q);
			}
			break;
		case ObjectiveKind.ReachNear:
		{
			Vector2? t = QuestProgress.Vec(q, objectiveDef.PlaceKey);
			if (t.HasValue && Flat(new Vector3(t.Value.x, 0f, t.Value.y), position) <= objectiveDef.Observe)
			{
				Done(q);
			}
			else
			{
				ReachTrace(q, step, objectiveDef, t, position);
			}
			break;
		}
		case ObjectiveKind.EnterDungeon:
			if (InTargetDungeon(player, q, 45f))
			{
				Done(q);
			}
			break;
		case ObjectiveKind.KillTracked:
			foreach (string trackKey in objectiveDef.TrackKeys)
			{
				QuestKillRange.Watch(player, q, trackKey);
			}
			if (objectiveDef.TrackKeys.All((string k) => Killed(q, k) && !QuestKillRange.Missed(q, k)))
			{
				Done(q);
			}
			else
			{
				if (!KillJudgeable(player, q, objectiveDef))
				{
					break;
				}
				foreach (string trackKey2 in objectiveDef.TrackKeys)
				{
					MarkSeen(q, trackKey2);
				}
				if (objectiveDef.TrackKeys.All((string k) => Dead(q, k) && !QuestKillRange.Missed(q, k)))
				{
					Done(q);
				}
			}
			break;
		case ObjectiveKind.ReadLetter:
			if (QuestProgress.Var(q, "read") != null)
			{
				Done(q);
			}
			break;
		case ObjectiveKind.GoToTrader:
			if (step > 0 && q.Objectives[step - 1].Kind == ObjectiveKind.Gather && !NeedsMet(q, q.Objectives[step - 1]))
			{
				QuestProgress.SetStep(q, step - 1);
				break;
			}
			if (q.Id == "grimvald_q6_rations" || q.Id == "rudy_06_swamp_salve" || q.Id == "encek_06_arrows_for_the_siege" || q.Id == "mokra_06_mountain_glass" || q.Id == "midka_q3_rudy")
			{
				CampUnknown(player, q, vector.HasValue);
			}
			if (vector.HasValue && Flat(vector.Value, position) <= objectiveDef.Radius)
			{
				Done(q);
			}
			break;
		}
		if (QuestProgress.Step(q) == step && QuestProgress.GetState(q) == QuestState.Active)
		{
			QuestSites.Tick(player, q, step, objectiveDef);
		}
		if (QuestProgress.Step(q) == step && QuestProgress.GetState(q) == QuestState.Active)
		{
			Spawn(player, q, step);
		}
	}

	private static void OwnBarrels(QuestDef q)
	{
		QuestDef questDef = QuestCatalog.Get("grimvald_q2_barrels");
		if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active)
		{
			int num = ItemCount(Barrel);
			if (num > 0)
			{
				Take(Barrel, num);
				QuestProgress.GiveSome("IT_BjarkiBarrel", num);
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + num + " barrel(s) changed to Bjarki's own.");
			}
		}
	}

	private static void CampUnknown(Player player, QuestDef q, bool known)
	{
		if (known || campUnknownFor != player)
		{
			campUnknownFor = player;
			campUnknownSince = -1f;
			if (known)
			{
				return;
			}
		}
		if (campUnknownSince < 0f)
		{
			campUnknownSince = Time.time;
		}
		else if (Time.time - campUnknownSince > 60f)
		{
			QuestTrouble.NoPlace(q);
		}
	}

	internal static void Done(QuestDef q)
	{
		try
		{
			int num = QuestProgress.Step(q);
			Player localPlayer = Player.m_localPlayer;
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": objective " + num + ((num >= 0 && num < q.Objectives.Count) ? (" '" + q.Objectives[num].Text + "'") : "") + " done" + (localPlayer ? (" at " + localPlayer.transform.position.ToString("F0")) : "") + ".");
		}
		catch (Exception)
		{
		}
		QuestProgress.Advance(q);
	}

	private static void ReachTrace(QuestDef q, int step, ObjectiveDef o, Vector2? t, Vector3 pos)
	{
		try
		{
			if (!t.HasValue)
			{
				return;
			}
			Vector3 vector = new Vector3(t.Value.x, 0f, t.Value.y);
			float num = Flat(vector, pos);
			if (!(num > 400f) && (!reachTraceAt.TryGetValue(q.Id, out var value) || !(Time.time < value)))
			{
				reachTraceAt[q.Id] = Time.time + 20f;
				Vector2? vector2 = QuestProgress.Vec(q, "d");
				string text = "no location instance in the target's zone";
				ZoneSystem instance = ZoneSystem.instance;
				if (instance != null && instance.m_locationInstances.TryGetValue(ZoneSystem.GetZone(vector), out var value2))
				{
					text = "'" + (value2.m_location?.m_prefabName ?? "?") + "' placed=" + value2.m_placed + " at " + value2.m_position.ToString("F1") + " (" + Flat(value2.m_position, vector).ToString("F0") + " m from the target)";
				}
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": objective " + step + " '" + o.Text + "': " + num.ToString("F0") + " m (flat) from the target " + vector.ToString("F0") + ", done at " + o.Observe.ToString("F0") + " m; player " + pos.ToString("F1") + ", door " + (vector2.HasValue ? vector2.Value.ToString("F0") : "not found") + ", zone loaded=" + (instance != null && instance.IsZoneLoaded(vector)) + ", world has " + text + ".");
			}
		}
		catch (Exception)
		{
		}
	}

	internal static bool AllowRespawn(QuestDef q, string tag, int max = 3)
	{
		int result = 0;
		int.TryParse(QuestProgress.Var(q, "rsp." + tag), out result);
		if (result >= max)
		{
			if (respawnSpentTold.Add(q.Id + "|" + tag))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": '" + tag + "' was respawned " + result + " times already, not again.");
			}
			return false;
		}
		QuestProgress.SetVar(q, "rsp." + tag, (result + 1).ToString());
		return true;
	}

	internal static void MarkSeen(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || QuestProgress.Var(q, key + ".seen") != null || ZDOMan.instance == null)
		{
			return;
		}
		string[] array = text.Split(';');
		if (array.Length == 2 && long.TryParse(array[0], out var result) && uint.TryParse(array[1], out var result2))
		{
			ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
			if (zDO != null && (bool)ZNetScene.instance && ZNetScene.instance.FindInstance(zDO) != null)
			{
				QuestProgress.SetVar(q, key + ".seen", "1");
			}
		}
	}

	internal static bool InTargetDungeon(Player player, QuestDef q, float radius = 120f)
	{
		if (!player.InInterior())
		{
			return false;
		}
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (!vector.HasValue)
		{
			return false;
		}
		if (QuestProgress.Var(q, "in") == null)
		{
			return SameZone(player.transform.position, new Vector3(vector.Value.x, 0f, vector.Value.y));
		}
		return true;
	}

	internal static bool SameZone(Vector3 a, Vector3 b)
	{
		return ZoneSystem.GetZone(a) == ZoneSystem.GetZone(b);
	}

	private static bool KillJudgeable(Player player, QuestDef q, ObjectiveDef o)
	{
		if (o.NeedInterior)
		{
			if (player.InInterior())
			{
				if (QuestProgress.Vec(q, "t").HasValue)
				{
					return InTargetDungeon(player, q);
				}
				return true;
			}
			return false;
		}
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (vector.HasValue && !player.InInterior())
		{
			return Flat(new Vector3(vector.Value.x, 0f, vector.Value.y), player.transform.position) <= 120f;
		}
		return false;
	}

	internal static void NoteAlive(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || ZDOMan.instance == null || aliveThisSession.Contains(q.Id + "." + key + "=" + text))
		{
			return;
		}
		string[] array = text.Split(';');
		if (array.Length == 2 && long.TryParse(array[0], out var result) && uint.TryParse(array[1], out var result2))
		{
			ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
			if (zDO != null && (bool)ZNetScene.instance && ZNetScene.instance.FindInstance(zDO) != null)
			{
				aliveThisSession.Add(q.Id + "." + key + "=" + text);
			}
		}
	}

	internal static bool Lost(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || QuestProgress.Var(q, key + ".seen") == null || QuestProgress.Var(q, key + ".killed") != null)
		{
			return false;
		}
		if (Gone(q, key))
		{
			return !aliveThisSession.Contains(q.Id + "." + key + "=" + text);
		}
		return false;
	}

	internal static bool Dead(QuestDef q, string key)
	{
		if (QuestProgress.Var(q, key) != null)
		{
			if (!Killed(q, key))
			{
				if (QuestProgress.Var(q, key + ".seen") != null)
				{
					return Gone(q, key);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool Killed(QuestDef q, string key)
	{
		return QuestProgress.Var(q, key + ".killed") != null;
	}

	internal static bool WorldKnown()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return false;
		}
		if (localPlayer != judgedFor)
		{
			judgedFor = localPlayer;
			judgedSince = Time.time;
		}
		if (Time.time - judgedSince < 15f)
		{
			return false;
		}
		if (!(ZNetScene.instance == null))
		{
			return ZNetScene.instance.IsAreaReady(localPlayer.transform.position);
		}
		return true;
	}

	internal static bool Gone(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || ZDOMan.instance == null)
		{
			return false;
		}
		if (!WorldKnown())
		{
			return false;
		}
		string[] array = text.Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return false;
		}
		if (ZDOMan.instance.GetZDO(new ZDOID(result, result2)) == null)
		{
			return !QuestDungeon.Resolve(q, key);
		}
		return false;
	}

	internal static bool IsSitePhase(ObjectiveKind k)
	{
		if (k != ObjectiveKind.Rite && k != ObjectiveKind.KillGroup && k != ObjectiveKind.DestroySite && k != ObjectiveKind.Inspect && k != ObjectiveKind.PlaceBait && k != ObjectiveKind.HideNear && k != ObjectiveKind.NearSite && k != ObjectiveKind.Stoke && k != ObjectiveKind.TarBook && k != ObjectiveKind.AskDwarf)
		{
			return k == ObjectiveKind.RevealCaravan;
		}
		return true;
	}

	internal static float CircleRadius(QuestDef q, int step)
	{
		ObjectiveDef objectiveDef = q.Objectives[step];
		ObjectiveDef objectiveDef2 = q.Objectives[0];
		if (q.Id == "troldad_05_former_home" && QuestProgress.Var(q, "v3") == "1")
		{
			return objectiveDef2.Radius;
		}
		if (QuestProgress.LeadsTrail(q, step))
		{
			return q.Objectives[step + 1].Radius;
		}
		if (QuestProgress.RoundItself(q, step))
		{
			return 12f;
		}
		if (QuestProgress.SearchCircleKept(q, step, out var search))
		{
			if (!QuestProgress.RoundItself(q, search))
			{
				return CircleRadius(q, search);
			}
			return SiteSize(q, q.Objectives[search]);
		}
		if (QuestProgress.ClanCircleKept(q, step, out var fight))
		{
			return CircleRadius(q, fight);
		}
		if (IsSitePhase(objectiveDef.Kind) && !objectiveDef.InDungeon)
		{
			return SiteSize(q, objectiveDef);
		}
		if (objectiveDef2.Kind != ObjectiveKind.Marker || objectiveDef.Kind == ObjectiveKind.Trail)
		{
			return objectiveDef.Radius;
		}
		return objectiveDef2.Radius;
	}

	private static float SiteSize(QuestDef q, ObjectiveDef obj)
	{
		float a = 30f;
		foreach (ObjectiveDef objective in q.Objectives)
		{
			if (IsSitePhase(objective.Kind) && !objective.InDungeon && objective.SiteKey == obj.SiteKey)
			{
				a = Mathf.Max(a, objective.Radius);
			}
		}
		return Mathf.Min(a, 60f);
	}

	internal static bool IsEncounter(ObjectiveKind k)
	{
		if (k != ObjectiveKind.Encounter && k != ObjectiveKind.EncounterWait)
		{
			return k == ObjectiveKind.EncounterKill;
		}
		return true;
	}

	internal static bool Alive(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || ZDOMan.instance == null)
		{
			return false;
		}
		string[] array = text.Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return false;
		}
		return ZDOMan.instance.GetZDO(new ZDOID(result, result2)) != null;
	}

	internal static Vector3? PositionOf(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null || ZDOMan.instance == null)
		{
			return null;
		}
		string[] array = text.Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return null;
		}
		return ZDOMan.instance.GetZDO(new ZDOID(result, result2))?.GetPosition();
	}

	private static bool OtherItem(QuestDef q, string key, string prefab)
	{
		string[] array = QuestProgress.Var(q, key).Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return false;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
		if (zDO != null)
		{
			return zDO.GetPrefab() != prefab.GetStableHashCode();
		}
		return false;
	}

	internal static void Despawn(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key);
		if (text == null)
		{
			return;
		}
		QuestProgress.SetVar(q, key, null);
		QuestProgress.SetVar(q, key + ".on", null);
		string[] array = text.Split(';');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return;
		}
		ZDO zDO = ZDOMan.instance?.GetZDO(new ZDOID(result, result2));
		if (zDO == null)
		{
			return;
		}
		ZNetView zNetView = ZNetScene.instance?.FindInstance(zDO);
		if ((bool)zNetView)
		{
			ZNetView component = zNetView.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid())
			{
				component.ClaimOwnership();
				component.Destroy();
			}
		}
		else
		{
			ZDOMan.instance.DestroyZDO(zDO);
		}
	}

	internal static int DespawnAll(QuestDef q)
	{
		int num = TakeFound(q);
		foreach (string item in QuestProgress.VarNames(q))
		{
			string[] array = QuestProgress.Var(q, item)?.Split(';');
			if (array != null && array.Length == 2 && long.TryParse(array[0], out var result) && uint.TryParse(array[1], out var result2) && ZDOMan.instance?.GetZDO(new ZDOID(result, result2)) != null)
			{
				Despawn(q, item);
				num++;
			}
		}
		return num;
	}

	private static bool Found(QuestDef q, ObjectiveDef o)
	{
		if ((o.Kind == ObjectiveKind.Pickup || (o.Kind == ObjectiveKind.Collect && !QuestCatalog.All.Any((QuestDef other) => other != q && other.Objectives.Any((ObjectiveDef x) => x.Item == o.Item)))) && !string.IsNullOrEmpty(o.Item))
		{
			return o.Item.StartsWith("IT_", StringComparison.Ordinal);
		}
		return false;
	}

	internal static List<RewardDef> FoundLeft(QuestDef q)
	{
		return (from o in q.Objectives
			where Found(q, o) && ItemCount(o.Item) > 0
			select new RewardDef(o.Item, ItemCount(o.Item))).ToList();
	}

	internal static int TakeFound(QuestDef q)
	{
		int num = 0;
		foreach (ObjectiveDef objective in q.Objectives)
		{
			if (Found(q, objective))
			{
				int num2 = ItemCount(objective.Item);
				if (num2 > 0)
				{
					Take(objective.Item, num2);
					num += num2;
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + num2 + " x " + objective.Item + " left in the backpack from an earlier run, removed.");
				}
			}
		}
		return num;
	}

	internal static bool SpawnAt(QuestDef q, string key, string prefabName, Vector3 pos, bool afloat = false)
	{
		GameObject gameObject = ItemInGame(prefabName);
		if (!gameObject)
		{
			QuestTrouble.NoItem(q, "the item " + prefabName + " is not in the game");
			return false;
		}
		string what = "the water";
		float y = pos.y;
		if (!afloat)
		{
			if (!Surface(pos, out Vector3 top, out what))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": nothing for " + prefabName + " to lie on at " + pos.ToString("F1") + " (looked " + 2f.ToString("F0") + " m over and under it); another spot is looked for.");
				return false;
			}
			y = top.y;
			pos = top + Vector3.up * 0.3f;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, pos, Quaternion.identity);
		ZDO zDO = NetObject(gameObject2);
		if (zDO == null && ZNetView.m_forceDisableInit)
		{
			UnityEngine.Object.Destroy(gameObject2);
			ZNetView.m_forceDisableInit = false;
			try
			{
				gameObject2 = UnityEngine.Object.Instantiate(gameObject, pos, Quaternion.identity);
			}
			finally
			{
				ZNetView.m_forceDisableInit = true;
			}
			zDO = NetObject(gameObject2);
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the game's switch \"no network objects\" was left on by another mod; " + prefabName + " was made once more with it off.");
		}
		if (zDO == null)
		{
			UnityEngine.Object.Destroy(gameObject2);
			QuestTrouble.NoItem(q, "the item " + prefabName + " could not be made in the world (no network object)");
			return false;
		}
		QuestMarkers.Stamp(gameObject2);
		QuestProgress.SetVar(q, key, zDO.m_uid.UserID + ";" + zDO.m_uid.ID);
		QuestProgress.SetVar(q, key + ".on", afloat ? null : y.ToString("R", CultureInfo.InvariantCulture));
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + prefabName + " laid on " + what + " at " + pos.ToString("F1") + ".");
		return true;
	}

	private static ZDO NetObject(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		ZDO zDO = (zNetView ? zNetView.GetZDO() : null);
		if (zDO == null || !zDO.IsValid())
		{
			return null;
		}
		return zDO;
	}

	private static GameObject ItemInGame(string name)
	{
		ObjectDB instance = ObjectDB.instance;
		if (!instance)
		{
			return null;
		}
		GameObject itemPrefab = instance.GetItemPrefab(name);
		if ((bool)itemPrefab)
		{
			return itemPrefab;
		}
		GameObject gameObject = null;
		try
		{
			gameObject = PrefabManager.Instance.GetPrefab(name);
		}
		catch (Exception)
		{
		}
		if (!gameObject || !gameObject.GetComponent<ItemDrop>())
		{
			return null;
		}
		try
		{
			ItemManager.Instance.RegisterItemInObjectDB(gameObject);
			if ((bool)ZNetScene.instance && !ZNetScene.instance.GetPrefab(name))
			{
				PrefabManager.Instance.RegisterToZNetScene(gameObject);
			}
		}
		catch (Exception ex2)
		{
			Plugin.Instance.LoggerGarden("Quest item " + name + ": could not be put back into the game's lists: " + ex2.Message);
		}
		itemPrefab = instance.GetItemPrefab(name);
		if ((bool)itemPrefab)
		{
			Plugin.Instance.LoggerGarden("Quest item " + name + ": the game's item list had lost it, put back.");
		}
		return itemPrefab;
	}

	internal static bool Surface(Vector3 pos, out Vector3 top, out string what)
	{
		top = default;
		what = "";
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		int num = LayerMask.NameToLayer("terrain");
		int layerMask = mask | (1 << num);
		float num2 = ((pos.y < 3000f && (bool)ZoneSystem.instance) ? (ZoneSystem.instance.m_waterLevel + 0.3f) : float.MinValue);
		float num3 = float.MaxValue;
		float num4 = float.MaxValue;
		Vector3 vector = default;
		string text = "";
		RaycastHit[] array = Physics.RaycastAll(pos + Vector3.up * 2f, Vector3.down, 4f, layerMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			float num5 = Mathf.Abs(raycastHit.point.y - pos.y);
			if (raycastHit.point.y < num2)
			{
				continue;
			}
			string text2;
			if (raycastHit.collider.gameObject.layer == num)
			{
				text2 = "the ground";
			}
			else
			{
				text2 = (CrateBuilt(raycastHit.collider) ? "a built floor" : "rock");
			}
			if (!Free(raycastHit.point, mask))
			{
				if (num5 < num4)
				{
					num4 = num5;
					vector = raycastHit.point;
					text = text2 + " (no room over it)";
				}
			}
			else if (!(num5 >= num3))
			{
				num3 = num5;
				top = raycastHit.point;
				what = text2;
			}
		}
		if (num3 < float.MaxValue)
		{
			return true;
		}
		if (num4 < float.MaxValue)
		{
			top = vector;
			what = text;
			return true;
		}
		return false;
	}

	internal static bool SurfaceUnder(Vector3 pos, out Vector3 top, out string what)
	{
		if (Surface(pos, out top, out what))
		{
			return true;
		}
		if (pos.y >= 3000f || !ZoneSystem.instance)
		{
			return false;
		}
		int num = LayerMask.NameToLayer("terrain");
		int layerMask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small") | (1 << num);
		float num2 = ZoneSystem.instance.m_waterLevel + 0.3f;
		float groundHeight = ZoneSystem.instance.GetGroundHeight(pos);
		bool flag = false;
		RaycastHit[] array = Physics.RaycastAll(pos, Vector3.down, Mathf.Max(0f, pos.y - groundHeight) + 2f, layerMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!(raycastHit.point.y < num2) && (!flag || !(raycastHit.point.y <= top.y)))
			{
				flag = true;
				top = raycastHit.point;
				string text;
				if (raycastHit.collider.gameObject.layer == num)
				{
					text = "the ground";
				}
				else
				{
					text = (CrateBuilt(raycastHit.collider) ? "a built floor" : "rock");
				}
				what = text;
			}
		}
		return flag;
	}

	private static bool Free(Vector3 point, int solid)
	{
		return !Physics.CheckSphere(point + Vector3.up * 0.3f, 0.22f, solid, QueryTriggerInteraction.Ignore);
	}

	internal static bool Fell(QuestDef q, string key)
	{
		string text = QuestProgress.Var(q, key + ".on") ?? ((key == "sid" && QuestProgress.Var(q, "cp") != null) ? QuestProgress.Var(q, "cpy") : null);
		if (text == null || !float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		Vector3? vector = PositionOf(q, key);
		if (vector.HasValue)
		{
			return vector.Value.y < result - 0.7f;
		}
		return false;
	}

	internal static bool CrateAreaReady(Vector3 centre)
	{
		if (!ZoneSystem.instance || !ZNetScene.instance)
		{
			return false;
		}
		Vector3[] array = new Vector3[5]
		{
			Vector3.zero,
			new Vector3(12f, 0f, 0f),
			new Vector3(-12f, 0f, 0f),
			new Vector3(0f, 0f, 12f),
			new Vector3(0f, 0f, -12f)
		};
		foreach (Vector3 vector in array)
		{
			if (!ZNetScene.instance.IsAreaReady(centre + vector))
			{
				return false;
			}
		}
		return true;
	}

	internal static bool CrateBuilt(Collider c)
	{
		if ((bool)c)
		{
			if (!c.GetComponentInParent<WearNTear>())
			{
				return c.GetComponentInParent<Piece>();
			}
			return true;
		}
		return false;
	}

	private static bool CrateFits(Vector3 p, int solid, int all)
	{
		if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.35f, solid, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		int num = 0;
		Vector3[] array = new Vector3[4]
		{
			new Vector3(0.6f, 0f, 0f),
			new Vector3(-0.6f, 0f, 0f),
			new Vector3(0f, 0f, 0.6f),
			new Vector3(0f, 0f, -0.6f)
		};
		foreach (Vector3 vector in array)
		{
			if (Physics.Raycast(p + vector + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 0.9f, all, QueryTriggerInteraction.Ignore) && Mathf.Abs(hitInfo.point.y - p.y) < 0.4f)
			{
				num++;
			}
		}
		return num >= 3;
	}

	private static bool CrateWalled(Vector3 p, int solid)
	{
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			if (Physics.Raycast(p + Vector3.up, Quaternion.Euler(0f, (float)i * 45f, 0f) * Vector3.forward, out var hitInfo, 8f, solid, QueryTriggerInteraction.Ignore) && CrateBuilt(hitInfo.collider))
			{
				num++;
			}
		}
		return num >= 3;
	}

	internal static bool CrateSpot(Vector3 centre, out Vector3 spot, out string where, bool onTop = false)
	{
		spot = default;
		where = "";
		float num = ZoneSystem.instance.m_waterLevel + 0.3f;
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		int mask2 = LayerMask.GetMask("terrain");
		int num2 = mask | mask2;
		List<Vector3> list = new List<Vector3>();
		float num3 = (onTop ? 2f : 1.5f);
		for (float num4 = -12f; num4 <= 12f; num4++)
		{
			for (float num5 = -12f; num5 <= 12f; num5++)
			{
				if (num4 * num4 + num5 * num5 > 144f)
				{
					continue;
				}
				Vector3 p = new Vector3(centre.x + num4, 0f, centre.z + num5);
				if (!ZoneSystem.instance.GetGroundHeight(p, out var height))
				{
					continue;
				}
				RaycastHit[] array = Physics.RaycastAll(new Vector3(p.x, height + num3 + 6f, p.z), Vector3.down, num3 + 7f, num2, QueryTriggerInteraction.Ignore);
				Array.Sort(array, (RaycastHit a, RaycastHit b) => (!onTop) ? a.point.y.CompareTo(b.point.y) : b.point.y.CompareTo(a.point.y));
				RaycastHit[] array2 = array;
				for (int num6 = 0; num6 < array2.Length; num6++)
				{
					RaycastHit raycastHit = array2[num6];
					if (!(raycastHit.point.y > height + num3))
					{
						bool flag = CrateBuilt(raycastHit.collider);
						if (raycastHit.normal.y >= 0.85f && raycastHit.point.y >= height - 0.6f && raycastHit.point.y >= num && CrateFits(raycastHit.point, mask, num2) && Free(raycastHit.point, mask) && (flag || CrateWalled(raycastHit.point, mask)))
						{
							list.Add(raycastHit.point);
							break;
						}
						if (onTop & flag)
						{
							break;
						}
					}
				}
			}
		}
		if (list.Count > 0)
		{
			spot = list[UnityEngine.Random.Range(0, list.Count)];
			where = "in the building (one of " + list.Count + " good spots)";
			return true;
		}
		float[] array3 = new float[2] { 20f, 60f };
		foreach (float num7 in array3)
		{
			float num8 = float.MaxValue;
			for (float num9 = 0f - num7; num9 <= num7; num9++)
			{
				for (float num10 = 0f - num7; num10 <= num7; num10++)
				{
					float num11 = num9 * num9 + num10 * num10;
					if (num11 > num7 * num7 || num11 >= num8)
					{
						continue;
					}
					Vector3 vector = new Vector3(centre.x + num9, 0f, centre.z + num10);
					if (ZoneSystem.instance.GetGroundHeight(vector, out var height2) && !(height2 < num))
					{
						vector.y = height2;
						if (Physics.Raycast(vector + Vector3.up * 3f, Vector3.down, out var hitInfo, 6f, mask2, QueryTriggerInteraction.Ignore) && !(hitInfo.normal.y < 0.8f) && CrateFits(vector, mask, num2) && Free(vector, mask))
						{
							num8 = num11;
							spot = vector;
						}
					}
				}
			}
			if (num8 < float.MaxValue)
			{
				where = ((num7 == 20f) ? "on the ground beside the building (no good spot in it)" : ("on the ground further off (no free dry ground within " + 20f.ToString("F0") + " m)"));
				return true;
			}
		}
		return false;
	}

	private static bool BookAnywhere(Vector3 centre, out Vector3 spot)
	{
		spot = default;
		float num = ZoneSystem.instance.m_waterLevel + 0.3f;
		float num2 = float.MaxValue;
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		int layerMask = mask | LayerMask.GetMask("terrain");
		for (float num3 = -60f; num3 <= 60f; num3++)
		{
			for (float num4 = -60f; num4 <= 60f; num4++)
			{
				float num5 = num3 * num3 + num4 * num4;
				if (!(num5 > 3600f) && !(num5 >= num2))
				{
					Vector3 p = new Vector3(centre.x + num3, 0f, centre.z + num4);
					if (ZoneSystem.instance.GetGroundHeight(p, out var height) && Physics.Raycast(new Vector3(p.x, height + 2f, p.z), Vector3.down, out var hitInfo, 3f, layerMask, QueryTriggerInteraction.Ignore) && !(hitInfo.point.y < num) && !Physics.CheckSphere(hitInfo.point + Vector3.up * 0.45f, 0.35f, mask, QueryTriggerInteraction.Ignore) && Free(hitInfo.point, mask))
					{
						num2 = num5;
						spot = hitInfo.point;
					}
				}
			}
		}
		return num2 < float.MaxValue;
	}

	private static bool LaidSpot(QuestDef q, Vector3 at, string thing, out Vector3 spot)
	{
		spot = default;
		Vector2? vector = QuestProgress.Vec(q, "cp");
		if (vector.HasValue && float.TryParse(QuestProgress.Var(q, "cpy"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			spot = new Vector3(vector.Value.x, result, vector.Value.y);
			return ZoneSystem.instance.IsZoneLoaded(spot);
		}
		if (Time.time < nextCrateTry)
		{
			return false;
		}
		nextCrateTry = Time.time + 2f;
		bool flag = q.Id == "grimvald_q1_recipe";
		if (!CrateAreaReady(at))
		{
			if (crateWaitSince < 0f)
			{
				crateWaitSince = Time.time;
			}
			bool flag2 = Time.time - crateWaitSince > 30f;
			if (!(flag & flag2) || !ZoneSystem.instance.IsZoneLoaded(at))
			{
				if (flag2)
				{
					QuestTrouble.NoItem(q, "the ground at the place of " + thing + " did not load within " + 30f.ToString("F0") + " s");
				}
				return false;
			}
		}
		else
		{
			crateWaitSince = -1f;
		}
		bool flag3 = CrateSpot(at, out spot, out string where, flag);
		if ((!flag3 & flag) && BookAnywhere(at, out spot))
		{
			flag3 = true;
			where = "on the nearest free surface";
		}
		if (!flag3)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no free dry ground within " + 60f.ToString("F0") + " m of the place yet, trying again.");
			QuestTrouble.NoItem(q, "no free dry ground within " + 60f.ToString("F0") + " m of the place of " + thing);
			return false;
		}
		QuestProgress.SetVec(q, "cp", new Vector2(spot.x, spot.z));
		QuestProgress.SetVar(q, "cpy", spot.y.ToString("R", CultureInfo.InvariantCulture));
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + thing + " placed " + where + " at " + spot.x.ToString("F1") + ", " + spot.y.ToString("F1") + ", " + spot.z.ToString("F1") + ", " + Flat(at, spot).ToString("F1") + " m from the middle of the place.");
		return true;
	}

	private static void Spawn(Player player, QuestDef q, int step)
	{
		ObjectiveDef objectiveDef = q.Objectives[step];
		Vector3 position = player.transform.position;
		if (q.Id == "grimvald_q1_recipe" && (objectiveDef.Kind == ObjectiveKind.ReachAtNight || objectiveDef.Kind == ObjectiveKind.Pickup))
		{
			Vector2? vector = QuestProgress.Vec(q, "t");
			if (!vector.HasValue)
			{
				return;
			}
			Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
			if (!EnvMan.IsNight())
			{
				if (Alive(q, "sid"))
				{
					Despawn(q, "sid");
				}
			}
			else
			{
				if (ItemCount(Book) > 0 || Flat(vector2, position) > 60f)
				{
					return;
				}
				if (Alive(q, "sid"))
				{
					if (Fell(q, "sid"))
					{
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the book fell under its spot, laid again.");
						Despawn(q, "sid");
						QuestProgress.SetVar(q, "cp", null);
					}
					return;
				}
				if (QuestProgress.Var(q, "bkv") == null)
				{
					QuestProgress.SetVar(q, "cp", null);
				}
				Vector3 spot;
				if (!ObjectDB.instance || !ObjectDB.instance.GetItemPrefab(Book))
				{
					QuestTrouble.NoItem(q, "the book could not be made");
				}
				else if (LaidSpot(q, vector2, "the book", out spot))
				{
					QuestProgress.SetVar(q, "bkv", "1");
					if (!SpawnAt(q, "sid", Book, spot))
					{
						QuestProgress.SetVar(q, "cp", null);
					}
				}
			}
		}
		else if (q.Id == "midka_q1_supplies" && (objectiveDef.Kind == ObjectiveKind.ReachNear || objectiveDef.Kind == ObjectiveKind.Pickup))
		{
			Vector2? vector3 = QuestProgress.Vec(q, "t");
			if (!vector3.HasValue)
			{
				return;
			}
			Vector3 vector4 = new Vector3(vector3.Value.x, 0f, vector3.Value.y);
			if (ItemCount("IT_MidkaSupplies") > 0)
			{
				return;
			}
			Vector3 spot2;
			if (Alive(q, "sid"))
			{
				if (Fell(q, "sid"))
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the crate fell under its spot, laid again.");
					Despawn(q, "sid");
					QuestProgress.SetVar(q, "cp", null);
				}
			}
			else if (!(Flat(vector4, position) > 60f) && WorldKnown() && LaidSpot(q, vector4, "the crate", out spot2) && !SpawnAt(q, "sid", "IT_MidkaSupplies", spot2))
			{
				QuestProgress.SetVar(q, "cp", null);
			}
		}
		else if (q.Id == "midka_q2_miki")
		{
			QuestDungeon.Troll(player, q, step);
		}
		else if (q.Id == "midka_q5_ectoplasm")
		{
			QuestDungeon.Ghosts(player, q, step);
		}
		else
		{
			if ((!(q.Id == "grimvald_q2_barrels") && !(q.Id == "bjarki_03_kelp_barrels")) || objectiveDef.Kind != ObjectiveKind.Collect)
			{
				return;
			}
			int num = ItemCount(objectiveDef.Item);
			if (num >= objectiveDef.Count)
			{
				return;
			}
			Vector2? vector5 = QuestProgress.Vec(q, "bt" + num);
			if (!vector5.HasValue)
			{
				return;
			}
			Vector3 vector6 = new Vector3(vector5.Value.x, 0f, vector5.Value.y);
			if (Flat(vector6, position) > 100f)
			{
				return;
			}
			bool flag = q.Id == "grimvald_q2_barrels";
			float num2 = Floating.GetLiquidLevel(vector6);
			if (flag && num2 < -1000f)
			{
				num2 = ZoneSystem.instance.m_waterLevel;
			}
			if (Alive(q, "sid" + num))
			{
				Vector3? vector7 = PositionOf(q, "sid" + num);
				bool flag2 = flag && vector7.HasValue && (Flat(vector6, vector7.Value) > 10f || vector7.Value.y < num2 - 2f);
				if (!flag2 && !OtherItem(q, "sid" + num, objectiveDef.Item))
				{
					return;
				}
				if (flag2)
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": barrel " + (num + 1) + " is not at its place (" + vector7.Value.ToString("F1") + "), put there again.");
				}
				Despawn(q, "sid" + num);
			}
			if (flag && (!ObjectDB.instance || !ObjectDB.instance.GetItemPrefab(objectiveDef.Item)))
			{
				QuestTrouble.NoItem(q, "the barrel could not be made");
				return;
			}
			vector6.y = num2 + 0.4f;
			SpawnAt(q, "sid" + num, objectiveDef.Item, vector6, afloat: true);
		}
	}

	internal static bool CanTurnIn(QuestDef q)
	{
		if (!Player.m_localPlayer || QuestProgress.GetState(q) != QuestState.Active)
		{
			return false;
		}
		int num = QuestProgress.Step(q);
		if (num >= q.Objectives.Count)
		{
			return false;
		}
		ObjectiveDef objectiveDef = q.Objectives[num];
		if (objectiveDef.Kind == ObjectiveKind.TurnIn)
		{
			return NeedsMet(q, objectiveDef);
		}
		return false;
	}

	internal static bool TurnIn(QuestDef q)
	{
		if (!CanTurnIn(q))
		{
			return false;
		}
		ObjectiveDef o = q.Objectives[QuestProgress.Step(q)];
		if (QuestProgress.Blocked(QuestProgress.StepGives(q, o), Consumed(q, o)))
		{
			return false;
		}
		Consume(q, o);
		QuestProgress.Advance(q);
		return true;
	}

	internal static bool NoRoom(QuestDef q)
	{
		if (QuestProgress.GetState(q) == QuestState.Available)
		{
			return !QuestProgress.HasRoom(QuestProgress.AcceptGifts(q), FoundLeft(q));
		}
		if (!CanTurnIn(q))
		{
			return false;
		}
		ObjectiveDef o = q.Objectives[QuestProgress.Step(q)];
		return !QuestProgress.HasRoom(QuestProgress.StepGives(q, o), Consumed(q, o));
	}

	private static void Consume(QuestDef q, ObjectiveDef o)
	{
		foreach (RewardDef item in Consumed(q, o).ToList())
		{
			Take(item.Prefab, item.Amount);
		}
	}

	private static IEnumerable<RewardDef> Consumed(QuestDef q, ObjectiveDef o)
	{
		return from n in Left(q, o)
			where !n.Keep
			select n;
	}

	internal static bool HandInWaits(string traderId)
	{
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) == QuestState.Active && QuestProgress.Step(item) < item.Objectives.Count && (DeliverStep(item, traderId) >= 0 || Ready(item, traderId, out var _).Count > 0))
			{
				return true;
			}
		}
		return false;
	}

	private static int DeliverStep(QuestDef q, string traderId)
	{
		int num = QuestProgress.Step(q);
		if (num >= q.Objectives.Count)
		{
			return -1;
		}
		if (PartStep(q) >= 0 && num <= PartStep(q))
		{
			return -1;
		}
		ObjectiveDef objectiveDef = q.Objectives[num];
		if (q.Id == "troldad_06_fish_recipe" && objectiveDef.Kind == ObjectiveKind.GoToTrader && objectiveDef.TargetTrader == traderId && num + 1 < q.Objectives.Count)
		{
			num++;
			objectiveDef = q.Objectives[num];
		}
		if (objectiveDef.Kind != ObjectiveKind.Deliver || !(objectiveDef.TargetTrader == traderId) || !NeedsMet(objectiveDef))
		{
			return -1;
		}
		return num;
	}

	internal static QuestDef TryDeliver(string traderId, out string dialogue)
	{
		dialogue = null;
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num = DeliverStep(item, traderId);
			if (num < 0)
			{
				continue;
			}
			ObjectiveDef objectiveDef = item.Objectives[num];
			if (!QuestProgress.Blocked(QuestProgress.StepGives(item, objectiveDef), Consumed(item, objectiveDef)))
			{
				if (num > QuestProgress.Step(item))
				{
					Done(item);
				}
				Consume(item, objectiveDef);
				dialogue = objectiveDef.Dialogue;
				if (!string.IsNullOrEmpty(objectiveDef.GiveItem))
				{
					QuestProgress.GiveSome(objectiveDef.GiveItem, objectiveDef.GiveCount);
				}
				QuestProgress.Advance(item);
				return item;
			}
		}
		return null;
	}

	internal static List<string> MissingCarried(QuestDef q)
	{
		List<string> gone = new List<string>();
		if (q == null || !Player.m_localPlayer || QuestProgress.GetState(q) != QuestState.Active)
		{
			return gone;
		}
		int num = QuestProgress.Step(q);
		switch (q.Id)
		{
		case "grimvald_q1_recipe":
			Need(num >= 3, Book);
			break;
		case "grimvald_q2_barrels":
			Need(num == 2, Barrel, 3);
			break;
		case "midka_q1_supplies":
			Need(num >= 3, "IT_MidkaSupplies");
			break;
		case "midka_q2_miki":
			Need(stretch: true, "IT_MidkaSupplies");
			Need(QuestProgress.Var(q, "read") != null, "IT_MikiLetter");
			break;
		case "midka_q3_rudy":
			Need(num < 3 && !Handed(q, "IT_MidkaSupplies"), "IT_MidkaSupplies");
			break;
		case "troldad_02_dog_knows":
			Need(num >= 3, "IT_Satchel");
			break;
		case "troldad_03_clan_remains":
			Need(num >= 3, "IT_ClanSign");
			Need(num >= 4, "IT_TornHide");
			break;
		case "troldad_04_lost_toy":
			Need(num >= 3, "IT_JackieToy");
			break;
		case "troldad_05_former_home":
			Need(num <= 3, "IT_Figurine");
			break;
		case "troldad_06_fish_recipe":
			Need(num <= 1, "IT_TroldadRecipe");
			break;
		case "ylva_05_what_the_mountain_answered":
			Need(num <= 2, "IT_MountainSpirit");
			break;
		case "rudy_03_bait":
			Need(num <= 1, "IT_BaitFly");
			break;
		case "rudy_06_swamp_salve":
			Need(num >= 3, "IT_MokraSalve");
			break;
		case "encek_01_man_who_came_back":
			Need(num >= 4, "IT_EncekNotes");
			break;
		case "encek_02_stolen_standard":
			Need(num >= 2, "IT_WarBanner");
			break;
		case "encek_06_arrows_for_the_siege":
			Need(num <= 1, "IT_EncekOrder");
			break;
		case "mokra_02_juicy_rumor":
			Need(num >= 3, "IT_RottenLetter");
			break;
		case "mokra_03_who_slept":
			Need(num >= 4, "IT_SmugglerLetters");
			break;
		case "mokra_04_beautiful_smell":
			Need(num >= 3, "IT_StinkAmulet");
			break;
		case "mokra_05_gossip_of_the_dead":
			Need(num >= 4, "IT_GossipDiary");
			break;
		case "mokra_06_mountain_glass":
			Need(num >= 2, "IT_YlvaObsidian");
			break;
		case "hrothgar_02_paper_cuts_deeper":
			Need(num >= 3, "IT_StolenPlans");
			break;
		case "hrothgar_03_the_egg_goes_home":
			Need(num <= 1, "IT_HrothgarEgg");
			break;
		case "hrothgar_04_firewood":
			Need(num == 0, "IT_CultistMap");
			break;
		case "hrothgar_05_a_thief_dresses_warm":
			Need(num == 0, "IT_CultistRoutes");
			break;
		case "hrothgar_06_one_for_the_road":
			Need(num >= 2, "IT_RagnarMoonshine");
			break;
		case "ylva_02_what_the_scent_wakes":
			Need(num >= 2, "IT_RiteHerbs", 5);
			break;
		case "ylva_03_the_words_for_calm":
			Need(num >= 3, "IT_CalmingRecipe");
			break;
		case "ylva_06_to_mend_what_i_woke":
			Need(num >= 2, "IT_BjarkiHerbs");
			break;
		case "ragnar_02_borrowed_measure":
			Need(num == 6 || num == 7, "IT_MokraFlyTrap");
			Need(num == 8 || num == 9, "IT_DragonRepellent");
			Need(num == 10, "IT_MeasuringCylinder");
			break;
		case "ragnar_05_book_at_the_bottom":
			Need(num >= 2, "IT_RagnarBook");
			break;
		case "ragnar_06_letter_for_grelka":
			Need(num <= 2, "IT_RagnarLetter");
			break;
		case "grelka_01_lost_runes":
			Need(num >= 4, "IT_GrelkaMistCore");
			break;
		case "grelka_02_sap_collectors":
		{
			int.TryParse(QuestProgress.Var(q, "rfound3"), out var result);
			Need(num == 3, "IT_GrelkaSapCollector", 3 - result);
			Need(num == 6, "ImmersiveTrader_grelka_sap");
			break;
		}
		case "grelka_03_marble_caravan":
			Need(num == 15, "ImmersiveTrader_grelka_marble");
			break;
		case "grelka_04_grandfathers_outpost":
			Need(num >= 3, "IT_GrelkaGrandfatherLetter");
			break;
		case "grelka_06_a_letter_south":
			Need(num <= 1, "IT_GrelkaFirebug");
			Need(num <= 1, "ImmersiveTrader_grelka_eitr");
			break;
		case "bjarki_01_old_cultivator":
			Need(num >= 3, "IT_BjarkiCultivator");
			break;
		case "bjarki_03_kelp_barrels":
			Need(num == 2, "IT_BjarkiBarrel", 3);
			break;
		case "bjarki_06_ask_the_legend":
			Need(num >= 2, "IT_TyrronLetter");
			break;
		case "tyrron_03_banners_on_the_rocks":
		{
			int num2 = 0;
			for (int i = 0; i < 3; i++)
			{
				if (QuestProgress.Var(q, "bf" + i) != null)
				{
					num2++;
				}
			}
			Need(num == 1, "IT_TyrronBanner", num2);
			Need(num == 2, "IT_TyrronBanner", 3);
			break;
		}
		case "tyrron_06_supply_run":
			Need(num >= 2 && num <= 5, "IT_ZenekSupplies");
			break;
		}
		return gone;
		void Need(bool stretch, string prefab, int count = 1)
		{
			if (stretch && count > 0 && ItemCount(prefab) < count)
			{
				gone.Add(prefab);
			}
		}
	}

	internal static bool CarriedMissing(QuestDef q)
	{
		return MissingCarried(q).Count > 0;
	}

	internal static bool CanShortcut(QuestDef q)
	{
		return false;
	}

	internal static bool Shortcut(QuestDef q)
	{
		if (!CanShortcut(q))
		{
			return false;
		}
		string text = SharedName("TrophySerpent");
		if (text != null)
		{
			Player.m_localPlayer.GetInventory().RemoveItem(text, 1);
		}
		QuestProgress.CompleteDirect(q);
		return true;
	}
}
