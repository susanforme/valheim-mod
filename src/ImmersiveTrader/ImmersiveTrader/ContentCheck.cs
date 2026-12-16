using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;
using HypnoCode.Dungeons;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ContentCheck
{
	internal sealed class Result
	{
		internal string Stamp = "";

		internal int Items;

		internal int Quests;

		internal int Objectives;

		internal int Templates;

		internal int Dungeons;

		internal int TemplatePrefabs;

		internal readonly List<string> Fail = new List<string>();

		internal readonly List<string> Warn = new List<string>();

		internal readonly Dictionary<string, List<string>> Issues = new Dictionary<string, List<string>>();

		internal readonly HashSet<string> BadQuests = new HashSet<string>();

		internal readonly HashSet<string> BadItems = new HashSet<string>();

		internal readonly Dictionary<string, int> Total = new Dictionary<string, int>();

		internal int ItemWarnings;
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class SceneAwakePatch
	{
		private static void Postfix()
		{
			try
			{
				Runner.Schedule();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Content check could not be scheduled: " + ex.Message);
			}
		}
	}

	private sealed class Runner : MonoBehaviour
	{
		private static Runner instance;

		internal static void Schedule()
		{
			if (instance == null)
			{
				GameObject gameObject = new GameObject("IT_ContentCheck");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				instance = gameObject.AddComponent<Runner>();
			}
			instance.StopAllCoroutines();
			instance.StartCoroutine(instance.Delayed());
		}

		private IEnumerator Delayed()
		{
			yield return new WaitForSecondsRealtime(25f);
			while (Generating)
			{
				yield return new WaitForSecondsRealtime(2f);
			}
			for (float waited = 25f; waited < 120f; waited += 2f)
			{
				if (WorldReady())
				{
					break;
				}
				yield return new WaitForSecondsRealtime(2f);
			}
			yield return Spread();
			if (Environment.GetEnvironmentVariable("IT_CONTENT_DUMP") == "1")
			{
				try
				{
					Plugin.Log.Check("[ContentCheck] dump written: " + WriteDump(out Result _));
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("[ContentCheck] the dump could not be written: " + ex.Message);
				}
			}
		}
	}

	internal static Result Last;

	private static readonly string[] OurPrefixes = new string[3] { "IT_", "ImmersiveTrader_", "ITD_" };

	private static readonly string[] Templates = new string[4] { "d_crypt", "d_swamp", "d_chasm", "d_ice" };

	internal const float ReadyTimeout = 120f;

	internal const string GeneratingLine = "The world is still generating its locations - check again later.";

	private const long FrameBudget = 8L;

	internal static string[] TemplateNames => Templates;

	internal static bool Generating
	{
		get
		{
			try
			{
				return MultiplayerNetwork.IsServerAuthority && ZoneSystem.instance != null && !ZoneSystem.instance.LocationsGenerated;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	private static void Fail(Result r, string category, string subject, string text)
	{
		r.Fail.Add(text);
		if (!r.Issues.TryGetValue(category, out List<string> value))
		{
			value = (r.Issues[category] = new List<string>());
		}
		value.Add(text);
		if (subject != null)
		{
			if (category == "Quests")
			{
				r.BadQuests.Add(subject);
			}
			else
			{
				r.BadItems.Add(subject);
			}
		}
	}

	private static bool Ours(string name)
	{
		if (name != null)
		{
			return OurPrefixes.Any((string p) => name.StartsWith(p, StringComparison.Ordinal));
		}
		return false;
	}

	internal static bool WorldReady()
	{
		try
		{
			if (MultiplayerNetwork.IsServerAuthority)
			{
				return CampWatchdog.FirstPassDone;
			}
			return Player.m_localPlayer != null && TraderLocationDirectory.HasServerList;
		}
		catch (Exception)
		{
			return true;
		}
	}

	internal static Result Run()
	{
		Result result = new Result
		{
			Stamp = DateTime.Now.ToString("HH:mm:ss")
		};
		Safe(result, "items", Items(result, null));
		Safe(result, "quests", QuestsCheck(result, null));
		Safe(result, "dungeons", DungeonsCheck(result, null));
		Last = result;
		return result;
	}

	private static IEnumerator Spread()
	{
		ZNetScene scene = ZNetScene.instance;
		Result r = new Result
		{
			Stamp = DateTime.Now.ToString("HH:mm:ss")
		};
		IEnumerator steps = Everything(r);
		Stopwatch watch = Stopwatch.StartNew();
		while (steps.MoveNext())
		{
			if (watch.ElapsedMilliseconds >= 8)
			{
				yield return null;
				if (ZNetScene.instance != scene)
				{
					break;
				}
				watch.Restart();
			}
		}
	}

	private static IEnumerator Everything(Result r)
	{
		IEnumerator items = Guarded(r, "items", Items(r, null));
		while (items.MoveNext())
		{
			yield return null;
		}
		IEnumerator quests = Guarded(r, "quests", QuestsCheck(r, null));
		while (quests.MoveNext())
		{
			yield return null;
		}
		IEnumerator dungeons = Guarded(r, "dungeons", DungeonsCheck(r, null));
		while (dungeons.MoveNext())
		{
			yield return null;
		}
		Last = r;
		WorldCheck.Report report = new WorldCheck.Report
		{
			Stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
		};
		IEnumerator sections = WorldCheck.Sections(r, report);
		while (sections.MoveNext())
		{
			yield return null;
		}
		WorldCheck.Say(r, report, force: false);
		if (Environment.GetEnvironmentVariable("IT_CONTENT_DUMP") == "1")
		{
			Plugin.Log.Check($"[ContentCheck] {r.Items} items, {r.Quests} quests ({r.Objectives} objectives), {r.Templates} templates ({r.TemplatePrefabs} prefabs), {r.Dungeons} dungeons: {r.Fail.Count} FAIL, {r.Warn.Count} warn.");
		}
	}

	private static IEnumerator Guarded(Result r, string part, IEnumerator steps)
	{
		while (true)
		{
			try
			{
				if (!steps.MoveNext())
				{
					break;
				}
			}
			catch (Exception ex)
			{
				string category;
				if (part == "quests")
				{
					category = "Quests";
				}
				else
				{
					category = ((part == "dungeons") ? "Dungeons" : "Items");
				}
				Fail(r, category, null, "the " + part + " check itself failed: " + ex.Message);
				break;
			}
			yield return null;
		}
	}

	private static void Safe(Result r, string part, IEnumerator steps)
	{
		IEnumerator enumerator = Guarded(r, part, steps);
		while (enumerator.MoveNext())
		{
		}
	}

	private static IEnumerator Items(Result r, List<string> dump)
	{
		ObjectDB db = ObjectDB.instance;
		if (db == null)
		{
			r.Warn.Add("items: ObjectDB is not there yet");
			yield break;
		}
		ZNetScene scene = ZNetScene.instance;
		int reference = WorldItemPhysics.ReferenceItemLayer();
		HashSet<string> gear = CreatureGear();
		HashSet<string> seen = new HashSet<string>();
		yield return null;
		GameObject[] array = db.m_items.ToArray();
		foreach (GameObject go in array)
		{
			if (go == null || !Ours(go.name))
			{
				continue;
			}
			yield return null;
			r.Items++;
			string name = go.name;
			string text = WorldCheck.ItemCategory(name);
			r.Total[text] = (r.Total.TryGetValue(text, out var value) ? value : 0) + 1;
			bool flag = gear.Contains(name);
			if (!seen.Add(name))
			{
				Fail(r, text, name, "item " + name + ": two items in the ObjectDB with this name");
			}
			if (name.IndexOfAny(new char[5] { ' ', '(', ')', '[', ']' }) >= 0)
			{
				Fail(r, text, name, "item " + name + ": the name has a space or a bracket (the game cuts a prefab name there)");
			}
			ItemDrop component = go.GetComponent<ItemDrop>();
			if (component == null || component.m_itemData == null || component.m_itemData.m_shared == null)
			{
				Fail(r, text, name, "item " + name + ": no ItemDrop");
				continue;
			}
			ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
			bool flag2 = shared.m_icons != null && shared.m_icons.Length != 0 && shared.m_icons[0] != null;
			if (!flag2 && !flag)
			{
				Fail(r, text, name, "item " + name + ": no icon (an empty icon list crashes the inventory every frame)");
			}
			if (string.IsNullOrEmpty(shared.m_name))
			{
				Fail(r, text, name, "item " + name + ": no name");
			}
			if (go.GetComponent<ZNetView>() == null && !flag)
			{
				Fail(r, text, name, "item " + name + ": no ZNetView (it cannot be dropped in the world)");
			}
			if (scene != null && scene.GetPrefab(name) == null && !flag)
			{
				Fail(r, text, name, "item " + name + ": not in the scene's prefab list (it cannot be spawned or dropped)");
			}
			if (text == "Food" && shared.m_food + shared.m_foodStamina + shared.m_foodEitr <= 0f)
			{
				Fail(r, text, name, "item " + name + ": a food with no health, stamina or Eitr");
			}
			if (shared.m_maxStackSize < 1)
			{
				Fail(r, text, name, $"item {name}: stack size {shared.m_maxStackSize}");
			}
			Collider[] componentsInChildren = go.GetComponentsInChildren<Collider>(includeInactive: true);
			int num = componentsInChildren.Count((Collider c) => !c.isTrigger);
			if (reference >= 0 && componentsInChildren.Any((Collider c) => !c.isTrigger && c.gameObject.layer != reference && LayerMask.LayerToName(c.gameObject.layer) == "Default"))
			{
				r.Warn.Add("item " + name + ": a solid collider on the Default layer (players push it about like a loose box; a plain item is on '" + LayerMask.LayerToName(reference) + "')");
			}
			if (num == 0 && go.GetComponent<Rigidbody>() != null && !flag)
			{
				r.Warn.Add("item " + name + ": a Rigidbody but no solid collider (it falls through the ground)");
			}
			string text2 = "-";
			if (!flag && ItemKit.BelongsToQuests(name))
			{
				ItemRole? itemRole = ItemKit.RoleOf(name, shared);
				if (!ItemKit.TryDeclared(name, out var role))
				{
					Fail(r, text, name, "item " + name + ": no declared role (made without ItemKit.Apply/Declare: is it a quest item, carried by the quests, or loot?)");
					text2 = "UNDECLARED";
				}
				else
				{
					text2 = role.ToString();
					if (role == ItemRole.Quest && !shared.m_questItem)
					{
						Fail(r, text, name, "item " + name + ": declared Quest but the game's quest flag is off");
					}
					if (role != ItemRole.Quest && shared.m_questItem)
					{
						Fail(r, text, name, $"item {name}: declared {role} but the game's quest flag is on");
					}
					if (itemRole != role)
					{
						Fail(r, text, name, $"item {name}: declared {role}, the rules read it as {itemRole}");
					}
				}
			}
			if (dump != null)
			{
				string text3 = ((componentsInChildren.Length != 0) ? string.Join("/", from x in componentsInChildren.Select((Collider c) => LayerMask.LayerToName(c.gameObject.layer)).Distinct()
					orderby x
					select x) : LayerMask.LayerToName(go.layer));
				dump.Add($"I\t{name}\tcreatureOnly={flag}\trole={text2}\ttype={shared.m_itemType}\tquest={shared.m_questItem}\tteleport={shared.m_teleportable}\tweight={shared.m_weight:0.##}\tstack={shared.m_maxStackSize}\tvalue={shared.m_value}" + $"\tlayer={text3}\tcolliders={num}+{componentsInChildren.Length - num}\trigidbody={go.GetComponent<Rigidbody>() != null}\tznet={go.GetComponent<ZNetView>() != null}" + "\ticon=" + (flag2 ? (shared.m_icons[0].rect.width + "x" + shared.m_icons[0].rect.height) : "none") + "\tstatus=" + ((shared.m_consumeStatusEffect != null) ? shared.m_consumeStatusEffect.name : "-"));
			}
		}
	}

	private static void ForeignQuestItems(List<string> dump)
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || dump == null)
		{
			return;
		}
		foreach (GameObject item in instance.m_items)
		{
			if (!(item == null) && !ItemKit.BelongsToQuests(item.name))
			{
				ItemDrop component = item.GetComponent<ItemDrop>();
				if (component?.m_itemData?.m_shared != null && component.m_itemData.m_shared.m_questItem)
				{
					dump.Add("F\t" + item.name + "\tquest-flagged item outside the IT_ rules (it cannot be thrown on the ground)");
				}
			}
		}
	}

	private static HashSet<string> CreatureGear()
	{
		HashSet<string> gear = new HashSet<string>(StringComparer.Ordinal);
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return gear;
		}
		foreach (GameObject prefab in instance.m_prefabs)
		{
			Humanoid humanoid = ((prefab != null) ? prefab.GetComponent<Humanoid>() : null);
			if (humanoid == null)
			{
				continue;
			}
			Add(humanoid.m_defaultItems);
			Add(humanoid.m_randomWeapon);
			Add(humanoid.m_randomArmor);
			Add(humanoid.m_randomShield);
			if (humanoid.m_randomSets == null)
			{
				continue;
			}
			Humanoid.ItemSet[] randomSets = humanoid.m_randomSets;
			foreach (Humanoid.ItemSet itemSet in randomSets)
			{
				if (itemSet != null)
				{
					Add(itemSet.m_items);
				}
			}
		}
		return gear;
		void Add(GameObject[] list)
		{
			if (list != null)
			{
				foreach (GameObject gameObject in list)
				{
					if (gameObject != null)
					{
						gear.Add(gameObject.name);
					}
				}
			}
		}
	}

	private static bool Stampable(string prefab)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance != null && instance.GetPrefab(prefab) != null)
		{
			return true;
		}
		if (ObjectDB.instance != null && ObjectDB.instance.GetItemPrefab(prefab) != null)
		{
			return true;
		}
		if (PieceBundle.Find(prefab) != null)
		{
			return true;
		}
		if (WaterSource.PrefabKnown(prefab))
		{
			return true;
		}
		ZoneSystem instance2 = ZoneSystem.instance;
		if (instance2 != null)
		{
			foreach (ZoneSystem.ZoneLocation location in instance2.m_locations)
			{
				if (string.Equals(location.m_name, prefab, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool ItemThere(string prefab)
	{
		if (string.IsNullOrEmpty(prefab))
		{
			return true;
		}
		if (ObjectDB.instance != null)
		{
			return ObjectDB.instance.GetItemPrefab(prefab) != null;
		}
		return false;
	}

	private static IEnumerator QuestsCheck(Result r, List<string> dump)
	{
		ObjectDB instance = ObjectDB.instance;
		ZNetScene scene = ZNetScene.instance;
		if (instance == null)
		{
			r.Warn.Add("quests: ObjectDB is not there yet");
			yield break;
		}
		bool server = ZNet.instance != null && ZNet.instance.IsServer();
		QuestDef[] array = QuestCatalog.All.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			QuestDef quest = array[i];
			yield return null;
			r.Quests++;
			HashSet<string> seenItems = new HashSet<string>();
			foreach (RewardDef reward in quest.Rewards)
			{
				Item(reward.Prefab, "reward");
			}
			foreach (RewardDef item in quest.GiveOnAccept)
			{
				Item(item.Prefab, "given on accept");
			}
			for (int j = 0; j < quest.Objectives.Count; j++)
			{
				ObjectiveDef objectiveDef = quest.Objectives[j];
				r.Objectives++;
				string text = "objective " + j + " " + objectiveDef.Kind;
				Item(objectiveDef.Item, text);
				Item(objectiveDef.GiveItem, text);
				Item(objectiveDef.NeedItem, text);
				foreach (RewardDef need in objectiveDef.Needs)
				{
					Item(need.Prefab, text);
				}
				foreach (SpawnDef item2 in objectiveDef.Spawns.Concat(objectiveDef.Extras))
				{
					if (scene != null && scene.GetPrefab(item2.Prefab) == null)
					{
						Fail(r, "Quests", quest.Id, "quest " + quest.Id + " (" + text + "): the creature \"" + item2.Prefab + "\" is not in the scene");
					}
				}
				if (!string.IsNullOrEmpty(objectiveDef.Creature) && scene != null && objectiveDef.Kind != ObjectiveKind.KillCount && objectiveDef.Kind != ObjectiveKind.KillTally && scene.GetPrefab(objectiveDef.Creature) == null)
				{
					r.Warn.Add("quest " + quest.Id + " (" + text + "): the creature \"" + objectiveDef.Creature + "\" is not in the scene");
				}
				if (objectiveDef.Kind == ObjectiveKind.ReachNear && objectiveDef.PlaceKey != "t" && !(quest.Id == "grelka_03_marble_caravan"))
				{
					r.Warn.Add("quest " + quest.Id + " (" + text + "): ReachNear reads its own key \"" + objectiveDef.PlaceKey + "\"");
				}
			}
			dump?.Add($"Q\t{quest.Id}\ttrader={quest.TraderId}\tprereq={quest.PreReqId}\trep={quest.MinReputation}\tobjectives={quest.Objectives.Count}\t" + string.Join(",", quest.Objectives.Select((ObjectiveDef o) => o.Kind.ToString() + (o.OwnSite ? ("(" + o.SiteKey + ")") : ""))) + "\trewards=" + string.Join(",", quest.Rewards.Select((RewardDef x) => x.Prefab + "x" + x.Amount)));
			if (server && QuestFind.HasOwnPlace(quest.Id))
			{
				Vector2? vector = QuestFind.OwnPlace(quest.Id, out var known);
				if (known && !vector.HasValue)
				{
					Fail(r, "Quests", quest.Id, "quest " + quest.Id + ": this world has no place for it (" + QuestFind.OwnPlaceLack(quest.Id) + "), the quest cannot find its place");
				}
			}
			else if (server && QuestWorld.NeedsBuilding(quest.Id) && ZoneSystem.instance != null && WorldGenerator.instance != null)
			{
				QuestFind.Spec spec = QuestFind.SpecOf(quest.Id);
				int num = 0;
				foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
				{
					string name = value.m_location?.m_prefabName;
					if (name != null && spec.Names.Any((string x) => (!spec.Exact) ? (name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0) : string.Equals(name, x, StringComparison.OrdinalIgnoreCase)) && (spec.Biome == Heightmap.Biome.None || WorldGenerator.instance.GetBiome(value.m_position.x, value.m_position.z) == spec.Biome))
					{
						num++;
					}
				}
				if (num == 0)
				{
					Fail(r, "Quests", quest.Id, "quest " + quest.Id + ": no " + string.Join("/", spec.Names) + ((spec.Biome != Heightmap.Biome.None) ? (" in " + spec.Biome) : "") + " in this world, the quest cannot find its place");
				}
				else if (num < 3)
				{
					r.Warn.Add(string.Format("quest {0}: only {1} {2} in {3} in this world", quest.Id, num, string.Join("/", spec.Names), spec.Biome));
				}
			}
			void Item(string prefab, string where)
			{
				if (!string.IsNullOrEmpty(prefab) && seenItems.Add(where + prefab) && !ItemThere(prefab))
				{
					Fail(r, "Quests", quest.Id, "quest " + quest.Id + " (" + where + "): the item \"" + prefab + "\" does not exist");
				}
			}
		}
	}

	private static IEnumerator DungeonsCheck(Result r, List<string> dump)
	{
		_ = ZNetScene.instance;
		string[] templates = Templates;
		foreach (string name in templates)
		{
			yield return null;
			RoomTemplateFile roomTemplateFile = Blueprints.Find(name);
			if (roomTemplateFile == null)
			{
				Fail(r, "Dungeons", name, "dungeon template " + name + " is not in the DLL");
				continue;
			}
			r.Templates++;
			SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.Ordinal);
			SortedDictionary<string, int> sortedDictionary = new SortedDictionary<string, int>(StringComparer.Ordinal);
			HashSet<string> hashSet = new HashSet<string>();
			foreach (TemplateObject @object in roomTemplateFile.Objects)
			{
				if (@object.Prefab.StartsWith("testdung_mark_", StringComparison.OrdinalIgnoreCase))
				{
					string key = @object.Prefab.Substring("testdung_mark_".Length).ToLowerInvariant();
					sortedDictionary[key] = ((!sortedDictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
				}
				else if (hashSet.Add(@object.Prefab) && !Stampable(@object.Prefab))
				{
					sortedSet.Add(@object.Prefab);
				}
			}
			r.TemplatePrefabs += hashSet.Count;
			if (sortedSet.Count > 0)
			{
				Fail(r, "Dungeons", name, $"dungeon template {name}: {sortedSet.Count} prefab(s) are not in the scene (the room would be built with holes): " + string.Join(", ", sortedSet.Take(12)) + ((sortedSet.Count > 12) ? ", ..." : ""));
			}
			dump?.Add($"T\t{name}\tobjects={roomTemplateFile.Objects.Count}\tprefabs={hashSet.Count}\tmarkers=" + string.Join(",", sortedDictionary.Select((KeyValuePair<string, int> p) => p.Key + "x" + p.Value)));
		}
		yield return null;
		foreach (TraderDungeon d in TraderDungeonApi.All())
		{
			r.Dungeons++;
			if (!TraderRegistry.Traders.Any((TraderDefinition t) => t.Id == d.TraderId))
			{
				Fail(r, "Dungeons", d.Id, "dungeon " + d.Id + ": the trader \"" + d.TraderId + "\" does not exist");
			}
			if (d.StartAt == null)
			{
				Fail(r, "Dungeons", d.Id, "dungeon " + d.Id + ": no way to start it");
			}
			dump?.Add(string.Format("D\t{0}\ttrader={1}\tminutes={2}\tcooldown={3}\treputations={4}", d.Id, d.TraderId, d.DurationMinutes, d.CurrentCooldownDays, string.Join(",", d.LevelReputation ?? new int[0])));
		}
	}

	internal static string Dump(out Result r)
	{
		Result result = new Result
		{
			Stamp = DateTime.Now.ToString("HH:mm:ss")
		};
		List<string> list = new List<string>();
		Safe(result, "items", Items(result, list));
		try
		{
			ForeignQuestItems(list);
		}
		catch (Exception ex)
		{
			Fail(result, "Items", null, "the foreign quest items check itself failed: " + ex.Message);
		}
		Safe(result, "quests", QuestsCheck(result, list));
		Safe(result, "dungeons", DungeonsCheck(result, list));
		Last = result;
		r = result;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# ImmersiveTrader " + Plugin.ModVersion + " content dump (compare two dumps; a line that changed is a change in the content)");
		foreach (string item in list.OrderBy((string l) => l, StringComparer.Ordinal))
		{
			stringBuilder.AppendLine(item);
		}
		return stringBuilder.ToString();
	}

	internal static string WriteDump(out Result r)
	{
		string contents = Dump(out r);
		string text = Path.Combine(Paths.BepInExRootPath, "IT-content-dump.txt");
		File.WriteAllText(text, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return text;
	}

	internal static void Command(string[] rest, Terminal c)
	{
		Result r;
		if (rest.Length != 0 && rest[0].Equals("dump", StringComparison.OrdinalIgnoreCase))
		{
			string text = WriteDump(out r);
			WorldCheck.Publish(r, force: true);
			c.AddString("Content dump written: " + text);
		}
		else
		{
			r = Run();
			WorldCheck.Publish(r, force: true);
		}
		c.AddString($"Content check: {r.Items} items, {r.Quests} quests ({r.Objectives} objectives), {r.Templates} templates, {r.Dungeons} dungeons: {r.Fail.Count} FAIL, {r.Warn.Count} warn.");
		if (WorldCheck.Last != null)
		{
			foreach (string line in WorldCheck.Last.Lines)
			{
				c.AddString(line);
			}
			foreach (string problem in WorldCheck.Last.Problems)
			{
				c.AddString(problem);
			}
			if (WorldCheck.Last.NeedsHelp)
			{
				foreach (string item in WorldCheck.HelpLines())
				{
					c.AddString(item);
				}
			}
			c.AddString("Everything in full: BepInEx\\ImmersiveTrader-check.txt");
		}
		foreach (string item2 in r.Fail)
		{
			c.AddString("FAIL " + item2);
		}
		foreach (string item3 in r.Warn.Take(30))
		{
			c.AddString("warn " + item3);
		}
		if (r.Warn.Count > 30)
		{
			c.AddString("... " + (r.Warn.Count - 30) + " more warnings (in the log)");
		}
	}

	internal static void Report(StringBuilder sb)
	{
		sb.AppendLine("--- Content check (Immersive Trader) ---");
		if (Generating)
		{
			sb.AppendLine("The world is still generating its locations - check again later.");
			sb.AppendLine();
			return;
		}
		if (WorldCheck.Last != null)
		{
			foreach (string line in WorldCheck.Last.Lines)
			{
				sb.AppendLine(line);
			}
			foreach (string problem in WorldCheck.Last.Problems)
			{
				sb.AppendLine(problem);
			}
		}
		Result last = Last;
		if (last == null)
		{
			sb.AppendLine("(not run yet in this session)");
		}
		else
		{
			sb.AppendLine($"at {last.Stamp}: {last.Items} items, {last.Quests} quests ({last.Objectives} objectives), {last.Templates} templates, {last.Dungeons} dungeons: {last.Fail.Count} FAIL, {last.Warn.Count} warn");
			foreach (string item in last.Fail)
			{
				sb.AppendLine("FAIL " + item);
			}
			foreach (string item2 in last.Warn.Take(20))
			{
				sb.AppendLine("warn " + item2);
			}
		}
		sb.AppendLine();
	}
}
