using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

public static class TraderActivityRegistry
{
	// Keep the original public field even when the client changes language.
	public static readonly IReadOnlyList<TraderActivityDefinition> Activities = new LocalizedList();

	private sealed class LocalizedList : IReadOnlyList<TraderActivityDefinition>
	{
		private bool chinese;
		private IReadOnlyList<TraderActivityDefinition> activities;

		private IReadOnlyList<TraderActivityDefinition> Current
		{
			get
			{
				bool language = Tr.Chinese;
				if (activities == null || chinese != language)
				{
					activities = Build();
					chinese = language;
				}
				return activities;
			}
		}

		public int Count => Current.Count;
		public TraderActivityDefinition this[int index] => Current[index];
		public IEnumerator<TraderActivityDefinition> GetEnumerator() => Current.GetEnumerator();
		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<TraderActivityDefinition> Offered => Activities.Where((TraderActivityDefinition x) => !x.Retired);

	public static IEnumerable<TraderActivityDefinition> OfferedBy(string traderId)
	{
		return Activities.Where((TraderActivityDefinition x) => x.TraderId == traderId && !x.Retired);
	}

	private static List<TraderActivityDefinition> Build()
	{
		List<TraderActivityDefinition> list = new List<TraderActivityDefinition>();
		Add(list, "midka", "midka_1", "Boar", 10, Skills.SkillType.Knives, "Hunt");
		Add(list, "midka", "midka_2", "Neck", 10, Skills.SkillType.Cooking, "Hunt");
		Add(list, "midka", "midka_3", "Greyling", 10, Skills.SkillType.Crafting, "Hunt");
		Add(list, "midka", "midka_4", "Deer", 8, Skills.SkillType.Run, "Hunt");
		Add(list, "midka", "midka_5", "Boar", 10, Skills.SkillType.Blocking, "Hunt II");
		Add(list, "troldad", "troldad_1", "Greyling", 10, Skills.SkillType.WoodCutting, "Cull");
		Add(list, "troldad", "troldad_2", "Boar", 10, Skills.SkillType.Axes, "Cull");
		Add(list, "troldad", "troldad_3", "Neck", 10, Skills.SkillType.Bows, "Cull");
		Add(list, "troldad", "troldad_4", "Deer", 8, Skills.SkillType.Clubs, "Cull");
		Add(list, "troldad", "troldad_5", "Greyling", 10, Skills.SkillType.Sneak, "Cull II");
		Add(list, "grimvald", "grimvald_1", "Greydwarf_Shaman", 15, Skills.SkillType.Pickaxes, "Hunt");
		Add(list, "grimvald", "grimvald_2", "Greydwarf_Elite", 15, Skills.SkillType.WoodCutting, "Hunt");
		Add(list, "grimvald", "grimvald_3", "Troll", 10, Skills.SkillType.Crafting, "Hunt");
		Add(list, "grimvald", "grimvald_4b", "Bjorn", 8, Skills.SkillType.Clubs, "Hunt");
		Add(list, "grimvald", "grimvald_5b", "Greydwarf", 25, Skills.SkillType.Blocking, "Hunt");
		Add(list, "rudy_warg", "rudy_1", "Greydwarf_Shaman", 15, Skills.SkillType.Bows, "Cull");
		Add(list, "rudy_warg", "rudy_2", "Greydwarf_Elite", 15, Skills.SkillType.Spears, "Cull");
		Add(list, "rudy_warg", "rudy_3", "Troll", 10, Skills.SkillType.Sneak, "Cull");
		Add(list, "rudy_warg", "rudy_4", "Greydwarf", 25, Skills.SkillType.Crossbows, "Cull");
		Add(list, "rudy_warg", "rudy_5", "Skeleton", 10, Skills.SkillType.Run, "Cull");
		Add(list, "mokra_dzika", "dzika_1", "Wraith", 10, Skills.SkillType.Farming, "Hunt");
		Add(list, "mokra_dzika", "dzika_2b", "Leech", 20, Skills.SkillType.Cooking, "Hunt");
		Add(list, "mokra_dzika", "dzika_3", "Abomination", 8, Skills.SkillType.Swim, "Hunt");
		Add(list, "mokra_dzika", "dzika_4b", "Draugr", 25, Skills.SkillType.Spears, "Hunt");
		Add(list, "mokra_dzika", "dzika_5", "Blob", 25, Skills.SkillType.Clubs, "Hunt");
		Add(list, "encek", "encek_1", "Wraith", 10, Skills.SkillType.Fishing, "Cull");
		Add(list, "encek", "encek_2b", "Skeleton_Swamps", 20, Skills.SkillType.Crafting, "Cull");
		Add(list, "encek", "encek_3", "Abomination", 8, Skills.SkillType.Polearms, "Cull");
		Add(list, "encek", "encek_4b", "Surtling", 15, Skills.SkillType.Blocking, "Cull");
		Add(list, "encek", "encek_5", "Blob", 25, Skills.SkillType.Axes, "Cull");
		Add(list, "hrothgar", "hrothgar_1", "Fenring", 15, Skills.SkillType.Pickaxes, "Hunt");
		Add(list, "hrothgar", "hrothgar_2", "Hatchling", 25, Skills.SkillType.Bows, "Hunt");
		Add(list, "hrothgar", "hrothgar_3", "StoneGolem", 8, Skills.SkillType.Swords, "Hunt");
		Add(list, "hrothgar", "hrothgar_4", "Wolf", 25, Skills.SkillType.Jump, "Hunt");
		Add(list, "hrothgar", "hrothgar_5", "Ulv", 15, Skills.SkillType.Ride, "Hunt");
		Add(list, "ylva_frost", "ylva_1", "Fenring", 15, Skills.SkillType.Spears, "Cull");
		Add(list, "ylva_frost", "ylva_2", "Hatchling", 25, Skills.SkillType.Knives, "Cull");
		Add(list, "ylva_frost", "ylva_3", "StoneGolem", 8, Skills.SkillType.Blocking, "Cull");
		Add(list, "ylva_frost", "ylva_4", "Wolf", 25, Skills.SkillType.Dodge, "Cull");
		Add(list, "ylva_frost", "ylva_5b", "Skeleton_Mountains", 15, Skills.SkillType.Cooking, "Cull");
		Add(list, "bjarki_goldtooth", "bjarki_1", "Deathsquito", 20, Skills.SkillType.Swords, "Hunt");
		Add(list, "bjarki_goldtooth", "bjarki_2", "GoblinBrute", 10, Skills.SkillType.Spears, "Hunt");
		Add(list, "bjarki_goldtooth", "bjarki_3", "Lox", 15, Skills.SkillType.Blocking, "Hunt");
		Add(list, "bjarki_goldtooth", "bjarki_4b", "BlobTar", 10, Skills.SkillType.Polearms, "Hunt");
		Add(list, "bjarki_goldtooth", "bjarki_5b", "GoblinShaman", 10, Skills.SkillType.Ride, "Hunt");
		Add(list, "ragnar_turnipson", "ragnar_1", "Deathsquito", 20, Skills.SkillType.Farming, "Cull");
		Add(list, "ragnar_turnipson", "ragnar_2", "GoblinBrute", 10, Skills.SkillType.Cooking, "Cull");
		Add(list, "ragnar_turnipson", "ragnar_3", "Lox", 15, Skills.SkillType.Axes, "Cull");
		Add(list, "ragnar_turnipson", "ragnar_4", "GoblinShaman", 10, Skills.SkillType.Clubs, "Cull");
		Add(list, "ragnar_turnipson", "ragnar_5", "Goblin", 20, Skills.SkillType.Run, "Cull");
		Add(list, "cmok", "cmok_1", "Tick", 15, Skills.SkillType.BloodMagic, "Hunt");
		Add(list, "cmok", "cmok_2", "SeekerBrute", 10, Skills.SkillType.Crossbows, "Hunt");
		Add(list, "cmok", "cmok_3", "Gjall", 8, Skills.SkillType.Polearms, "Hunt");
		Add(list, "cmok", "cmok_4", "Seeker", 25, Skills.SkillType.Swim, "Hunt");
		Add(list, "cmok", "cmok_5b", "Tick", 15, Skills.SkillType.Jump, "Hunt II");
		Add(list, "grelka", "grelka_1", "Tick", 15, Skills.SkillType.Swords, "Cull");
		Add(list, "grelka", "grelka_2", "SeekerBrute", 10, Skills.SkillType.ElementalMagic, "Cull");
		Add(list, "grelka", "grelka_3", "Gjall", 8, Skills.SkillType.Crafting, "Cull");
		Add(list, "grelka", "grelka_4", "Seeker", 25, Skills.SkillType.Sneak, "Cull");
		Add(list, "grelka", "grelka_5b", "Seeker", 25, Skills.SkillType.Unarmed, "Cull II");
		Add(list, "spalony_zenek", "zenek_1", "Charred_Mage", 5, Skills.SkillType.Swords, "Hunt");
		Add(list, "spalony_zenek", "zenek_2", "FallenValkyrie", 8, Skills.SkillType.ElementalMagic, "Hunt");
		Add(list, "spalony_zenek", "zenek_3", "Morgen", 8, Skills.SkillType.Crossbows, "Hunt");
		Add(list, "spalony_zenek", "zenek_4", "Charred_Melee", 20, Skills.SkillType.Spears, "Hunt");
		Add(list, "spalony_zenek", "zenek_5", "Charred_Archer", 20, Skills.SkillType.Run, "Hunt");
		Add(list, "skjold_cinderborn", "skjold_1b", "BlobLava", 12, Skills.SkillType.WoodCutting, "Cull");
		Add(list, "skjold_cinderborn", "skjold_2b", "Volture", 15, Skills.SkillType.Polearms, "Cull");
		Add(list, "skjold_cinderborn", "skjold_3", "Morgen", 8, Skills.SkillType.Blocking, "Cull");
		Add(list, "skjold_cinderborn", "skjold_4", "Charred_Melee", 20, Skills.SkillType.Crafting, "Cull");
		Add(list, "skjold_cinderborn", "skjold_5", "Charred_Archer", 20, Skills.SkillType.Dodge, "Cull");
		list.Add(H("grimvald", "grimvald_4", Tr.N("The Troll's Shadow over the Forge"), "Troll", 15, Skills.SkillType.Clubs, Tr.N("Defeat 15 Trolls.")) with
		{
			Retired = true
		});
		list.Add(H("grimvald", "grimvald_5", Tr.N("Guardian of Copper and Tin"), "Greydwarf_Elite", 30, Skills.SkillType.Blocking, Tr.N("Defeat 30 Greydwarf Brutes.")) with
		{
			Retired = true
		});
		list.Add(H("mokra_dzika", "dzika_2", Tr.N("Elite Blob in the Bog"), "BlobElite", 30, Skills.SkillType.Cooking, Tr.N("Defeat 30 Elite Blobs.")) with
		{
			Retired = true
		});
		list.Add(H("mokra_dzika", "dzika_4", Tr.N("Draugr Rising from the Bog"), "Draugr|DraugrElite:30", 30, Skills.SkillType.Spears, Tr.N("Defeat 30 Draugr, common or elite.")) with
		{
			Retired = true
		});
		list.Add(H("encek", "encek_2", Tr.N("Blob in the Rusted Crypt"), "BlobElite", 30, Skills.SkillType.Crafting, Tr.N("Defeat 30 Elite Blobs.")) with
		{
			Retired = true
		});
		list.Add(H("encek", "encek_4", Tr.N("Draugr of the Abandoned Forge"), "Draugr|DraugrElite:30", 30, Skills.SkillType.Blocking, Tr.N("Defeat 30 Draugr, common or elite.")) with
		{
			Retired = true
		});
		list.Add(H("ylva_frost", "ylva_5", Tr.N("Ylva's Werewolf Hunt"), "Ulv", 10, Skills.SkillType.Cooking, Tr.N("Defeat 10 Ulv.")) with
		{
			Retired = true
		});
		list.Add(H("bjarki_goldtooth", "bjarki_4", Tr.N("Swarm over the Barley"), "Deathsquito", 30, Skills.SkillType.Polearms, Tr.N("Defeat 30 Deathsquitos.")) with
		{
			Retired = true
		});
		list.Add(H("bjarki_goldtooth", "bjarki_5", Tr.N("Fuling Raiders on the Gold Road"), "GoblinBrute", 20, Skills.SkillType.Ride, Tr.N("Defeat 20 Fuling Brutes.")) with
		{
			Retired = true
		});
		list.Add(H("cmok", "cmok_5", Tr.N("Growths of the Mist"), "BlobTar", 15, Skills.SkillType.Jump, Tr.N("Defeat 15 Growths.")) with
		{
			Retired = true
		});
		list.Add(H("grelka", "grelka_5", Tr.N("Grelka's Growth Hunt"), "BlobTar", 15, Skills.SkillType.Unarmed, Tr.N("Defeat 15 Growths.")) with
		{
			Retired = true
		});
		list.Add(H("skjold_cinderborn", "skjold_1", Tr.N("Mage at Skjold's Walls"), "Charred_Mage", 30, Skills.SkillType.WoodCutting, Tr.N("Defeat 30 Charred Mages.")) with
		{
			Retired = true
		});
		list.Add(H("skjold_cinderborn", "skjold_2", Tr.N("Valkyrie over the Fortifications"), "FallenValkyrie", 8, Skills.SkillType.Polearms, Tr.N("Defeat 8 Fallen Valkyries.")) with
		{
			Retired = true
		});
		list.Add(HV("legendary_mieteg", "mieteg_1", Tr.N("The Burning Bride"), "Skeleton_Hildir:1;Ghost:10", Skills.SkillType.Swords, 3000, Tr.N("Defeat Brenna and 10 Ghosts of her smouldering tomb.")));
		list.Add(HV("legendary_mieteg", "mieteg_2", Tr.N("The Frost Hag's Cult"), "Fenring_Cultist_Hildir:1;Fenring_Cultist:10", Skills.SkillType.Polearms, 3000, Tr.N("Defeat Geirrhafa and 10 Cultists of her howling cavern.")));
		list.Add(HV("legendary_mieteg", "mieteg_3", Tr.N("The Shaman of the Sealed Tower"), "GoblinShaman_Hildir:1;GoblinBrute:10;GoblinShaman:10;Unbjorn:5", Skills.SkillType.Clubs, 5000, Tr.N("Defeat Zil, 10 Fuling Berserkers, 10 Fuling Shamans and 5 Viles prowling the Plains at night.")));
		list.Add(HV("legendary_mieteg", "mieteg_4", Tr.N("Dwarficide"), "Dverger:10;DvergerMageFire|DvergerMage:10;DvergerMageSupport|DvergerMageIce:10", Skills.SkillType.Knives, 5000, Tr.N("Defeat 10 Dvergr rogues, 10 Dvergr mages and 10 Dvergr support mages. Mieteg will not ask why.")));
		list.Add(HV("legendary_mieteg", "mieteg_5", Tr.N("Restless Dead"), "Wraith:10;Writhan:5", Skills.SkillType.Sneak, 1500, Tr.N("Defeat 10 Wraiths and 5 Writhans.")));
		list.Add(HV("legendary_mieteg", "mieteg_6", Tr.N("Howl on the Peaks"), "Fenring:10;Ulv:10", Skills.SkillType.Unarmed, 1500, Tr.N("Defeat 10 Fenrings and 10 Ulvs.")));
		list.Add(HV("legendary_mieteg", "mieteg_7", Tr.N("Tar and Tide"), "Serpent:5;BlobTar:10", Skills.SkillType.Bows, 2000, Tr.N("Defeat 5 Sea Serpents and 10 Growths.")));
		list.Add(HV("legendary_mieteg", "mieteg_8", Tr.N("Fire in the Mist"), "Gjall:10", Skills.SkillType.Spears, 1500, Tr.N("Defeat 10 Gjall.")));
		list.Add(HV("legendary_mieteg", "mieteg_9", Tr.N("The Ashen Host"), "Morgen:10;FallenValkyrie:10", Skills.SkillType.Blocking, 1700, Tr.N("Defeat 10 Morgen and 10 Fallen Valkyries.")));
		return list;
	}

