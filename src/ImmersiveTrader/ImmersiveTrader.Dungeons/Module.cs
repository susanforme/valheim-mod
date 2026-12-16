using System;
using System.Linq;
using BepInEx;
using HarmonyLib;
using HypnoCode.Dungeons;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Dungeons;

internal static class Module
{
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class RegisterPatch
	{
		[HarmonyAfter(new string[] { "p0kahontazz.coah" })]
		private static void Postfix(ZNetScene __instance)
		{
			try
			{
				Prefabs.Register(__instance);
			}
			catch (Exception ex)
			{
				Host.Log.LogError("IT dungeons: registration failed: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
	internal static class UnregisterPatch
	{
		private static void Prefix()
		{
			Prefabs.Release();
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	internal static class ObjectDbAwakePatch
	{
		private static void Postfix(ObjectDB __instance)
		{
			Items.AddCog(__instance);
			Trophies.Verify(ZNetScene.instance, __instance, final: true);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	internal static class ObjectDbCopyPatch
	{
		private static void Postfix(ObjectDB __instance)
		{
			Items.AddCog(__instance);
			Trophies.Verify(ZNetScene.instance, __instance, final: true);
		}
	}

	internal const string CryptId = "it_crypt";

	internal const string SwampId = "it_swamp";

	internal const string ChasmId = "it_chasm";

	internal const string IceId = "it_ice";

	internal static string DungeonIdOf(string template)
	{
		if (string.Equals(template, "d_crypt", StringComparison.OrdinalIgnoreCase))
		{
			return "it_crypt";
		}
		if (string.Equals(template, "d_swamp", StringComparison.OrdinalIgnoreCase))
		{
			return "it_swamp";
		}
		if (string.Equals(template, "d_chasm", StringComparison.OrdinalIgnoreCase))
		{
			return "it_chasm";
		}
		if (string.Equals(template, "d_ice", StringComparison.OrdinalIgnoreCase))
		{
			return "it_ice";
		}
		return null;
	}

	internal static void Init(BaseUnityPlugin plugin)
	{
		plugin.gameObject.AddComponent<DungeonGuard>();
		plugin.gameObject.AddComponent<DungeonClock>();
		PrefabManager.OnVanillaPrefabsAvailable += Items.Register;
		TraderDungeonApi.Register(Crypt("it_crypt", "midka"));
		TraderDungeonApi.Register(Crypt("it_crypt_troldad", "troldad"));
		TraderDungeonApi.Register(Swamp("it_swamp", "encek"));
		TraderDungeonApi.Register(Swamp("it_swamp_mokra", "mokra_dzika"));
		TraderDungeonApi.Register(Chasm("it_chasm", "grimvald"));
		TraderDungeonApi.Register(Chasm("it_chasm_rudy", "rudy_warg"));
		TraderDungeonApi.Register(Ice("it_ice", "hrothgar"));
		TraderDungeonApi.Register(Ice("it_ice_ylva", "ylva_frost"));
	}

	private static TraderDungeon Ice(string id, string trader)
	{
		TraderDungeon traderDungeon = new TraderDungeon();
		traderDungeon.Id = id;
		traderDungeon.TraderId = trader;
		traderDungeon.Name = Tr.N("The Rimeguard's Caves");
		traderDungeon.Description = Tr.N("Frost caves under the peaks where the Fenring cultists keep three crypts, a cave of runes and a door that only a key opens. Beyond it the ice runs down to the hall of the Rimeguard.");
		traderDungeon.Boss = Tr.N("Isvard the Rimeguard");
		traderDungeon.Reward = Tr.N("1 ward or scroll, 1 shell");
		traderDungeon.DurationMinutes = (int)(DungeonGuard.LimitOf("d_ice") / 60f);
		traderDungeon.Difficulty = 1;
		traderDungeon.LevelReputation = new int[4] { 2, 3, 4, 5 };
		traderDungeon.RewardAt = (int level) => (level > 1) ? (level switch
		{
			3 => Tr.N("1-2 wards or scrolls, 1 shell"),
			2 => Tr.N("1 ward or scroll, 1 shell"),
			_ => Tr.N("2 wards or scrolls, 1 shell"),
		}) : Tr.N("Maybe a ward or a scroll, maybe a shell");
		traderDungeon.ConfiguredCooldown = () => ActivitySettings.RimeguardCavesCooldown.Value;
		traderDungeon.StartAt = (Player player, Transform? trader2, int level) => DungeonRun.Start(player, trader2, "d_ice", level);
		return traderDungeon;
	}

	private static TraderDungeon Chasm(string id, string trader)
	{
		TraderDungeon traderDungeon = new TraderDungeon();
		traderDungeon.Id = id;
		traderDungeon.TraderId = trader;
		traderDungeon.Name = Tr.N("The Molten Chasm");
		traderDungeon.Description = Tr.N("A vast hall of dead stone over a sea of lava. Stone bridges hang on chains or climb out of the fire for those who read its locks; the Hollow Knight waits at the far end.");
		traderDungeon.Boss = Tr.N("Draugmar the Hollow Knight");
		traderDungeon.Reward = Tr.N("1 ward or scroll, 1 shell");
		traderDungeon.DurationMinutes = (int)(DungeonGuard.LimitOf("d_chasm") / 60f);
		traderDungeon.Difficulty = 1;
		traderDungeon.LevelReputation = new int[4] { 2, 3, 4, 5 };
		traderDungeon.RewardAt = (int level) => (level > 1) ? (level switch
		{
			3 => Tr.N("1-2 wards or scrolls, 1 shell"),
			2 => Tr.N("1 ward or scroll, 1 shell"),
			_ => Tr.N("2 wards or scrolls, 1 shell"),
		}) : Tr.N("Maybe a ward or a scroll, maybe a shell");
		traderDungeon.ConfiguredCooldown = () => ActivitySettings.MoltenChasmCooldown.Value;
		traderDungeon.StartAt = (Player player, Transform? trader2, int level) => DungeonRun.Start(player, trader2, "d_chasm", level);
		return traderDungeon;
	}

	private static TraderDungeon Crypt(string id, string trader)
	{
		TraderDungeon traderDungeon = new TraderDungeon();
		traderDungeon.Id = id;
		traderDungeon.TraderId = trader;
		traderDungeon.Name = Tr.N("The Forgotten Crypt");
		traderDungeon.Description = Tr.N("An old burial crypt, sealed long ago. Something still guards its deepest vault, and the dead there do not rest.");
		traderDungeon.Boss = Tr.N("Crypt Warden");
		traderDungeon.Reward = Tr.N("1 ward or scroll, 1 shell");
		traderDungeon.DurationMinutes = (int)(DungeonGuard.LimitOf("d_crypt") / 60f);
		traderDungeon.Difficulty = 1;
		traderDungeon.LevelReputation = new int[4] { 2, 3, 4, 5 };
		traderDungeon.RewardAt = (int level) => (level > 1) ? (level switch
		{
			3 => Tr.N("1-2 wards or scrolls, 1 shell"),
			2 => Tr.N("1 ward or scroll, 1 shell"),
			_ => Tr.N("2 wards or scrolls, 1 shell"),
		}) : Tr.N("Maybe a ward or a scroll, maybe a shell");
		traderDungeon.ConfiguredCooldown = () => ActivitySettings.ForgottenCryptCooldown.Value;
		traderDungeon.StartAt = (Player player, Transform? trader2, int level) => DungeonRun.Start(player, trader2, "d_crypt", level);
		return traderDungeon;
	}

	private static TraderDungeon Swamp(string id, string trader)
	{
		TraderDungeon traderDungeon = new TraderDungeon();
		traderDungeon.Id = id;
		traderDungeon.TraderId = trader;
		traderDungeon.Name = Tr.N("The Drowned Crypt");
		traderDungeon.Description = Tr.N("A crypt the swamp has swallowed: black water, rusted gates and dead that will not stay down. Something huge sleeps under the floor of its deepest hall.");
		traderDungeon.Boss = Tr.N("Mirebound Colossus");
		traderDungeon.Reward = Tr.N("1 ward or scroll, 1 shell");
		traderDungeon.DurationMinutes = (int)(DungeonGuard.LimitOf("d_swamp") / 60f);
		traderDungeon.Difficulty = 1;
		traderDungeon.LevelReputation = new int[4] { 2, 3, 4, 5 };
		traderDungeon.RewardAt = (int level) => (level > 1) ? (level switch
		{
			3 => Tr.N("1-2 wards or scrolls, 1 shell"),
			2 => Tr.N("1 ward or scroll, 1 shell"),
			_ => Tr.N("2 wards or scrolls, 1 shell"),
		}) : Tr.N("Maybe a ward or a scroll, maybe a shell");
		traderDungeon.ConfiguredCooldown = () => ActivitySettings.DrownedCryptCooldown.Value;
		traderDungeon.StartAt = (Player player, Transform? trader2, int level) => DungeonRun.Start(player, trader2, "d_swamp", level);
		return traderDungeon;
	}

	internal static void Command(string[] args, Terminal context)
	{
		Player localPlayer = Player.m_localPlayer;
		switch ((args.Length > 1) ? args[1].ToLowerInvariant() : "")
		{
		case "back":
			if (!(localPlayer == null))
			{
				if (!DungeonRun.TryBack(localPlayer, out var position, out var rotation))
				{
					context.AddString("You are on no dungeon run.");
					break;
				}
				localPlayer.TeleportTo(position, rotation, distantTeleport: true);
				DungeonRun.End(localPlayer);
				context.AddString("Back at the trader; the dungeon run is over.");
			}
			break;
		case "start":
		{
			string text = ((args.Length > 2) ? args[2].ToLowerInvariant() : "") switch
			{
				"ice" => "d_ice",
				"chasm" => "d_chasm",
				"swamp" => "d_swamp",
				"crypt" => "d_crypt",
				_ => "",
			};
			if (localPlayer == null || text.Length == 0)
			{
				context.AddString("Usage: it dung start <crypt|swamp|chasm|ice> [level 1-4]");
				break;
			}
			int level3 = ((args.Length > 3 && int.TryParse(args[3], out var result3)) ? Mathf.Clamp(result3, 1, 4) : 2);
			if (DungeonRun.Start(localPlayer, null, text, level3))
			{
				context.AddString("Starting " + text + " (level " + level3 + "); 'it dung back' takes you out.");
			}
			else
			{
				context.AddString("The run could not start (are you in a dungeon already? 'it dung back').");
			}
			break;
		}
		case "cooldown":
			if (localPlayer == null)
			{
				break;
			}
			foreach (TraderDungeon item in TraderDungeonApi.ForTrader("midka").Concat(TraderDungeonApi.All()).Distinct())
			{
				TraderDungeonApi.ResetCooldown(localPlayer, item.Id);
			}
			context.AddString("Every dungeon's cooldown is reset for you.");
			break;
		case "reset":
			if (!(localPlayer == null))
			{
				TemplateRoom templateRoom = TemplateRoom.Nearest(localPlayer.transform.position, 150f);
				if (templateRoom == null)
				{
					context.AddString("No dungeon room within 150 m.");
					break;
				}
				templateRoom.ResetRoom();
				context.AddString("The dungeon's mechanisms are back as they were made (gates closed, torches dark, creatures and chest made again).");
			}
			break;
		case "warrior":
		{
			int level4 = ((args.Length > 2 && int.TryParse(args[2], out var result4)) ? result4 : 2);
			context.AddString(Creatures.SpawnAhead(localPlayer, Items.Warrior, level4, boss: true));
			break;
		}
		case "test_brothers":
		{
			int level = ((args.Length > 2 && int.TryParse(args[2], out var result)) ? result : 2);
			context.AddString(Brother.SpawnTrio(localPlayer, level));
			break;
		}
		case "test_wraith":
		{
			int level2 = ((args.Length > 2 && int.TryParse(args[2], out var result2)) ? result2 : 2);
			context.AddString(MireWraith.SpawnAhead(localPlayer, level2));
			break;
		}
		case "env":
			if (EnvMan.instance != null)
			{
				EnvMan.instance.SetForceEnvironment("");
			}
			context.AddString("Forced environment lifted.");
			break;
		default:
			context.AddString("it dung start <crypt|swamp|chasm|ice> [level 1-4] - a run of that dungeon from where you stand (no reputation, no cooldown)");
			context.AddString("it dung back      - out of the dungeon, back to the trader (the run ends, its copy is cleared)");
			context.AddString("it dung cooldown  - reset your dungeon cooldowns");
			context.AddString("it dung reset     - put the nearest dungeon's mechanisms, creatures and chest back");
			context.AddString("it dung test_brothers [level] - the three brothers of the swamp (no dungeon uses them yet; a fight of three, with the rite of the obelisk) 16 m ahead, level 1-4 (default 2)");
			context.AddString("it dung warrior [level] - Draugmar the Hollow Knight, the Molten Chasm's boss as the dungeon makes it (a lone guardian, the size of COAH's Stone Soldier) 16 m ahead, level 1-4 (default 2)");
			context.AddString("it dung test_wraith [level] - the Mire Wraith (no dungeon uses it yet) 14 m ahead, level 1-4 (default 2)");
			context.AddString("it dung env       - lift a dungeon fog that stayed over the world");
			break;
		}
	}
}
