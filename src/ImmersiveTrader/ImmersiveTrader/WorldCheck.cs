using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using HypnoCode;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using ImmersiveTrader.Roots;

namespace ImmersiveTrader;

internal static class WorldCheck
{
	internal sealed class Report
	{
		internal readonly List<string> Lines = new List<string>();

		internal readonly List<string> Problems = new List<string>();

		internal string Stamp = "";

		internal readonly Dictionary<string, (int Good, int Total)> Counts = new Dictionary<string, (int, int)>(StringComparer.Ordinal);

		internal readonly HashSet<string> Failed = new HashSet<string>(StringComparer.Ordinal);

		internal bool NeedsHelp => Problems.Any((string p) => p.IndexOf(": possible clash with us on ", StringComparison.Ordinal) < 0);
	}

	internal sealed class ReputationInfo
	{
		internal int Lines;

		internal int Entries;

		internal int Here;

		internal string? WorldId;

		internal Dictionary<string, int> ByWorld = new Dictionary<string, int>();

		internal bool Pending;

		internal bool NewWorld;
	}

	private const string ClashText = ": possible clash with us on ";

	internal static Report? Last;

	internal static ReputationInfo? ReputationRead;

	private static string _lastSignature = "";

	internal const int LegendarySites = 16;

	internal static readonly List<(string Name, string Item)> RecipesExpected = new List<(string, string)>();

	internal static readonly List<string> RecipesRejected = new List<string>();

	private static readonly object NotesGate = new object();

	private static readonly List<string> ConfigNotes = new List<string>();

	private static readonly List<string> StateNotes = new List<string>();

	private static HashSet<string>? _garden;

	private static Report? _building;

	private static readonly string[] TableLines = new string[10] { "Camps:", "Quests:", "Dungeons:", "Recipes:", "Food:", "Items:", "Quest items:", "Garden:", "Ships:", "Scrolls:" };

	private static readonly List<string> Findings = new List<string>();

	internal static void RecipeTried(string name, string item)
	{
		RecipesExpected.Add((name, item));
	}

	internal static void RecipeRejected(string name, string why)
	{
		RecipesRejected.Add(name + ": " + why);
	}

	internal static void ConfigNote(string text)
	{
		Plugin.Log.LogDebug(text);
		lock (NotesGate)
		{
			if (ConfigNotes.Count < 30 && !ConfigNotes.Contains(text))
			{
				ConfigNotes.Add(text);
			}
		}
	}

	internal static void StateNote(string text)
	{
		Plugin.Log.LogDebug(text);
		lock (NotesGate)
		{
			if (StateNotes.Count < 60 && !StateNotes.Contains(text))
			{
				StateNotes.Add(text);
			}
		}
	}

