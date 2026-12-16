using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class ConfigLayout
{
	internal const string Hunting = "Settings - Hunting tasks";

	internal const string Cargo = "Settings - Cargo";

	internal const string Dungeon = "Settings - Dungeon";

	internal const string Contracts = "Settings - Contracts";

	internal const string PathOfValheiman = "Settings - PathOfValheim EXP";

	internal const string Roots = "Settings - RootAndRemedies";

	internal const string Sea = "Settings - Sea Content";

	internal const string General = "General Settings";

	internal const string Visual = "Visual";

	internal const string Progression = "Progression";

	internal static readonly string[] Biomes = new string[7] { "Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands" };

	internal const string ContentTitle = "Content Settings";

	internal const string ContentAbout = "Rules and rewards of the mod's activities: tasks, cargo, dungeons, contracts, garden and sea.";

	internal const string TasksTitle = "Tasks";

	internal const string TasksAbout = "Kill counts of the hunting tasks, by biome.";

	internal static string Tasks(string biome)
	{
		return "Settings - Hunting tasks - Tasks " + biome;
	}

	internal static IEnumerable<string> Order()
	{
		yield return "Settings - Hunting tasks";
		string[] biomes = Biomes;
		foreach (string biome in biomes)
		{
			yield return Tasks(biome);
		}
		yield return "Settings - Cargo";
		yield return "Settings - Dungeon";
		yield return "Settings - Contracts";
		yield return "Settings - PathOfValheim EXP";
		yield return "Settings - RootAndRemedies";
		yield return "Settings - Sea Content";
		yield return "General Settings";
		yield return "Visual";
		yield return "Progression";
	}

	internal static string About(string section)
	{
		switch (section)
		{
		case "Settings - Hunting tasks":
			return "Time limit, cooldown, carry limit and kill counts of hunting tasks.";
		case "Settings - Cargo":
			return "Time limit, cooldown and carry limit of trade cargo.";
		case "Settings - Dungeon":
			return "Cooldowns of the traders' dungeons.";
		case "Settings - Contracts":
			return "Time limit and cooldown of sea contracts.";
		case "Settings - PathOfValheim EXP":
			return "Experience paid with Path of Valheiman when its skills are frozen.";
		case "Settings - RootAndRemedies":
			return "Garden, plants and their items.";
		case "Settings - Sea Content":
			return "Water events, pirates, storms and shoals.";
		case "General Settings":
			return "Quest log key, shop stock, training dummy, Legendary Trader and scroll purchases.";
		case "Visual":
			return "Effects and HUD position on your own screen.";
		case "Progression":
			return "The boss progression lock.";
		default:
		{
			string[] biomes = Biomes;
			foreach (string text in biomes)
			{
				if (section == Tasks(text))
				{
					return "Kill counts of the " + text + " hunting tasks.";
				}
			}
			return string.Empty;
		}
		}
	}

	internal static ConfigurationManagerAttributes Attr(int order, bool admin = false)
	{
		return new ConfigurationManagerAttributes
		{
			Order = order,
			IsAdminOnly = admin
		};
	}
}
