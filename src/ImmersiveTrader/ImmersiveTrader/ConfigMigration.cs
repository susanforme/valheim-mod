using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace ImmersiveTrader;

internal static class ConfigMigration
{
	private const string OldActivities = "Activities - World days";

	private const string OldTrader = "Trader, quest, cargo, tasks, dungeon dummy settings";

	internal static void Run(ConfigFile config)
	{
		object obj = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(config, null);
		Dictionary<ConfigDefinition, string> old = obj as Dictionary<ConfigDefinition, string>;
		if (old == null)
		{
			Plugin.Log.LogWarning("Config: the old lines could not be read; the settings of an older file start from their defaults.");
			return;
		}
		int moved = 0;
		Move("Activities - World days", "HuntingTaskLifetimeWorldDays", "Settings - Hunting tasks", "Duration (world days)");
		Move("Activities - World days", "HuntingTaskCooldownWorldDays", "Settings - Hunting tasks", "Cooldown (world days)");
		Move("Activities - World days", "CargoCooldownWorldDays", "Settings - Cargo", "Cooldown (world days)");
		Move("Activities - World days", "SeaContractCooldownWorldDays", "Settings - Contracts", "Cooldown (world days)");
		Move("Activities - World days", "ScrollPurchaseCooldownWorldDays", "General Settings", "Scroll purchase cooldown (world days)");
		Move("Activities - World days", "ForgottenCryptCooldownWorldDays", "Settings - Dungeon", "Meadows Dungeon CD");
		Move("Activities - World days", "MoltenChasmCooldownWorldDays", "Settings - Dungeon", "BF Dungeon CD");
		Move("Activities - World days", "DrownedCryptCooldownWorldDays", "Settings - Dungeon", "Swamp Dungeon CD");
		Move("Activities - World days", "RimeguardCavesCooldownWorldDays", "Settings - Dungeon", "Mountain Dungeon CD");
		string[] biomes = ConfigLayout.Biomes;
		foreach (string text in biomes)
		{
			MoveSection("Hunting Tasks - " + text, ConfigLayout.Tasks(text));
		}
		Move("PathOfValheiman", "ContractLevelPercent", "Settings - PathOfValheim EXP", "Tasks");
		Move("PathOfValheiman", "LegendaryContractLevelPercent", "Settings - PathOfValheim EXP", "Legendary Tasks");
		Move("PathOfValheiman", "CargoPercentPerPoint", "Settings - PathOfValheim EXP", "Cargo per reputation point");
		ConfigDefinition key = new ConfigDefinition("Roots and Remedies - Garden, Plants, Items", "Items - ItemSource");
		if (old.TryGetValue(key, out string value) && value.Trim() == "Auto")
		{
			old[key] = "Quests";
		}
		MoveSection("Roots and Remedies - Garden, Plants, Items", "Settings - RootAndRemedies");
		MoveSection("Sea", "Settings - Sea Content");
		ConfigDefinition key2 = new ConfigDefinition("Settings - Sea Content", "Pirates");
		if (old.TryGetValue(key2, out string value2))
		{
			old.Remove(key2);
			biomes = new string[2] { "PiratesWithCargo", "PiratesWithoutCargo" };
			foreach (string key3 in biomes)
			{
				ConfigDefinition key4 = new ConfigDefinition("Settings - Sea Content", key3);
				if (!old.ContainsKey(key4))
				{
					old[key4] = value2;
				}
			}
			moved++;
		}
		Move("Trader, quest, cargo, tasks, dungeon dummy settings", "QuestLogKey", "General Settings", "QuestLog Keybind");
		Move("Trader, quest, cargo, tasks, dungeon dummy settings", "ShopStock - EnhancementOffers", "General Settings", "Shop Scrolls Stock");
		Move("Trader, quest, cargo, tasks, dungeon dummy settings", "TrainingDummy - SkillGainMultiplier", "General Settings", "TrainingDummy skill");
		Move("Trader, quest, cargo, tasks, dungeon dummy settings", "LegendaryTrader - ActiveWorldDays", "General Settings", "LegendaryTrader days");
		Move("Trader, quest, cargo, tasks, dungeon dummy settings", "LegendaryTrader - RevealDistance", "General Settings", "LegendaryTrader RevealDistance");
		biomes = new string[2] { "Quests", "Trader, quest, cargo, tasks, dungeon dummy settings" };
		foreach (string section in biomes)
		{
			old.Remove(new ConfigDefinition(section, "TraderCooldownWorldDays"));
		}
		old.Remove(new ConfigDefinition("Trader, quest, cargo, tasks, dungeon dummy settings", "Weight"));
		old.Remove(new ConfigDefinition("Trader, quest, cargo, tasks, dungeon dummy settings", "MaxCarried"));
		if (moved > 0)
		{
			Plugin.Log.LogInfo("Config: " + moved + " setting(s) of the older layout moved to the new sections.");
		}
		void Move(string section2, string key6, string toSection, string toKey)
		{
			ConfigDefinition key5 = new ConfigDefinition(section2, key6);
			if (old.TryGetValue(key5, out string value3))
			{
				old.Remove(key5);
				ConfigDefinition key7 = new ConfigDefinition(toSection, toKey);
				if (!old.ContainsKey(key7))
				{
					old[key7] = value3;
					moved++;
				}
			}
		}
		void MoveSection(string text2, string toSection)
		{
			foreach (ConfigDefinition item in new List<ConfigDefinition>(old.Keys))
			{
				if (item.Section == text2)
				{
					Move(text2, item.Key, toSection, item.Key);
				}
			}
		}
	}
}