	private static void Add(List<TraderActivityDefinition> list, string trader, string id, string monster, int count, Skills.SkillType skill, string kind)
	{
		string text = ContractTargetNames.DisplayName(monster);
		string title = kind switch
		{
			"Hunt" => Tr.F("{0} Hunt", text),
			"Cull" => Tr.F("{0} Cull", text),
			"Hunt II" => Tr.F("{0} Hunt II", text),
			"Cull II" => Tr.F("{0} Cull II", text),
			_ => text + " " + kind,
		};
		int num = ActivitySettings.BaseKills(monster, count);
		string text2 = ((Tr.Language == "English") ? $"Defeat {num} {Plural(text)}." : Tr.F("Defeat {0} x {1}.", num, text));
		list.Add(H(trader, id, title, monster, count, skill, text2));
	}

	private static string Plural(string name)
	{
		switch (name)
		{
		case "Deer":
		case "Draugr":
		case "Morgen":
		case "Lox":
		case "Ulv":
		case "Gjall":
			return name;
		case "Wolf":
			return "Wolves";
		case "Leech":
			return "Leeches";
		case "Fallen Valkyrie":
			return "Fallen Valkyries";
		default:
			return name + "s";
		}
	}

	public static void Validate()
	{
		string[] array = (from x in Activities
			group x by x.Id into x
			where x.Count() > 1
			select x.Key).ToArray();
		foreach (string text in array)
		{
			Plugin.Log.LogWarning("Duplicate hunting contract id: " + text);
		}
		array = (from x in Offered
			group x by x.Title into x
			where x.Count() > 1
			select x.Key).ToArray();
		foreach (string text2 in array)
		{
			Plugin.Log.LogWarning("Duplicate hunting contract title: " + text2);
		}
		foreach (TraderDefinition item in TraderRegistry.Traders.Where((TraderDefinition x) => !x.IsLegendary))
		{
			List<TraderActivityDefinition> list = OfferedBy(item.Id).ToList();
			if (list.Count != 5)
			{
				Plugin.Log.LogWarning($"Hunting contracts for {item.Id}: expected 5, found {list.Count}");
			}
			if (list.Select((TraderActivityDefinition x) => x.RewardSkill).Distinct().Count() != list.Count)
			{
				Plugin.Log.LogWarning("Hunting contracts for " + item.Id + ": repeated reward skill");
			}
			foreach (IGrouping<string, TraderActivityDefinition> item2 in from x in list
				group x by x.TargetPrefab into g
				where g.Count() > 2
				select g)
			{
				Plugin.Log.LogWarning("Hunting contracts for " + item.Id + ": more than two of " + item2.Key);
			}
		}
		int num2 = Offered.Select((TraderActivityDefinition x) => x.RewardSkill).Distinct().Count();
		if (num2 != 24)
		{
			Plugin.Log.LogWarning($"Hunting contracts cover {num2}/24 expected skills.");
		}
		Plugin.Log.LogDebug($"Hunting contracts ready: {Activities.Count} ({Enumerable.Count(Activities, (TraderActivityDefinition x) => x.Retired)} retired, still known for scrolls already taken); unique ids: {Activities.Select((TraderActivityDefinition x) => x.Id).Distinct().Count()}; reward skills: {num2}");
	}

	private static TraderActivityDefinition H(string trader, string id, string title, string target, int count, Skills.SkillType skill, string text)
	{
		return new TraderActivityDefinition(trader, id, Tr.T(title), TraderActivityType.Hunt, target, count, skill, 2f, Tr.T(text));
	}

	private static TraderActivityDefinition HV(string trader, string id, string title, string target, Skills.SkillType skill, int value, string text)
	{
		return new TraderActivityDefinition(trader, id, Tr.T(title), TraderActivityType.Hunt, target, ContractTargets.Parts(target).Sum((ContractTargets.Part p) => p.Count), skill, 2f, Tr.T(text), value);
	}
}
