using System.Collections.Generic;
using BepInEx.Configuration;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class ActivitySettings
{
	private static readonly Dictionary<string, ConfigEntry<int>> Kills = new Dictionary<string, ConfigEntry<int>>();

	internal static ConfigEntry<int> HuntingTaskLifetime = null;

	internal static ConfigEntry<int> HuntingTaskCooldown = null;

	internal static ConfigEntry<int> HuntingTaskMaxCarried = null;

	internal static ConfigEntry<int> CargoLifetime = null;

	internal static ConfigEntry<int> CargoCooldown = null;

	internal static ConfigEntry<int> CargoMaxCarried = null;

	internal static ConfigEntry<int> SeaContractLifetime = null;

	internal static ConfigEntry<int> SeaContractCooldown = null;

	internal static ConfigEntry<int> ScrollPurchaseCooldown = null;

	internal static ConfigEntry<int> ForgottenCryptCooldown = null;

	internal static ConfigEntry<int> DrownedCryptCooldown = null;

	internal static ConfigEntry<int> MoltenChasmCooldown = null;

	internal static ConfigEntry<int> RimeguardCavesCooldown = null;

	internal static void Bind(ConfigFile config)
	{
		HuntingTaskLifetime = Number("Settings - Hunting tasks", "Duration (world days)", 7, 30, "World days to finish a hunting task, counted from the moment it is taken.", 1);
		HuntingTaskCooldown = Number("Settings - Hunting tasks", "Cooldown (world days)", 7, 20, "World days before the same task can be taken from this trader again. 0 = no wait.", 0);
		HuntingTaskMaxCarried = Number("Settings - Hunting tasks", "Max carried per trader", 2, 10, "How many unfinished hunting tasks of one trader you can hold at once.", 1);
		Targets("Meadows", new (string, int)[4]
		{
			("Boar", 8),
			("Neck", 8),
			("Greyling", 8),
			("Deer", 6)
		});
		Targets("Black Forest", new (string, int)[6]
		{
			("Troll", 8),
			("Bjorn", 6),
			("Greydwarf_Shaman", 10),
			("Greydwarf_Elite", 10),
			("Greydwarf", 20),
			("Skeleton", 8)
		});
		Targets("Swamp", new (string, int)[7]
		{
			("Wraith", 6),
			("Abomination", 6),
			("Surtling", 12),
			("Blob", 12),
			("Leech", 15),
			("Draugr", 15),
			("Skeleton_Swamps", 20)
		});
		Targets("Mountains", new (string, int)[6]
		{
			("Fenring", 8),
			("Hatchling", 15),
			("StoneGolem", 6),
			("Wolf", 20),
			("Skeleton_Mountains", 15),
			("Ulv", 15)
		});
		Targets("Plains", new (string, int)[6]
		{
			("Deathsquito", 12),
			("GoblinBrute", 8),
			("Lox", 10),
			("BlobTar", 8),
			("GoblinShaman", 8),
			("Goblin", 20)
		});
		Targets("Mistlands", new (string, int)[4]
		{
			("Seeker", 18),
			("SeekerBrute", 8),
			("Gjall", 6),
			("Tick", 10)
		});
		Targets("Ashlands", new (string, int)[7]
		{
			("FallenValkyrie", 5),
			("Morgen", 6),
			("Charred_Melee", 15),
			("Charred_Archer", 18),
			("BlobLava", 8),
			("Volture", 8),
			("Charred_Mage", 5)
		});
		CargoLifetime = Number("Settings - Cargo", "Duration (world days)", 7, 30, "World days to deliver a cargo, counted from the moment it is taken; then it is gone. 0 = no limit.", 0);
		CargoCooldown = Number("Settings - Cargo", "Cooldown (world days)", 7, 20, "World days before the same cargo can be taken from this trader again. 0 = no wait.", 0);
		CargoMaxCarried = Number("Settings - Cargo", "Max carried per trader", 2, 10, "How many undelivered cargoes of one trader you can hold at once.", 1);
		ForgottenCryptCooldown = Number("Settings - Dungeon", "Meadows Dungeon CD", 14, 40, "World days between visits to The Forgotten Crypt, at each trader. 0 = no wait.", 0);
		MoltenChasmCooldown = Number("Settings - Dungeon", "BF Dungeon CD", 14, 30, "World days between visits to The Molten Chasm, at each trader. 0 = no wait.", 0);
		DrownedCryptCooldown = Number("Settings - Dungeon", "Swamp Dungeon CD", 14, 20, "World days between visits to The Drowned Crypt, at each trader. 0 = no wait.", 0);
		RimeguardCavesCooldown = Number("Settings - Dungeon", "Mountain Dungeon CD", 14, 10, "World days between visits to The Rimeguard's Caves, at each trader. 0 = no wait.", 0);
		SeaContractLifetime = Number("Settings - Contracts", "Duration (world days)", 7, 20, "World days to finish a sea contract, counted from the moment it is taken.", 1);
		SeaContractCooldown = Number("Settings - Contracts", "Cooldown (world days)", 14, 10, "World days before the same sea contract can be taken from this trader again. 0 = no wait.", 0);
		ScrollPurchaseCooldown = Number("General Settings", "Scroll purchase cooldown (world days)", 3, 50, "World days before the same scroll or ward can be bought from this trader again. 0 = no wait.", 0);
		ConfigEntry<int> Number(string section, string key, int value, int order, string description, int minimum)
		{
			return config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(minimum, 1000000), ConfigLayout.Attr(order, admin: true)));
		}
		void Targets(string biome, params (string Prefab, int Count)[] targets)
		{
			for (int i = 0; i < targets.Length; i++)
			{
				(string, int) tuple = targets[i];
				Kills[tuple.Item1] = Number(ConfigLayout.Tasks(biome), tuple.Item1, tuple.Item2, 0, "Kills needed for a new " + tuple.Item1 + " task, before the reputation discount.", 1);
			}
		}
	}

	internal static int BaseKills(TraderActivityDefinition task)
	{
		if (!task.Retired)
		{
			return BaseKills(task.TargetPrefab, task.RequiredAmount);
		}
		return task.RequiredAmount;
	}

	internal static int BaseKills(string prefab, int fallback)
	{
		if (!Kills.TryGetValue(prefab, out ConfigEntry<int> value))
		{
			return fallback;
		}
		return value.Value;
	}

	internal static int PurchaseDays(string kind)
	{
		return kind switch
		{
			"contract" => HuntingTaskCooldown.Value,
			"cargo" => CargoCooldown.Value,
			"scroll" => ScrollPurchaseCooldown.Value,
			_ => -1,
		};
	}
}