	internal static string ItemCategory(string n)
	{
		if (n.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
		{
			return "Scrolls";
		}
		if (n.StartsWith("IT_Ship_", StringComparison.Ordinal) || n == "IT_ShipRepairKit")
		{
			return "Ships";
		}
		if (Regex.IsMatch(n, "^IT_F\\d+_"))
		{
			return "Food";
		}
		if (ItemKit.TryDeclared(n, out var role) && role == ItemRole.Quest)
		{
			return "Quest items";
		}
		if (_garden == null)
		{
			_garden = new HashSet<string>(GardenObjects.Ids.Select((string i) => "IT_" + i).Concat(PlantCatalog.Items.Select((PlantItem p) => p.Prefab)), StringComparer.Ordinal);
		}
		if (!_garden.Contains(n))
		{
			return "Items";
		}
		return "Garden";
	}

	private static void Count(string row, int good, int total)
	{
		if (_building != null)
		{
			_building.Counts[row] = (Math.Max(0, good), total);
		}
	}

	internal static Report Build(ContentCheck.Result r)
	{
		Report report = new Report
		{
			Stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
		};
		IEnumerator enumerator = Sections(r, report);
		while (enumerator.MoveNext())
		{
		}
		return report;
	}

	internal static IEnumerator Sections(ContentCheck.Result r, Report rep)
	{
		List<KeyValuePair<string, List<string>>> byKind = new List<KeyValuePair<string, List<string>>>();
		Section("Camps", () => ((string Text, List<string> Problems))CampsLine());
		yield return null;
		Section("Quests", () => ((string Text, List<string> Problems))QuestsLine(r));
		yield return null;
		Section("Dungeons", () => ((string Text, List<string> Problems))DungeonsLine(r));
		yield return null;
		Section("Recipes", () => ((string Text, List<string> Problems))RecipesLine());
		yield return null;
		Section("Food", () => ((string Text, List<string> Problems))FoodLine(r));
		yield return null;
		Section("Items", () => ((string Text, List<string> Problems))ItemsLine(r, "Items", "Items"));
		yield return null;
		Section("Quest items", () => ((string Text, List<string> Problems))QuestItemsLine(r));
		yield return null;
		Section("Garden", () => ((string Text, List<string> Problems))GardenLine(r));
		yield return null;
		Section("Ships", () => ((string Text, List<string> Problems))ShipsLine(r));
		yield return null;
		Section("Scrolls", () => ((string Text, List<string> Problems))ScrollsLine(r));
		yield return null;
		Section("Translations", () => ((string Text, List<string> Problems))TranslationsLine());
		yield return null;
		Section("Reputation", () => ((string Text, List<string> Problems))ReputationLine());
		yield return null;
		Section("State", () => ((string Text, List<string> Problems))StateLine());
		yield return null;
		Section("Config", () => ((string Text, List<string> Problems))ConfigLine());
		yield return null;
		Section("Run time", () => ((string Text, List<string> Problems))RunTimeLine());
		yield return null;
		Section("Mods", () => ((string Text, List<string> Problems))ModsLine());
		yield return null;
		foreach (string item2 in r.Warn)
		{
			string kind;
			if (item2.StartsWith("item", StringComparison.Ordinal))
			{
				kind = "Items";
			}
			else if (item2.StartsWith("quest", StringComparison.Ordinal))
			{
				kind = "Quests";
			}
			else
			{
				kind = (item2.StartsWith("dungeon", StringComparison.Ordinal) ? "Dungeons" : "Content");
			}
			Add(kind, item2);
		}
		foreach (KeyValuePair<string, List<string>> item3 in byKind)
		{
			foreach (string item4 in CompactLines(item3.Value))
			{
				rep.Problems.Add(item3.Key + ": " + item4);
			}
		}
		void Add(string text, string problem)
		{
			KeyValuePair<string, List<string>> item = byKind.FirstOrDefault((KeyValuePair<string, List<string>> p) => p.Key == text);
			if (item.Value == null)
			{
				item = new KeyValuePair<string, List<string>>(text, new List<string>());
				byKind.Add(item);
			}
			item.Value.Add(problem);
		}
		void Section(string name, Func<(string Text, List<string> Problems)> build)
		{
			_building = rep;
			try
			{
				var (item, list) = build();
				rep.Lines.Add(item);
				foreach (string item5 in list)
				{
					Add(name, item5);
				}
			}
			catch (Exception ex)
			{
				rep.Lines.Add(name + ": the check itself failed");
				rep.Failed.Add(name);
				Add(name, "the check itself failed - " + One(ex.ToString()));
			}
			_building = null;
		}
	}

	internal static void Publish(ContentCheck.Result r, bool force)
	{
		Say(r, Build(r), force);
	}

	internal static void Say(ContentCheck.Result r, Report rep, bool force)
	{
		Last = rep;
		string text = string.Join("\n", rep.Lines.Concat(rep.Problems)) + "\n" + HubPart.Armour();
		try
		{
			WriteDetails(rep, r);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug("[IT check] the details file could not be written: " + ex.Message);
		}
		if (!force && text == _lastSignature)
		{
			return;
		}
		_lastSignature = text;
		foreach (string line in rep.Lines)
		{
			if (InTable(line) || line.EndsWith(" Good", StringComparison.Ordinal))
			{
				Plugin.Log.LogDebug(line);
			}
			else
			{
				Plugin.Log.Check(line);
			}
		}
		foreach (string problem in rep.Problems)
		{
			Plugin.Log.LogWarning(problem);
		}
		try
		{
			HubPart.Loaded(rep);
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogWarning("The table of what was loaded could not be written: " + ex2.Message);
		}
	}

	private static bool InTable(string line)
	{
		return TableLines.Any((string start) => line.StartsWith(start, StringComparison.Ordinal));
	}

	private static void WriteDetails(Report rep, ContentCheck.Result r)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# ImmersiveTrader " + Plugin.ModVersion + " world check, " + rep.Stamp);
		foreach (string line in rep.Lines)
		{
			stringBuilder.AppendLine(line);
		}
		foreach (string problem in rep.Problems)
		{
			stringBuilder.AppendLine(problem);
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Failures of the content check");
		if (r.Fail.Count == 0)
		{
			stringBuilder.AppendLine("none");
		}
		foreach (string item in r.Fail)
		{
			stringBuilder.AppendLine("FAIL " + item);
		}
		File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "ImmersiveTrader-check.txt"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}

	private static string One(string text)
	{
		return Regex.Replace(text ?? "", "\\s+", " ").Trim();
	}

	private static string Ranges(List<int> numbers)
	{
		List<string> list = new List<string>();
		List<int> list2 = numbers.OrderBy((int x) => x).ToList();
		int num = 0;
		while (num < list2.Count)
		{
			int num2;
			for (num2 = num; num2 + 1 < list2.Count && list2[num2 + 1] == list2[num2] + 1; num2++)
			{
			}
			if (num2 - num >= 2)
			{
				list.Add(list2[num] + "-" + list2[num2]);
			}
			else
			{
				for (int num3 = num; num3 <= num2; num3++)
				{
					list.Add(list2[num3].ToString());
				}
			}
			num = num2 + 1;
		}
		return string.Join("/", list);
	}

	private static string StripKind(string text)
	{
		return Regex.Replace(text, "^(item|quest|dungeon template|dungeon) ", "");
	}

	private static List<string> CompactLines(List<string> problems)
	{
		List<string> list = new List<string>();
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		List<string> list2 = new List<string>();
		foreach (string item in problems.Select(One).Select(StripKind))
		{
			Match match = Regex.Match(item, "^([\\w\\.\\-/]+): (.+)$");
			if (!match.Success)
			{
				if (!list2.Contains(item))
				{
					list2.Add(item);
				}
				continue;
			}
			string value = match.Groups[2].Value;
			if (!dictionary.TryGetValue(value, out var value2))
			{
				value2 = (dictionary[value] = new List<string>());
				list.Add(value);
			}
			if (!value2.Contains(match.Groups[1].Value))
			{
				value2.Add(match.Groups[1].Value);
			}
		}
		foreach (string item2 in list)
		{
			list2.Add(string.Join(", ", dictionary[item2]) + ": " + item2);
		}
		return list2;
	}

	private static string TraderName(string id)
	{
		return TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id)?.Name ?? id;
	}

