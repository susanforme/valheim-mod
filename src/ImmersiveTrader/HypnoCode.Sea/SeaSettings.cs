using System;
using BepInEx.Configuration;
using HypnoCode.Dungeons;

namespace HypnoCode.Sea;

internal static class SeaSettings
{
	private static ConfigEntry<bool> piratesWithCargo;

	private static ConfigEntry<bool> piratesWithoutCargo;

	private static ConfigEntry<int> frequencyWithCargo;

	private static ConfigEntry<int> frequencyWithoutCargo;

	internal static Func<int, object[]> ServerTags = (int order) => new object[0];

	internal static float Release = 330f;

	internal static float PirateSpeed = 1f;

	internal static float PirateHullDamage = 1f;

	internal static string CargoPrefixes = "";

	internal static bool Islands = true;

	internal static bool RealTerrain = true;

	internal static float RestockDays = 5f;

	internal static bool Storms = true;

	internal static float StormDamagePercent = 0.2f;

	internal static float StormHitSeconds = 2f;

	internal static bool Shoals = true;

	internal static string Section = "Sea";

	internal static Func<object[]> Tags = () => new object[0];

	internal static bool Pirates
	{
		get
		{
			if (!(PirateRate(cargo: true) > 0f))
			{
				return PirateRate(cargo: false) > 0f;
			}
			return true;
		}
	}

	internal static float PirateRate(bool cargo)
	{
		ConfigEntry<bool> configEntry = (cargo ? piratesWithCargo : piratesWithoutCargo);
		if (configEntry == null)
		{
			return 1f;
		}
		if (!configEntry.Value)
		{
			return 0f;
		}
		return (float)(cargo ? frequencyWithCargo : frequencyWithoutCargo).Value / 100f;
	}

	private static ConfigDescription Describe(string text)
	{
		return new ConfigDescription(text, null, Tags());
	}

	internal static void Bind(ConfigFile c)
	{
		string section = Section;
		piratesWithCargo = c.Bind(section, "PiratesWithCargo", defaultValue: true, new ConfigDescription("Pirates among the water events of a ship with cargo.", null, ServerTags(40)));
		frequencyWithCargo = c.Bind(section, "PiratesWithCargoFrequency", 100, new ConfigDescription("How often pirates come to a ship with cargo, in percent of the usual. Other water events stay as they are.", new AcceptableValueRange<int>(0, 200), ServerTags(30)));
		piratesWithoutCargo = c.Bind(section, "PiratesWithoutCargo", defaultValue: true, new ConfigDescription("Pirates among the water events of a ship with no cargo.", null, ServerTags(20)));
		frequencyWithoutCargo = c.Bind(section, "PiratesWithoutCargoFrequency", 100, new ConfigDescription("How often pirates come to a ship with no cargo, in percent of the usual. Other water events stay as they are.", new AcceptableValueRange<int>(0, 200), ServerTags(10)));
		Release = Range(c, section, "PirateRelease", Release, 150f, 800f, "A pirate ship farther than this from every player is let go (removed).");
		PirateSpeed = Range(c, section, "PirateSpeed", PirateSpeed, 0.3f, 2f, "Pirate ship speed multiplier.");
		PirateHullDamage = Range(c, section, "PirateHullDamage", PirateHullDamage, 0f, 5f, "Multiplier of the damage a pirate ship does to another ship (rams and arrows).");
		CargoPrefixes = c.Bind(section, "CargoPrefixes", CargoPrefixes, Describe("Extra cargo for water events: items whose prefab name starts with one of these (comma separated). The trade cargo of Immersive Trader always counts.")).Value;
		if (Host.SeaIslands)
		{
			Islands = c.Bind(section, "Islands", Islands, Describe("The corsair camps and the monster islands on the open sea.")).Value;
			RealTerrain = c.Bind(section, "RealTerrain", RealTerrain, Describe("The island of the meadow stronghold is real terrain of the world (changes the world generator at its place; needed on the server and on every client).")).Value;
			RestockDays = Range(c, section, "RestockDays", RestockDays, 0.5f, 60f, "Game days after which an emptied camp or nest is filled again.");
		}
		else
		{
			Islands = false;
			RealTerrain = false;
		}
		Storms = c.Bind(section, "Storms", Storms, Describe("Storms among the water events.")).Value;
		StormDamagePercent = Range(c, section, "StormDamagePercent", StormDamagePercent, 0f, 10f, "Hull damage of a ship inside a storm, percent of its health per second.");
		Shoals = c.Bind(section, "Shoals", Shoals, Describe("Shoals of fish among the water events, with a wreck or the fisherman's raft.")).Value;
	}

	private static float Range(ConfigFile c, string section, string key, float value, float min, float max, string text)
	{
		return c.Bind(section, key, value, new ConfigDescription(text, new AcceptableValueRange<float>(min, max), Tags())).Value;
	}
}