	private static string Suspects()
	{
		try
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			MethodInfo[] array = new MethodInfo[4]
			{
				AccessTools.Method(typeof(ObjectDB), "Awake"),
				AccessTools.Method(typeof(ObjectDB), "CopyOtherDB"),
				AccessTools.Method(typeof(ZNetScene), "Awake"),
				AccessTools.Method(typeof(ObjectDB), "UpdateRegisters")
			};
			foreach (MethodInfo methodInfo in array)
			{
				if (methodInfo == null)
				{
					continue;
				}
				HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(methodInfo);
				if (patchInfo == null)
				{
					continue;
				}
				foreach (string owner in patchInfo.Owners)
				{
					if (IsForeign(owner))
					{
						hashSet.Add(owner);
					}
				}
			}
			return (hashSet.Count == 0) ? "" : (" (possibly: " + string.Join(", ", hashSet) + ")");
		}
		catch
		{
			return "";
		}
	}

	private static bool IsForeign(string owner)
	{
		if (!string.IsNullOrEmpty(owner) && owner != "p0kahontazz.immersivetrader" && !owner.StartsWith("com.jotunn", StringComparison.OrdinalIgnoreCase) && !owner.StartsWith("p0kahontazz.", StringComparison.OrdinalIgnoreCase))
		{
			return !owner.StartsWith("com.valheim.jotunn", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static (string, List<string>) CampsLine()
	{
		List<string> list = new List<string>();
		List<TraderDefinition> list2 = TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary).ToList();
		bool isServerAuthority = MultiplayerNetwork.IsServerAuthority;
		if (!isServerAuthority && !TraderLocationDirectory.HasServerList && TraderLocationDirectory.FromWorld().Count == 0)
		{
			return ("Camps: n/a (the server's list of camps has not arrived) / Legendary spots: server only", list);
		}
		List<string> list3 = (from t in list2
			where !TraderLocationDirectory.TryGet(t.Id, out var _)
			select t.Name).ToList();
		Count("Camps", list2.Count - list3.Count, list2.Count);
		string text = $"Camps: {list2.Count - list3.Count}/{list2.Count}" + ((list3.Count > 0) ? (" (missing: " + string.Join(", ", list3) + ")") : "");
		if (isServerAuthority && list3.Count > 0)
		{
			text += ExistingWorldCampGeneration.SearchNote();
		}
		if (list3.Count > 0)
		{
			list.Add(string.Join(", ", list3) + ": no place in this world (the camps were not placed: no room, or a world made before they were added)");
		}
		try
		{
			foreach (string item in TraderPlacementCheck.Report())
			{
				if (item.StartsWith("VIOLATION", StringComparison.Ordinal) || item.StartsWith("LAVA CAMP", StringComparison.Ordinal) || item.StartsWith("WET CAMP", StringComparison.Ordinal))
				{
					list.Add(item);
				}
			}
		}
		catch (Exception)
		{
		}
		if (isServerAuthority)
		{
			foreach (string item2 in CampWatchdog.Problems())
			{
				list.Add(item2);
			}
		}
		string text2 = "server only";
		if (isServerAuthority && ZoneSystem.instance != null)
		{
			int good = Enumerable.Count(ZoneSystem.instance.m_locationInstances.Values, (ZoneSystem.LocationInstance i) => (i.m_location?.m_prefabName ?? "").StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal));
			text2 = good + "/" + 16;
			Count("Legendary spots", good, 16);
		}
		if (isServerAuthority && !CampWatchdog.FirstPassDone)
		{
			text += " (the camp watchdog had not finished)";
		}
		return (text + " / Legendary spots: " + text2, list);
	}

	private static (string, List<string>) QuestsLine(ContentCheck.Result r)
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> source = (r.Issues.TryGetValue("Quests", out List<string> value) ? value : new List<string>());
		List<(string, List<string>)> list3 = new List<(string, List<string>)>();
		foreach (IGrouping<string, QuestDef> item2 in from questDef in QuestCatalog.All
			group questDef by questDef.TraderId)
		{
			List<int> list4 = new List<int>();
			List<(int, string)> list5 = new List<(int, string)>();
			int num = 0;
			foreach (QuestDef q in item2)
			{
				num++;
				if (!r.BadQuests.Contains(q.Id))
				{
					list4.Add(num);
					continue;
				}
				string text = source.FirstOrDefault((string x) => x.StartsWith("quest " + q.Id + " ", StringComparison.Ordinal) || x.StartsWith("quest " + q.Id + ":", StringComparison.Ordinal)) ?? "";
				int num2 = text.IndexOf("): ", StringComparison.Ordinal);
				if (num2 < 0)
				{
					num2 = text.IndexOf(": ", StringComparison.Ordinal);
				}
				text = ((num2 >= 0) ? text.Substring(num2 + 2) : text);
				list5.Add((num, text));
			}
			foreach (IGrouping<string, (int, string)> same in list5.GroupBy(((int Index, string Why) b) => b.Why))
			{
				(string, List<string>) item = list3.FirstOrDefault(((string Why, List<string> Segments) x) => x.Why == same.Key);
				if (item.Item2 == null)
				{
					item = (same.Key, new List<string>());
					list3.Add(item);
				}
				item.Item2.Add(TraderName(item2.Key) + " " + string.Join(", ", same.Select(((int Index, string Why) b) => b.Index)));
			}
			if (list4.Count > 0)
			{
				list.Add(TraderName(item2.Key) + " " + Ranges(list4) + " Good");
			}
		}
		foreach (var item3 in list3)
		{
			list2.Add(string.Join("; ", item3.Item2) + ((item3.Item1.Length > 0) ? (" - " + item3.Item1) : ""));
		}
		foreach (string item4 in source.Where((string x) => !x.StartsWith("quest ", StringComparison.Ordinal)))
		{
			list2.Add(item4);
		}
		Count("Quests", Enumerable.Count(QuestCatalog.All, (QuestDef questDef) => !r.BadQuests.Contains(questDef.Id)), Enumerable.Count(QuestCatalog.All));
		Count("Traders", QuestCatalog.All.Select((QuestDef questDef) => questDef.TraderId).Distinct().Count(), 0);
		return ("Quests: " + ((list.Count > 0) ? string.Join(" · ", list) : "none Good"), list2);
	}

	private static (string, List<string>) DungeonsLine(ContentCheck.Result r)
	{
		List<string> list = new List<string>();
		string[] templateNames = ContentCheck.TemplateNames;
		foreach (string text in templateNames)
		{
			if (!r.BadItems.Contains(text))
			{
				list.Add(text.Replace("d_", "") + " Good");
			}
		}
		List<string> item = (r.Issues.TryGetValue("Dungeons", out List<string> value) ? new List<string>(value) : new List<string>());
		int dungeons = r.Dungeons;
		int num = Enumerable.Count(TraderDungeonApi.All(), (TraderDungeon d) => r.BadItems.Contains(d.Id));
		list.Add($"registered {dungeons - num}/{dungeons}");
		Count("Dungeons", ContentCheck.TemplateNames.Count((string t) => !r.BadItems.Contains(t)), ContentCheck.TemplateNames.Length);
		Count("Registered", dungeons - num, dungeons);
		return ("Dungeons: " + string.Join(" · ", list), item);
	}

	private static (string, List<string>) RecipesLine()
	{
		List<string> list = new List<string>();
		ObjectDB instance = ObjectDB.instance;
		if (instance == null)
		{
			return ("Recipes: n/a (the item database is not up yet)", list);
		}
		if (RecipesExpected.Count == 0)
		{
			return ("Recipes: n/a (none registered in this session)", list);
		}
		int num = 0;
		foreach (IGrouping<string, (string, string)> group in from e in RecipesExpected
			group e by e.Item)
		{
			List<Recipe> list2 = instance.m_recipes.Where((Recipe x) => x != null && x.m_item != null && x.m_item.name == group.Key).ToList();
			int num2 = group.Count();
			if (list2.Count < num2)
			{
				list.Add($"{group.Key}: {num2 - list2.Count} of {num2} recipe(s) not in the game{Suspects()}");
				num += list2.Count;
				continue;
			}
			foreach (Recipe item in list2)
			{
				List<string> list3 = new List<string>();
				if (item.m_resources == null || item.m_resources.Length == 0)
				{
					list3.Add("no ingredients");
				}
				else
				{
					Piece.Requirement[] resources = item.m_resources;
					foreach (Piece.Requirement requirement in resources)
					{
						if (requirement == null || requirement.m_resItem == null)
						{
							list3.Add("an ingredient is missing from the game");
							break;
						}
					}
				}
				if (item.m_craftingStation == null)
				{
					list3.Add("its crafting station is missing");
				}
				if (!item.m_enabled)
				{
					list3.Add("it is disabled");
				}
				if (list3.Count == 0)
				{
					num++;
					continue;
				}
				list.Add(item.name + " (" + group.Key + "): " + string.Join(", ", list3) + Suspects());
			}
		}
		foreach (string item2 in RecipesRejected)
		{
			list.Add("rejected at registration - " + item2);
		}
		Count("Recipes", Math.Min(num, RecipesExpected.Count), RecipesExpected.Count);
		return ($"Recipes: {Math.Min(num, RecipesExpected.Count)}/{RecipesExpected.Count} Good", list);
	}

	private static (string, List<string>) ItemsLine(ContentCheck.Result r, string category, string label)
	{
		int num = (r.Total.TryGetValue(category, out var value) ? value : 0);
		int num2 = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == category);
		List<string> item = (r.Issues.TryGetValue(category, out List<string> value2) ? new List<string>(value2) : new List<string>());
		Count(label, num - num2, num);
		return ($"{label}: {num - num2}/{num} Good", item);
	}

	private static (string, List<string>) QuestItemsLine(ContentCheck.Result r)
	{
		List<string> list = (from p in ItemKit.Declared
			where p.Value == ItemRole.Quest
			select p.Key).ToList();
		List<string> list2 = MissingItems(list);
		List<string> list3 = (r.Issues.TryGetValue("Quest items", out List<string> value) ? new List<string>(value) : new List<string>());
		foreach (string item in list2)
		{
			list3.Insert(0, item + " is not in the game" + Suspects());
		}
		int num = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == "Quest items");
		Count("Quest items", list.Count - list2.Count - num, list.Count);
		return ($"Quest items: {list.Count - list2.Count - num}/{list.Count} Good", list3);
	}

	private static List<string> MissingItems(IEnumerable<string> prefabs)
	{
		ObjectDB db = ObjectDB.instance;
		if (!(db == null))
		{
			return prefabs.Where((string p) => db.GetItemPrefab(p) == null).ToList();
		}
		return new List<string>();
	}

	private static (string, List<string>) FoodLine(ContentCheck.Result r)
	{
		List<string> list = FoodCatalog.All.SelectMany((FoodDefinition d) => new int[3] { 1, 2, 3 }.Select((int t) => d.WithTier(t).Prefab)).ToList();
		List<string> list2 = MissingItems(list);
		List<string> list3 = (r.Issues.TryGetValue("Food", out List<string> value) ? new List<string>(value) : new List<string>());
		foreach (string item in list2)
		{
			list3.Insert(0, item + " is not in the game" + Suspects());
		}
		int num = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == "Food");
		Count("Food", list.Count - list2.Count - num, list.Count);
		return ($"Food: {list.Count - list2.Count - num}/{list.Count} Good", list3);
	}

	private static (string, List<string>) GardenLine(ContentCheck.Result r)
	{
		List<string> list = GardenObjects.Ids.Select((string i) => "IT_" + i).Concat(PlantCatalog.Items.Select((PlantItem p) => p.Prefab)).ToList();
		List<string> list2 = MissingItems(list);
		List<string> list3 = (r.Issues.TryGetValue("Garden", out List<string> value) ? new List<string>(value) : new List<string>());
		foreach (string item in list2)
		{
			list3.Insert(0, item + " is not in the game" + Suspects());
		}
		int num = Plants.Pieces + GardenObjects.Pieces;
		int num2 = 14;
		if (num < num2)
		{
			list3.Add($"{num2 - num} garden piece(s) were not registered (crops {Plants.Pieces}/6, machines {GardenObjects.Pieces}/8)");
		}
		int num3 = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == "Garden");
		Count("Garden", list.Count - list2.Count - num3, list.Count);
		Count("Garden pieces", Math.Min(num, num2), num2);
		return ($"Garden: items {list.Count - list2.Count - num3}/{list.Count} · pieces {Math.Min(num, num2)}/{num2} Good", list3);
	}

	private static (string, List<string>) ShipsLine(ContentCheck.Result r)
	{
		List<string> list = (from u in ShipUpgrades.All()
			select new ShipUpgrade(u.Part, u.Variant, 1, u.Biome).Prefab).Append("IT_ShipRepairKit").Distinct().ToList();
		List<string> list2 = MissingItems(list);
		List<string> list3 = (r.Issues.TryGetValue("Ships", out List<string> value) ? new List<string>(value) : new List<string>());
		foreach (string item in list2)
		{
			list3.Insert(0, item + " is not in the game" + Suspects());
		}
		int num = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == "Ships");
		Count("Ships", list.Count - list2.Count - num, list.Count);
		return ($"Ships: {list.Count - list2.Count - num}/{list.Count} Good", list3);
	}

	private static (string, List<string>) ScrollsLine(ContentCheck.Result r)
	{
		ObjectDB instance = ObjectDB.instance;
		List<string> list = (from i in EnhancementScrollItems.Enabled.Concat(WardScrolls.Ids)
			select i.ToLowerInvariant()).Distinct().ToList();
		List<string> list2 = (r.Issues.TryGetValue("Scrolls", out List<string> value) ? new List<string>(value) : new List<string>());
		List<string> list3 = MissingItems(list.Select(EnhancementScrollItems.PrefabName));
		foreach (string item in list3)
		{
			list2.Insert(0, item + " is not in the game" + Suspects());
		}
		if (instance != null)
		{
			foreach (string item2 in list)
			{
				if (item2 != "rested" && !EnhancementStatusRegistry.IsRegistered(item2))
				{
					list2.Add("the effect of the scroll " + item2 + " was not registered (the scroll would do nothing)");
				}
			}
		}
		int num = Enumerable.Count(r.BadItems, (string n) => ItemCategory(n) == "Scrolls");
		Count("Scrolls", list.Count - list3.Count - num, list.Count);
		return ($"Scrolls: {list.Count - list3.Count - num}/{list.Count} Good", list2);
	}

	private static (string, List<string>) TranslationsLine()
	{
		List<string> list = new List<string>();
		string text = Tr.Info(out var lines);
		if (text == "English")
		{
			return ("Translations: English (built in)", list);
		}
		if (lines == 0)
		{
			list.Add(text + " has no table: the texts stay English");
		}
		return ($"Translations: {text} {lines} lines" + ((lines > 0) ? " Good" : ""), list);
	}

	private static string NoteAbout(string file)
	{
		lock (NotesGate)
		{
			string prefix = "State file " + file + ": ";
			string text = StateNotes.LastOrDefault((string n) => n.StartsWith(prefix, StringComparison.Ordinal));
			return (text == null) ? "" : text.Substring(prefix.Length).TrimEnd('.');
		}
	}

	private static (string, List<string>) ReputationLine()
	{
		List<string> list = new List<string>();
		if (!MultiplayerNetwork.IsServerAuthority)
		{
			return ("Reputation: held by the server", list);
		}
		try
		{
			TraderReputation.WorldCounts();
		}
		catch (Exception)
		{
		}
		ReputationInfo reputationRead = ReputationRead;
		if (reputationRead == null)
		{
			return ("Reputation: not read yet", list);
		}
		string text = NoteAbout("ImmersiveTrader-reputation.txt");
		string item = string.Format("Reputation: {0} entries for this world (id {1}), {2} in all, loaded from ", reputationRead.Here, reputationRead.WorldId ?? "?", reputationRead.Entries) + ((text.Length > 0) ? text : "the files");
		if (reputationRead.WorldId != null && reputationRead.Here == 0 && reputationRead.ByWorld.Count > 0 && !reputationRead.NewWorld)
		{
			list.Add("this world (id " + reputationRead.WorldId + ") has no entries; the state has entries only under other world ids (" + string.Join(", ", reputationRead.ByWorld.Select((KeyValuePair<string, int> p) => p.Key + "=" + p.Value)) + "); they are read for this world too when the world name is the same");
		}
		if (reputationRead.Pending)
		{
			list.Add("the reputation was read before the world was loaded: the data file will be read again when the world loads");
		}
		return (item, list);
	}

	private static (string, List<string>) StateLine()
	{
		List<string> list = new List<string>();
		if (!MultiplayerNetwork.IsServerAuthority)
		{
			return ("State: server only", list);
		}
		List<string> list2 = StateFile.Describe("ImmersiveTrader");
		int num = Enumerable.Count(list2, (string l) => l.Contains(": data "));
		foreach (string item in list2)
		{
			if (item.Contains("WARNING") || item.Contains("unreadable"))
			{
				list.Add(One(item));
			}
		}
		string text;
		lock (NotesGate)
		{
			text = string.Join(" · ", StateNotes.Where((string n) => !n.StartsWith("State file ImmersiveTrader-reputation.txt: ", StringComparison.Ordinal)).Select(One));
		}
		return ($"State: {num} file(s)" + ((text.Length > 0) ? (" · " + text) : "") + ((list.Count == 0) ? " Good" : ""), list);
	}

	private static (string, List<string>) ConfigLine()
	{
		string text;
		lock (NotesGate)
		{
			text = string.Join(" · ", ConfigNotes.Select(One));
		}
		return ("Config: " + ((text.Length > 0) ? text : "defaults, nothing changed") + " Good", new List<string>());
	}

	internal static List<string> SeenWhilePlaying()
	{
		lock (NotesGate)
		{
			return new List<string>(Findings);
		}
	}

	internal static void Finding(string text)
	{
		lock (NotesGate)
		{
			if (Findings.Count >= 20 || Findings.Contains(text))
			{
				return;
			}
			Findings.Add(text);
		}
		Plugin.Log.LogWarning("Run time: " + text);
		foreach (string item in HelpLines())
		{
			Plugin.Log.LogWarning(item);
		}
	}

	private static (string, List<string>) RunTimeLine()
	{
		List<string> list;
		lock (NotesGate)
		{
			list = new List<string>(Findings);
		}
		return ((list.Count == 0) ? "Run time: nothing seen Good" : $"Run time: {list.Count} possible corruption(s) seen while playing", list);
	}

	internal static List<string> HelpLines()
	{
		string bepInExRootPath = Paths.BepInExRootPath;
		List<string> list = new List<string>();
		list.Add("ImmersiveTrader found something that another mod may have broken. WHAT TO DO:");
		list.Add("  1. In the game open the console (F5), type   hypno report   and press Enter.");
		list.Add("  2. Send the files " + Path.GetFileNameWithoutExtension("Hypnogoogic-report.txt") + " and LogOutput from the folder " + bepInExRootPath + " on the HypnoMODS Discord (http://discord.gg/QygN9rEKEw) and say what happened.");
		return list;
	}

	private static (string, List<string>) ModsLine()
	{
		List<string> list = new List<string>();
		int count = Chainloader.PluginInfos.Count;
		List<string> list2 = new List<string>();
		Compat.Known[] table = Compat.Table;
		foreach (Compat.Known known in table)
		{
			if (known.Does != null && known.Does.ContainsKey("ImmersiveTrader") && Compat.Installed(known, out var _))
			{
				list2.Add(known.Name);
			}
		}
		SortedDictionary<string, int> sortedDictionary = new SortedDictionary<string, int>(StringComparer.Ordinal);
		try
		{
			foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
			{
				HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(item);
				if (patchInfo == null || !patchInfo.Owners.Contains("p0kahontazz.immersivetrader"))
				{
					continue;
				}
				foreach (string item2 in patchInfo.Owners.Where(IsForeign))
				{
					sortedDictionary[item2] = ((!sortedDictionary.TryGetValue(item2, out var value)) ? 1 : (value + 1));
				}
			}
		}
		catch (Exception)
		{
		}
		foreach (PluginInfo value2 in Chainloader.PluginInfos.Values)
		{
			string text = (value2.Metadata?.GUID + " " + value2.Metadata?.Name).ToLowerInvariant();
			if (text.Contains("zen") && text.Contains("modlib"))
			{
				list.Add("Zen.ModLib takes Shift+E: the trader quest window may not open with it (the Quest Log key still works)");
			}
		}
		int count2 = list.Count;
		try
		{
			list.AddRange(ClashLines());
		}
		catch (Exception ex2)
		{
			list.Add("the check of the other mods' patches failed - " + One(ex2.Message));
		}
		int num = list.Count - count2;
		return ($"Mods: {count} loaded" + ((list2.Count > 0) ? (" · known: " + string.Join(", ", list2)) : "") + ((sortedDictionary.Count > 0) ? (" · patching the same methods as we do: " + string.Join(", ", from p in sortedDictionary
			orderby p.Value descending
			select p.Key + " " + p.Value)) : "") + ((num > 0) ? $" · possible clashes: {num} mod(s) (one yellow line each, with the methods)" : "") + ((list.Count == 0) ? " · conflicts 0" : ""), list);
	}

	private static List<string> ClashLines()
	{
		SortedDictionary<string, List<string>> sortedDictionary = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
		foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
		{
			HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(item);
			if (patchInfo == null)
			{
				continue;
			}
			bool flag = patchInfo.Prefixes.Any((Patch p) => p.owner == "p0kahontazz.immersivetrader");
			bool flag2 = patchInfo.Transpilers.Any((Patch p) => p.owner == "p0kahontazz.immersivetrader");
			if (!flag && !flag2)
			{
				continue;
			}
			string text = ((item.DeclaringType != null) ? item.DeclaringType.Name : "?") + "." + item.Name;
			foreach (string owner in patchInfo.Owners.Where(IsForeign).Distinct())
			{
				List<string> list = new List<string>();
				if (flag && patchInfo.Prefixes.Any((Patch p) => p.owner == owner && p.PatchMethod != null && p.PatchMethod.ReturnType == typeof(bool)))
				{
					list.Add("its prefix can skip ours");
				}
				if (flag2 && patchInfo.Transpilers.Any((Patch p) => p.owner == owner))
				{
					list.Add("both rewrite the code");
				}
				if (list.Count != 0)
				{
					if (!sortedDictionary.TryGetValue(owner, out var value))
					{
						value = (sortedDictionary[owner] = new List<string>());
					}
					value.Add(text + " (" + string.Join(", ", list) + ")");
				}
			}
		}
		List<string> list3 = new List<string>();
		foreach (KeyValuePair<string, List<string>> item2 in sortedDictionary.OrderByDescending((KeyValuePair<string, List<string>> p) => p.Value.Count).ThenBy((KeyValuePair<string, List<string>> p) => p.Key, StringComparer.Ordinal))
		{
			list3.Add(item2.Key + ": possible clash with us on " + string.Join(", ", item2.Value));
		}
		return list3;
	}

	internal static string PatchedBy(params (Type Type, string Name)[] methods)
	{
		try
		{
			SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.Ordinal);
			for (int i = 0; i < methods.Length; i++)
			{
				(Type Type, string Name) tuple = methods[i];
				Type item = tuple.Type;
				string item2 = tuple.Name;
				MethodInfo methodInfo = AccessTools.Method(item, item2);
				HarmonyLib.Patches patches = ((methodInfo != null) ? Harmony.GetPatchInfo(methodInfo) : null);
				if (patches == null)
				{
					continue;
				}
				foreach (string owner in patches.Owners)
				{
					if (IsForeign(owner))
					{
						sortedSet.Add(owner);
					}
				}
			}
			return (sortedSet.Count == 0) ? "" : (" (patched by: " + string.Join(", ", sortedSet) + ")");
		}
		catch (Exception)
		{
			return "";
		}
	}

	internal static string? PluginOf(Type type)
	{
		try
		{
			foreach (PluginInfo value in Chainloader.PluginInfos.Values)
			{
				if (value.Instance != null && value.Instance.GetType().Assembly == type.Assembly)
				{
					return value.Metadata?.GUID ?? type.Assembly.GetName().Name;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}
}
