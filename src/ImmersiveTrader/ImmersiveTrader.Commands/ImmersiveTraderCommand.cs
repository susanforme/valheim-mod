using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using HypnoCode;
using ImmersiveTrader.AfkTraining;
using ImmersiveTrader.Components;
using ImmersiveTrader.Dungeons;
using ImmersiveTrader.Models;
using ImmersiveTrader.Patches;
using ImmersiveTrader.Quests;
using ImmersiveTrader.Roots;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Commands;

public sealed class ImmersiveTraderCommand : ConsoleCommand
{
	private static readonly string[] ListNames = new string[15]
	{
		"npc", "food", "plants", "garden", "stock", "items", "creatures", "armorsets", "camp", "blueprint",
		"quest", "scroll", "relic", "backup", "dung"
	};

	private static readonly string[] CheckNames = new string[24]
	{
		"list", "stock", "items", "route", "findall", "scroll", "relic", "backup", "camp", "blueprint",
		"board", "quest", "placement", "checkplayer", "mieteg", "task", "rep", "access", "dung", "creatures",
		"armorsets", "state", "world", "content"
	};

	private static readonly AccessTools.FieldRef<Player, Vector3> TeleportSpot = AccessTools.FieldRefAccess<Player, Vector3>("m_teleportTargetPos");

	private static readonly AccessTools.FieldRef<Player, Quaternion> TeleportTurn = AccessTools.FieldRefAccess<Player, Quaternion>("m_teleportTargetRot");

	private const float GotoClear = 6f;

	public override string Name => "it";

	public override string Help => "ImmersiveTrader tools: it help lists them by group; every command needs devcommands first; it status (any player): how many camps, dungeons, quests ... are in order; it report = hypno report (any player): writes the same bug-report file";

	public override void Run(string[] args, Terminal context)
	{
		if (!Terminal.m_cheat)
		{
			context.AddString("ImmersiveTrader: type devcommands first.");
			return;
		}
		if (args.Length != 0 && Eq(args[0], "report"))
		{
			try
			{
				context.AddString("Report written: " + ModReport.WriteCommon() + " - send this file with your bug report (it holds no account name or secrets).");
				return;
			}
			catch (Exception ex)
			{
				context.AddString("The report could not be written: " + ex.Message);
				return;
			}
		}
		if (args.Length != 0 && (Eq(args[0], "status") || Eq(args[0], "traders")))
		{
			string[] array = MultiplayerNetwork.RequestPlayerInfo(Eq(args[0], "traders")).Split('\n');
			foreach (string text in array)
			{
				if (text.Length > 0)
				{
					context.AddString(text);
				}
			}
		}
		else if (!IsAdminOrHost())
		{
			bool adminStatusKnown = MultiplayerNetwork.AdminStatusKnown;
			bool flag = MultiplayerNetwork.RequestAdminStatus();
			context.AddString((!adminStatusKnown & flag) ? "ImmersiveTrader: checking your administrator rights with the server - repeat the command in a moment." : "ImmersiveTrader: server administrator privileges are required for the 'it' commands (your ID must be in the server's adminlist.txt). Any player can use 'it report', 'it status' and 'it traders'.");
		}
		else
		{
			if (args.Length != 0 && QuestConsole.Handle(args, context))
			{
				return;
			}
			if (args.Length == 0 || Eq(args[0], "help"))
			{
				PrintHelp(context);
			}
			else
			{
				if (FoodsCommand.Handle(args, context))
				{
					return;
				}
				switch (args[0].ToLowerInvariant())
				{
				case "list":
					ListCommand(args, context);
					break;
				case "find":
					FindLocation(args, context);
					break;
				case "goto":
					GotoLocation(args, context);
					break;
				case "findall":
					FindAllLocations(context);
					break;
				case "camps":
					ExistingWorldCamps(args, context);
					break;
				case "world":
					WorldCommand(args, context);
					break;
				case "spawn":
					SpawnCommand(args, context);
					break;
				case "route":
					PrintRoute(args, context);
					break;
				case "task":
					TaskCommand(args, context);
					break;
				case "rep":
					ReputationCommand(args, context);
					break;
				case "access":
					AccessCommand(args, context);
					break;
				case "check":
					CheckCommand(args, context);
					break;
				case "mieteg":
					MietegCommand(args, context);
					break;
				case "board":
					BoardCommand(args, context);
					break;
				case "blueprint":
					BlueprintCommand(args, context);
					break;
				case "camp":
					CampCommand(args, context);
					break;
				case "dummy":
					DummyCommands.Handle(args, context);
					break;
				case "event":
					SeaPart.Command(args, context);
					break;
				case "dung":
					if (args.Length == 1)
					{
						context.AddString("The dungeon commands are listed by: it list dung");
					}
					else
					{
						Module.Command(args, context);
					}
					break;
				case "backup":
					if (args.Length > 1 && Eq(args[1], "list"))
					{
						context.AddString("The copies are listed by: it list backup");
					}
					else
					{
						StateBackupCommand("backup", string.Empty, context);
					}
					break;
				case "restore":
					StateBackupCommand("restore", (args.Length > 1) ? args[1] : string.Empty, context);
					break;
				case "checkplayer":
					CheckPlayerCommand(string.Join(" ", args.Skip(1)), context);
					break;
				case "reset":
					ResetCommand(args, context);
					break;
				case "clear":
				{
					string text2 = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
					List<string> rest = args.Skip(2).ToList();
					string trader = string.Empty;
					if (rest.Count > 1 && TraderRegistry.Traders.Any((TraderDefinition t) => Eq(t.Id, rest[rest.Count - 1])))
					{
						trader = rest[rest.Count - 1].ToLowerInvariant();
						rest.RemoveAt(rest.Count - 1);
					}
					string text3 = string.Join(" ", rest);
					if ((text2 != "cargo" && text2 != "contract" && text2 != "cooldown") || text3.Length == 0)
					{
						context.AddString("Usage: it clear cargo <name or playerId> [traderId]   |   it clear contract <name or playerId> [traderId]  - closes the open shipments / contracts of that character (all traders, or one) and frees his limit; purchase cooldowns stay");
						context.AddString("Usage: it clear cooldown <name or playerId | all>  - ends the purchase cooldowns of contracts and cargo at every trader");
						break;
					}
					if (MultiplayerAuthority.CanMutatePersistentState())
					{
						foreach (string item in PlayerCheck.Clear(text2, text3, trader))
						{
							context.AddString(item);
						}
						break;
					}
					context.AddString(MultiplayerNetwork.RequestClear(text2, text3, trader));
					break;
				}
				case "placement":
				{
					foreach (string item2 in TraderPlacementCheck.Report())
					{
						context.AddString(item2);
					}
					break;
				}
				case "lox":
					LoxCommand(args, context);
					break;
				case "scenery":
					QuestMarkers.Command(args, context);
					break;
				default:
					context.AddString("Unknown ImmersiveTrader command: " + args[0]);
					PrintHelp(context);
					break;
				}
			}
		}
	}

	public override List<string> CommandOptionList()
	{
		return new List<string>
		{
			"help", "status", "traders", "report", "check", "backup", "restore", "reset", "clear", "rep",
			"access", "spawn", "goto", "find", "camps", "camp", "world", "task"
		};
	}

	private static void WorldCommand(string[] args, Terminal c)
	{
		if (args.Length != 2 || !Eq(args[1], "force"))
		{
			c.AddString("Usage: it world force   - the camps (as 'it camps force': every missing camp gets a place) and the plants (the seed plants, wild bushes and mushrooms of explored land, one roll for the items of the chests that still hold their loot)");
			return;
		}
		ExistingWorldCamps(new string[2] { "camps", "force" }, c);
		WorldRefresh.Command(new string[2] { "world", "refresh" }, c);
	}

	private static bool Eq(string a, string b)
	{
		return a.Equals(b, StringComparison.OrdinalIgnoreCase);
	}

	private static void ListCommand(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
		string[] second = args.Skip(2).ToArray();
		switch (text)
		{
		case "npc":
			PrintTraders(c);
			break;
		case "food":
		case "plants":
		case "garden":
			FoodsCommand.ListKind(text, c);
			break;
		case "stock":
			foreach (string item in CustomStock.Report())
			{
				c.AddString(item);
			}
			{
				foreach (string item2 in CustomPrices.Report())
				{
					c.AddString(item2);
				}
				break;
			}
		case "items":
			PrintTreasures(c);
			break;
		case "creatures":
			CreaturesCommand(new string[1] { "creatures" }.Concat(second).ToArray(), c);
			break;
		case "armorsets":
		{
			string[] array = ArmorSetDump.Run().Split('\n');
			foreach (string text2 in array)
			{
				c.AddString(text2.TrimEnd('\r'));
			}
			break;
		}
		case "camp":
			ListCamps(c);
			break;
		case "blueprint":
			ListBlueprints(c);
			break;
		case "quest":
			QuestCommand.Run(new string[1] { "list" }, c);
			break;
		case "scroll":
			ListScrolls(c, wards: false);
			ListScrolls(c, wards: true);
			break;
		case "relic":
			RelicCommands.Run(new string[2] { "relic", "list" }, c);
			break;
		case "backup":
			StateBackupCommand("list", string.Empty, c);
			break;
		case "dung":
			Module.Command(new string[1] { "dung" }, c);
			break;
		default:
			c.AddString("Usage: it list <" + string.Join("|", ListNames) + ">   (creatures takes a filter: it list creatures <text>)");
			break;
		}
	}

	private static void StateBackupCommand(string command, string name, Terminal c)
	{
		bool confirm = command == "restore";
		if (MultiplayerAuthority.CanMutatePersistentState())
		{
			foreach (string item in StateBackup.Handle(command, name, confirm))
			{
				c.AddString(item);
			}
			return;
		}
		c.AddString(MultiplayerNetwork.RequestStateBackup(command, name, confirm));
	}

	private static void ResetCommand(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
		string text2 = string.Join(" ", args.Skip(2)).Trim();
		if (!Enumerable.Contains(PlayerCheck.ResetKinds, text) || text2.Length == 0)
		{
			c.AddString("Usage: it reset task|cargo|contract|dungeon <name or playerId | all>");
			return;
		}
		if (MultiplayerAuthority.CanMutatePersistentState())
		{
			foreach (string item in PlayerCheck.Reset(text, text2))
			{
				c.AddString(item);
			}
			return;
		}
		c.AddString(MultiplayerNetwork.RequestReset(text, text2));
	}

	private static void CheckPlayerCommand(string query, Terminal c)
	{
		if (query.Length == 0)
		{
			c.AddString("Usage: it checkplayer <name or playerId>  - boss kills, access, reputation, active shipments and contracts, cooldowns, for every trader");
			return;
		}
		if (MultiplayerAuthority.CanMutatePersistentState())
		{
			foreach (string item in PlayerCheck.Build(query))
			{
				c.AddString(item);
			}
			return;
		}
		c.AddString(MultiplayerNetwork.RequestCheckPlayer(query));
	}

	private static void CheckCommand(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
		string[] array = args.Skip(2).ToArray();
		switch (text)
		{
		case "list":
			PrintTraders(c);
			break;
		case "stock":
			foreach (string item in CustomStock.Report())
			{
				c.AddString(item);
			}
			{
				foreach (string item2 in CustomPrices.Report())
				{
					c.AddString(item2);
				}
				break;
			}
		case "items":
			PrintTreasures(c);
			break;
		case "route":
			PrintRoute(new string[1] { "route" }.Concat(array).ToArray(), c);
			break;
		case "findall":
			FindAllLocations(c);
			break;
		case "scroll":
			ListScrolls(c, wards: false);
			ListScrolls(c, wards: true);
			break;
		case "relic":
			RelicCommands.Run(new string[2] { "relic", "list" }, c);
			break;
		case "backup":
			StateBackupCommand("list", string.Empty, c);
			break;
		case "state":
			StateBackupCommand("state", string.Empty, c);
			break;
		case "world":
			StateBackupCommand("world", (array.Length != 0) ? array[0] : string.Empty, c);
			break;
		case "camp":
			ListCamps(c);
			break;
		case "blueprint":
			ListBlueprints(c);
			break;
		case "board":
			BoardCommand(new string[2] { "board", "prefabs" }.Concat(array).ToArray(), c);
			break;
		case "quest":
		{
			string text3 = ((array.Length != 0) ? array[0].ToLowerInvariant() : "list");
			if (text3 != "list" && text3 != "status" && text3 != "dumpui" && text3 != "dumpprefabs")
			{
				c.AddString("Usage: it check quest [list|status|dumpui|dumpprefabs [filter]]");
				break;
			}
			QuestCommand.Run(new string[1] { text3 }.Concat(array.Skip(1)).ToArray(), c);
			break;
		}
		case "placement":
		{
			foreach (string item3 in TraderPlacementCheck.Report())
			{
				c.AddString(item3);
			}
			break;
		}
		case "checkplayer":
			CheckPlayerCommand(string.Join(" ", array), c);
			break;
		case "mieteg":
		{
			string text4 = ((array.Length != 0) ? array[0].ToLowerInvariant() : "status");
			if (text4 != "status" && text4 != "sites" && text4 != "next")
			{
				c.AddString("Usage: it check mieteg [status|sites|next]");
				break;
			}
			MietegCommand(new string[2] { "mieteg", text4 }, c);
			break;
		}
		case "task":
			if (array.Length != 1)
			{
				c.AddString("Usage: it check task <traderId>");
				break;
			}
			TaskCommand(new string[3]
			{
				"task",
				"status",
				array[0]
			}, c);
			break;
		case "rep":
			if (array.Length < 1)
			{
				c.AddString("Usage: it check rep <traderId|all> [name or playerId]");
				break;
			}
			ReputationCommand(new string[2]
			{
				"rep",
				array[0]
			}.Concat(array.Skip(1)).ToArray(), c);
			break;
		case "access":
			if (array.Length != 1)
			{
				c.AddString("Usage: it check access <traderId>");
			}
			else
			{
				ShowAccess(array[0], c);
			}
			break;
		case "dung":
			Module.Command(new string[1] { "dung" }, c);
			break;
		case "creatures":
			CreaturesCommand(new string[1] { "creatures" }.Concat(array).ToArray(), c);
			break;
		case "content":
			ContentCheck.Command(array, c);
			break;
		case "armorsets":
		{
			string[] array2 = ArmorSetDump.Run().Split('\n');
			foreach (string text2 in array2)
			{
				c.AddString(text2.TrimEnd('\r'));
			}
			break;
		}
		default:
			c.AddString("Usage: it check <name>   (read-only). Names: " + string.Join(", ", CheckNames));
			break;
		}
	}

	private static bool IsAdminOrHost()
	{
		return Admin.IsLocal(MultiplayerNetwork.ServerGrantsAdmin);
	}

	private static void ExistingWorldCamps(string[] args, Terminal c)
	{
		if (args.Length >= 2 && Eq(args[1], "build"))
		{
			c.AddString(CampBuilding.Set((args.Length > 2) ? args[2] : ""));
			return;
		}
		if (args.Length >= 2 && Eq(args[1], "ground"))
		{
			GroundTools.Command(new string[1] { "ground" }.Concat(args.Skip(2)).ToArray(), c);
			return;
		}
		if (args.Length != 2 || (!Eq(args[1], "status") && !Eq(args[1], "force") && !Eq(args[1], "refresh")))
		{
			c.AddString("Usage: it camps status | it camps force | it camps refresh | it camps build [on|off] | it camps ground [size] | it camps ground fill [radius]");
			return;
		}
		if (Eq(args[1], "refresh"))
		{
			c.AddString(MultiplayerNetwork.RequestCampClear());
			int num = TraderCampBlueprint.RebuildAll();
			int num2 = 0;
			Vector3 v = ((Player.m_localPlayer != null) ? Player.m_localPlayer.transform.position : Vector3.zero);
			foreach (Heightmap allHeightmap in Heightmap.GetAllHeightmaps())
			{
				if (Utils.DistanceXZ(allHeightmap.transform.position, v) < 200f)
				{
					allHeightmap.Poke(2);
					num2++;
				}
			}
			c.AddString($"Camp buildings and traders refreshed: {num} camp(s) loaded near you; terrain repainted ({num2} ground tile(s)). Other players get the rebuilt buildings with 'it camps refresh' on their side or after a restart.");
			return;
		}
		c.AddString(MultiplayerNetwork.RequestCampGeneration(Eq(args[1], "status")));
		if (!Eq(args[1], "status"))
		{
			return;
		}
		foreach (string item in TraderSpotGuard.Problems())
		{
			c.AddString(item);
		}
	}

	private static void PrintHelp(Terminal c)
	{
		c.AddString("ImmersiveTrader commands (all need devcommands first; every one but 'it report', 'it status' and 'it traders' also needs a server administrator). The F5 list shows the ones in use; 'it check <name>' and the ones under 'more' are typed in full.");
		c.AddString("-- any player");
		c.AddString("  it status  - (any player) traders, Legendary Trader places and dungeon plots: numbers only");
		c.AddString("  it traders - (any player) one line per trader: standing, ready, broken, searching or not there");
		c.AddString("  it report = hypno report  - (any player) the same command twice: writes BepInEx/Hypnogoogic-report.txt (game, mods, changed settings, last warnings) for a bug report");
		c.AddString("-- players and their state");
		c.AddString("  it backup | it restore <copy>  - copies of the players' state (BepInEx/data/ImmersiveTrader/backups); 'it restore <copy>' puts the copy back at once (names: it list backup)");
		c.AddString("  it clear cargo|contract <name or playerId> [traderId]  - closes the open shipments / contracts of that character (all traders, or one) and frees the limit of 2; purchase cooldowns stay");
		c.AddString("  it clear cooldown <name or playerId | all>  - ends the purchase cooldowns of contracts and cargo at every trader (open orders and their limit stay)");
		c.AddString("  it reset task|cargo|contract|dungeon <name or playerId | all>  - the cooldowns of hunting tasks / cargo / sea Contracts / dungeons are over at every trader: everything of that kind can be taken again at once ('all' also those not online)");
		c.AddString("  it rep<traderId|all> [add <points> | reset] [name or playerId]  - shows / adds reputation points (the total stops at 64) / resets to 0, for you or for another player (an online player's name, or a playerId, also of one who is not online); 'all' = every trader");
		c.AddString("  it access <traderId>  - gives you this trader's access; type it again and the access is taken back");
		c.AddString("-- go to, find, spawn");
		c.AddString("  it goto <traderId> | mieteg | quest <questId>  - teleport to a trader's camp, to Mieteg, or to the target of a quest");
		c.AddString("  it find <traderId>  - show generated location position and add a map pin");
		c.AddString("  it spawn <traderId>  - a test copy of the trader (not saved)");
		c.AddString("  it spawn scroll|ward [all|<id>] [count]  - physical enhancement scrolls / ward scrolls (the list: it list scroll)");
		c.AddString("  it spawn relic [all|<id or prefab>] [count]  - Silver Token and biome Cores/Shards (the list: it list relic)");
		c.AddString("  it spawn quest [1-10] | bilewyrm [air] | seadragon | stag|greyling [1-10]  - quest items and creatures");
		c.AddString("-- camps");
		c.AddString("  it camps status     - which camps and Mieteg sites exist and stand, and how many dungeon plots are free");
		c.AddString("  it camps force      - place every remaining camp (always all 14; Mieteg sites: at least 10) in build-free zones, levelling rough ground, and put out abandoned dungeon rooms so their plots are free; requires a restart/zone reload");
		c.AddString("  it camps refresh    - clear + re-read camps.cfg and blueprints, rebuild buildings, put trader/board/caravan back, re-apply levelling and dirt under the houses (run it near the camp)");
		c.AddString("  it camps build [on|off] - lets everybody build, level and take down pieces inside the trader camps (saved with the world, also on a server); level the spot, then 'it camps refresh'");
		c.AddString("  it camps ground [size 5-60]  - levels a square of ground around you (25 m by default), paints it dirt and removes trees, rocks and bushes in it");
		c.AddString("  it camps ground fill [radius 2-30]  - stand on the rim of a hole: raises the ground inside the radius up to your height, never lowers it");
		c.AddString("  it camp [trader|board|caravan|wagon|drop|undo|restore]  - camp buildings (ImmersiveTrader-camps.cfg); trader/board/caravan/wagon = stands where you stand, facing where you look; drop = leave out the building next to you, undo = bring the last one back, restore = bring all back");
		c.AddString("  it camp edit | add [prefab] | remove | undo | save | cancel - edit individual building pieces, then publish the current layout through the host; in edit mode undo restores the last removed piece");
		c.AddString("  it world force      - the camps (as 'it camps force': every missing camp gets a place; the server does this by itself at start when a camp has none) and the vegetation (the seed plants, wild bushes and mushrooms of explored land, one roll for the chests that still hold their loot)");
		c.AddString("-- lists");
		c.AddString("  it list <" + string.Join("|", ListNames) + ">  - every list of this mod (creatures takes a filter)");
		c.AddString("-- read-only checks");
		c.AddString("  it check <name>  - lists, checks and dumps, nothing is changed. Names: " + string.Join(", ", CheckNames));
		c.AddString("-- more (typed in full; not in the F5 list)");
		c.AddString("  it route <sourceTraderId> <targetTraderId> | it findall | it placement | it checkplayer <name or playerId>");
		c.AddString("  it mieteg [status|sites|next]  - Legendary Mieteg schedule (sites and next are answered by the server)");
		c.AddString("  it check state | it check world <id>  - the copies of the players' state and the id they are read under (the second sets the id, if an earlier build remembered a wrong one)");
		c.AddString("  it task <offer|status|turnin> <traderId>");
		c.AddString("  it board prefabs [text]  - list prefab names to paste into ImmersiveTrader-boards.cfg");
		c.AddString("  it blueprint build <name> [distance] | clear  - local preview of a .vbuild from BepInEx/config/ImmersiveTrader/blueprints");
		c.AddString("  it lox [spawn [prefab]]  - find the Lox / wagon of Haldor's camp and game prefabs like it; spawn = a local copy in front of you");
		DummyCommands.Help(c);
		c.AddString("  it dung <start|back|cooldown|reset|env|warrior|test_brothers|test_wraith>  - start a run of a dungeon (start crypt|swamp|chasm|ice [level]), out of a run, reset your cooldowns, put the nearest dungeon room back, lift a stuck fog, spawn a boss (test_ = in no dungeon yet); 'it list dung' lists them");
		c.AddString("  it quest status|open|step|complete|reset|scenery|dumpui|dumpprefabs  - the quests (the list: it list quest; it goto quest <questId> teleports to a quest's target)");
		c.AddString("  foods and garden: it spawn food [Fxx] [1–20] [tier 1–3] | it spawn raw [1–20] | it spawn seeds|harvest|plants [1–50] | it garden nearby | it spawn garden [1–50] | it list food|plants|garden | it status | it paste <name>|clear | it copyarea <name> <x> <y> <z> [radius] [filter] | it dumpnear [radius] [filter] | it dumploc <location> | it dumpsprites ui|status|items [filter]|sprites <filter>|questitems|screen [seconds]");
	}

	private static void LoxCommand(string[] args, Terminal c)
	{
		GameObject gameObject = null;
		ZoneSystem.ZoneLocation zoneLocation = ZoneManager.Instance.GetZoneLocation("Vendor_BlackForest");
		if (zoneLocation != null)
		{
			zoneLocation.m_prefab.Load();
			GameObject asset = zoneLocation.m_prefab.Asset;
			if (asset != null)
			{
				List<Transform> found = (from t in asset.GetComponentsInChildren<Transform>(includeInactive: true)
					where Wanted(t.name)
					select t).ToList();
				List<Transform> list = found.Where((Transform t) => !found.Any((Transform o) => o != t && t.IsChildOf(o))).ToList();
				c.AddString($"Haldor's camp (Vendor_BlackForest): {list.Count} Lox/wagon-like part(s).");
				foreach (Transform item in list)
				{
					c.AddString($"  {item.name} at {item.position - asset.transform.position} from the centre, " + $"{item.GetComponentsInChildren<Renderer>(includeInactive: true).Length} renderers");
				}
				if (list.Count == 0)
				{
					c.AddString("  top-level parts: " + string.Join(", ", from Transform t in asset.transform
						select t.name));
				}
				gameObject = list.FirstOrDefault()?.gameObject;
			}
		}
		List<GameObject> list2 = ((ZNetScene.instance == null) ? new List<GameObject>() : ZNetScene.instance.m_prefabs.Where((GameObject p) => p != null && Wanted(p.name)).ToList());
		c.AddString("Game prefabs: " + ((list2.Count == 0) ? "none" : string.Join(", ", list2.Select((GameObject p) => p.name))));
		if (args.Length < 2 || !Eq(args[1], "spawn"))
		{
			return;
		}
		if (args.Length >= 3)
		{
			gameObject = list2.FirstOrDefault((GameObject p) => string.Equals(p.name, args[2], StringComparison.OrdinalIgnoreCase)) ?? ZNetScene.instance?.GetPrefab(args[2]);
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (gameObject == null)
		{
			c.AddString("Nothing to spawn: use it lox spawn <prefab name from the list>.");
			return;
		}
		bool activeSelf = gameObject.activeSelf;
		gameObject.SetActive(value: false);
		GameObject gameObject2;
		try
		{
			gameObject2 = UnityEngine.Object.Instantiate(gameObject);
		}
		finally
		{
			gameObject.SetActive(activeSelf);
		}
		gameObject2.name = "ImmersiveTrader_LoxPreview_" + gameObject.name;
		for (int num = 0; num < 4; num++)
		{
			bool flag = false;
			MonoBehaviour[] componentsInChildren = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			foreach (MonoBehaviour monoBehaviour in componentsInChildren)
			{
				if (!(monoBehaviour == null))
				{
					try
					{
						UnityEngine.Object.DestroyImmediate(monoBehaviour);
						flag = true;
					}
					catch (Exception)
					{
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
		Joint[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Joint>(includeInactive: true);
		for (int num2 = 0; num2 < componentsInChildren2.Length; num2++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[num2]);
		}
		Rigidbody[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int num2 = 0; num2 < componentsInChildren3.Length; num2++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[num2]);
		}
		Vector3 vector = localPlayer.transform.position + localPlayer.transform.forward * 5f;
		if (ZoneSystem.instance != null)
		{
			vector.y = ZoneSystem.instance.GetGroundHeight(vector);
		}
		gameObject2.transform.SetPositionAndRotation(vector, Quaternion.LookRotation(-localPlayer.transform.forward));
		gameObject2.SetActive(value: true);
		c.AddString("Local copy of " + gameObject.name + " placed 5 m in front of you (not saved; gone after relog).");
		static bool Wanted(string name)
		{
			return new string[4] { "lox", "wagon", "cart", "pack" }.Any((string w) => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
		}
	}

	private static void SpawnCommand(string[] args, Terminal c)
	{
		if (args.Length >= 2)
		{
			string[] array = args.Skip(2).ToArray();
			string text = args[1].ToLowerInvariant();
			switch (text)
			{
			case "scroll":
			case "ward":
			case "relic":
				if (array.Length == 0 || Eq(array[0], "list"))
				{
					c.AddString("The lists: it list scroll (scrolls and wards) | it list relic");
					return;
				}
				break;
			}
			switch (text)
			{
			case "scroll":
				SpawnScrolls(array, wards: false, c);
				return;
			case "ward":
				SpawnScrolls(array, wards: true, c);
				return;
			case "relic":
				RelicCommands.Run(new string[1] { "relic" }.Concat(array).ToArray(), c);
				return;
			}
		}
		SpawnTrader(args, c);
	}

	private static void ListScrolls(Terminal c, bool wards)
	{
		c.AddString(wards ? ("Ward scrolls (console only): " + string.Join(", ", EnhancementScrollItems.RegisteredWardIds)) : ("Registered enhancement scrolls: " + string.Join(", ", EnhancementScrollItems.RegisteredIds)));
	}

	private static void SpawnScrolls(string[] rest, bool wards, Terminal c)
	{
		string text = (wards ? "ward" : "scroll");
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (rest.Length == 0 || Eq(rest[0], "list"))
		{
			ListScrolls(c, wards);
			return;
		}
		List<string> list = (wards ? EnhancementScrollItems.RegisteredWardIds : EnhancementScrollItems.RegisteredIds).ToList();
		if (Eq(rest[0], "all"))
		{
			int num = 0;
			foreach (string item in list)
			{
				GameObject gameObject = ObjectDB.instance?.GetItemPrefab(EnhancementScrollItems.PrefabName(item));
				if (gameObject != null && localPlayer.GetInventory().CanAddItem(gameObject, 1) && localPlayer.GetInventory().AddItem(gameObject, 1))
				{
					num++;
				}
			}
			c.AddString(string.Format("Given {0} {1} scrolls (one of each).", num, wards ? "ward" : "enhancement"));
			return;
		}
		string text2 = rest[0].ToLowerInvariant();
		if (!list.Contains(text2))
		{
			c.AddString("Not a registered " + text + ". Use: it spawn " + text);
			return;
		}
		int result = 1;
		if (rest.Length >= 2 && (!int.TryParse(rest[1], out result) || result < 1 || result > 10))
		{
			c.AddString("Usage: it spawn " + text + " <id> [count 1-10]");
			return;
		}
		GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab(EnhancementScrollItems.PrefabName(text2));
		if (gameObject2 == null)
		{
			c.AddString("Scroll prefab not found in ObjectDB.");
		}
		else if (!localPlayer.GetInventory().CanAddItem(gameObject2, result))
		{
			c.AddString("Not enough inventory space.");
		}
		else if (!localPlayer.GetInventory().AddItem(gameObject2, result))
		{
			c.AddString("Could not add scroll.");
		}
		else
		{
			c.AddString($"Given {result}x Scroll of {EnhancementStatusRegistry.DisplayName(text2)}.");
		}
	}

	private static void AccessCommand(string[] args, Terminal c)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (args.Length != 2)
		{
			c.AddString("Usage: it access <traderId>  - gives you this trader's access; type it again and the access is taken back");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[1]);
		if (traderDefinition == null || traderDefinition.IsLegendary)
		{
			c.AddString("Unknown regular trader. Use 'it check list'.");
			return;
		}
		bool flag = ProgressionGate.HasAccessKey(localPlayer, traderDefinition.Id);
		if (flag)
		{
			ProgressionGate.RevokeAccess(localPlayer, traderDefinition.Id);
		}
		else
		{
			ProgressionGate.GrantAccess(localPlayer, traderDefinition.Id);
		}
		c.AddString(traderDefinition.Name + ": access " + (flag ? "taken back" : "given") + ".");
		if (!Plugin.ManualAccess.Value)
		{
			c.AddString("Manual access is off, so giving and taking back change nothing.");
		}
		PrintAccess(localPlayer, traderDefinition, c);
	}

	private static void ShowAccess(string traderId, Terminal c)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(traderId);
		if (traderDefinition == null || traderDefinition.IsLegendary)
		{
			c.AddString("Unknown regular trader. Use 'it check list'.");
		}
		else
		{
			PrintAccess(localPlayer, traderDefinition, c);
		}
	}

	private static void PrintAccess(Player player, TraderDefinition trader, Terminal c)
	{
		bool flag = ProgressionGate.IsRewardTierUnlocked(player, trader.BiomeTier);
		bool flag2 = ProgressionGate.HasAccess(player, trader.Id);
		int num = ProgressionGate.HighestKnownMaterialTier(player);
		c.AddString(string.Format("{0}: access={1}; personal boss key or material progress={2}; highest known material tier={3}; manual access={4}.", trader.Name, (flag | flag2) ? "open" : "locked", flag ? "recognized" : "unrecognized", num, flag2 ? "granted" : "none"));
	}

	private static void ReputationCommand(string[] args, Terminal c)
	{
		if (args.Length < 2)
		{
			c.AddString("Usage: it rep <traderId|all> [add <points> | reset] [name or playerId]   (no player = you)");
			return;
		}
		string action = "show";
		int result = 0;
		int count = 2;
		if (args.Length > 2 && Eq(args[2], "add"))
		{
			action = "add";
			if (args.Length < 4 || !int.TryParse(args[3], NumberStyles.None, CultureInfo.InvariantCulture, out result) || result <= 0)
			{
				c.AddString("Usage: it rep <traderId|all> add <points> [name or playerId]");
				return;
			}
			count = 4;
		}
		else if (args.Length > 2 && Eq(args[2], "reset"))
		{
			action = "reset";
			count = 3;
		}
		string query = string.Join(" ", args.Skip(count)).Trim();
		string trader = "all";
		if (!Eq(args[1], "all"))
		{
			TraderDefinition traderDefinition = FindTrader(args[1]);
			if (traderDefinition == null)
			{
				c.AddString("Unknown trader. Use 'it list'.");
				return;
			}
			trader = traderDefinition.Id;
		}
		Player localPlayer = Player.m_localPlayer;
		long self = ((localPlayer != null) ? localPlayer.GetPlayerID() : 0);
		if (ZNet.instance != null && ZNet.instance.IsServer())
		{
			foreach (string item in PlayerCheck.Rep(action, trader, result, query, self))
			{
				c.AddString(item);
			}
			return;
		}
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
		}
		else
		{
			c.AddString(MultiplayerNetwork.RequestReputation(action, trader, result, query, self));
		}
	}

	private static void PrintTraders(Terminal c)
	{
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			c.AddString($"{trader.Id} - {trader.Name} [{trader.Biome}] tier={trader.BiomeTier}");
		}
	}

	private static TraderDefinition? FindTrader(string id)
	{
		return TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => Eq(t.Id, id));
	}

	private static void FindLocation(string[] args, Terminal c)
	{
		if (Player.m_localPlayer == null || ZoneSystem.instance == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (args.Length < 2)
		{
			c.AddString("Usage: it find <traderId>");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[1]);
		if (traderDefinition == null)
		{
			c.AddString("Unknown regular trader.");
		}
		else if (traderDefinition.IsLegendary)
		{
			c.AddString("Mieteg moves between sites: use 'it check mieteg sites' or 'it goto mieteg'.");
		}
		else
		{
			AddLocationPins(c, traderDefinition.Id);
		}
	}

	private static void GotoLocation(string[] args, Terminal c)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZoneSystem.instance == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (args.Length >= 2 && Eq(args[1], "quest"))
		{
			QuestCommand.Goto((args.Length > 2) ? args[2] : string.Empty, c);
			return;
		}
		if (args.Length != 2)
		{
			c.AddString("Usage: it goto <traderId> | mieteg | quest <questId>   (traders: it list npc, quests: it list quest)");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[1]);
		Vector3 position;
		if (Eq(args[1], "mieteg") || (traderDefinition != null && traderDefinition.IsLegendary))
		{
			if (!LegendaryMietegSchedule.TryGetActive(out LegendaryMietegSchedule.State state))
			{
				c.AddString("Mieteg is nowhere right now.");
				return;
			}
			localPlayer.TeleportTo(state.Position + new Vector3(3f, 2f, 3f), Quaternion.identity, distantTeleport: true);
			c.AddString($"Teleporting to Mieteg ({state.Site}) at x={state.Position.x:0}, z={state.Position.z:0}.");
		}
		else if (traderDefinition == null)
		{
			c.AddString("Unknown regular trader. Use 'it check list'.");
		}
		else if (!TraderLocationDirectory.TryGet(traderDefinition.Id, out position))
		{
			MultiplayerNetwork.RequestTraderLocations();
			c.AddString(MultiplayerNetwork.IsServerAuthority ? ("No generated location for " + traderDefinition.Name + " in this world.") : (traderDefinition.Name + "'s camp is not known yet: asked the server, try again in a moment."));
		}
		else
		{
			Vector3 pos = position + new Vector3(0f, 2f, 3f);
			localPlayer.TeleportTo(pos, localPlayer.transform.rotation, distantTeleport: true);
			localPlayer.StartCoroutine(AimAtBoard(localPlayer, traderDefinition.Id));
			c.AddString($"Teleporting to {traderDefinition.Name} at x={pos.x:0}, z={pos.z:0}.");
		}
	}

	private static void FindAllLocations(Terminal c)
	{
		if (Player.m_localPlayer == null || ZoneSystem.instance == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (!MultiplayerNetwork.IsServerAuthority && !TraderLocationDirectory.HasServerList)
		{
			MultiplayerNetwork.RequestTraderLocations();
			c.AddString("Asked the server for the trader camps; run it findall again in a moment.");
		}
		c.AddString($"ZoneSystem location instances visible here: {ZoneSystem.instance.m_locationInstances.Count}; server={ZNet.instance?.IsServer()}.");
		List<TraderDefinition> list = TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary).ToList();
		int num = 0;
		int num2 = 0;
		List<string> list2 = new List<string>();
		foreach (TraderDefinition item in list)
		{
			int num3 = AddLocationPins(c, item.Id, reportMissing: false, pin: false);
			num2 += num3;
			if (num3 > 0)
			{
				num++;
			}
			else
			{
				list2.Add(item.Id);
				c.AddString("MISSING: " + item.Name + " [" + item.Id + "] (" + item.Biome + ") has no generated location.");
			}
			if (PrefabManager.Instance.GetPrefab("ImmersiveTrader_NPCLOOK_" + item.Id) == null)
			{
				c.AddString("MISSING PREFAB: " + item.Id + " has no NPCLOOK shell.");
			}
		}
		c.AddString($"ImmersiveTrader locations: {num}/{list.Count} traders placed; {num2} locations listed (no map pins).");
		if (MultiplayerNetwork.IsServerAuthority)
		{
			c.AddString($"Legendary Mieteg: {LegendaryMietegSchedule.GeneratedSites().Count()} generated sites (rotating, not counted above) - 'it mieteg sites'.");
		}
		else
		{
			c.AddString("Legendary Mieteg: rotating sites, not counted above - 'it mieteg sites' lists them.");
		}
		if (list2.Count <= 0)
		{
			return;
		}
		c.AddString("Missing trader IDs: " + string.Join(", ", list2));
		foreach (string item2 in (from x in ZoneSystem.instance.m_locationInstances.Values
			where x.m_location != null
			select x.m_location.m_prefabName into x
			where x != null && x.IndexOf("ImmersiveTrader", StringComparison.OrdinalIgnoreCase) >= 0
			select x).Distinct().Take(8))
		{
			c.AddString("Found location name: " + item2);
		}
		c.AddString("If this is a multiplayer client, this local list may be incomplete; check the host log before concluding locations are missing.");
	}

	private static int AddLocationPins(Terminal c, string traderId, bool reportMissing = true, bool pin = true)
	{
		if (!TraderLocationDirectory.TryGet(traderId, out var position))
		{
			if (reportMissing)
			{
				c.AddString("Location ImmersiveTrader_Location_" + traderId + " is not known on this peer.");
			}
			return 0;
		}
		string text = "IT: " + (FindTrader(traderId)?.Name ?? traderId);
		if (pin)
		{
			Minimap.instance?.AddPin(position, Minimap.PinType.Icon3, text, save: true, isChecked: false, 0L);
		}
		c.AddString($"{text} at x={position.x:0}, z={position.z:0}, distance={Vector3.Distance(Player.m_localPlayer.transform.position, position):0}m");
		return 1;
	}

	private static void SpawnTrader(string[] args, Terminal c)
	{
		if (Player.m_localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (args.Length < 2)
		{
			c.AddString("Usage: it spawn <traderId> | scroll | ward | relic | quest | bilewyrm | seadragon | stag | greyling   (traders: it check list)");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[1]);
		if (traderDefinition == null)
		{
			c.AddString("Unknown trader. Use 'it list'.");
			return;
		}
		string text = (traderDefinition.IsLegendary ? ("ImmersiveTrader_NPC_" + traderDefinition.Id) : ("ImmersiveTrader_NPCLOOK_" + traderDefinition.Id));
		GameObject prefab = PrefabManager.Instance.GetPrefab(text);
		if (prefab == null)
		{
			c.AddString("Prefab not registered: " + text);
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		bool activeSelf = prefab.activeSelf;
		prefab.SetActive(value: false);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, localPlayer.transform.position + localPlayer.transform.forward * 2f, Quaternion.identity);
		prefab.SetActive(activeSelf);
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = false;
		}
		gameObject.SetActive(value: true);
		c.AddString("Spawned " + traderDefinition.Name + " (test copy, not saved; disappears on reload).");
	}

	private static void PrintTreasures(Terminal c)
	{
		if (Player.m_localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		IReadOnlyList<InventoryTreasureService.CarriedTreasure> carried = InventoryTreasureService.GetCarried(Player.m_localPlayer);
		if (carried.Count == 0)
		{
			c.AddString("No active ImmersiveTrader shipments.");
			return;
		}
		int num = 1;
		foreach (InventoryTreasureService.CarriedTreasure item in carried)
		{
			TraderDefinition traderDefinition = FindTrader(item.SourceTraderId);
			c.AddString($"#{num++} {item.TreasureId} | from={traderDefinition?.Name ?? item.SourceTraderId} | tier={item.SourceBiomeTier} | shipment={item.ShipmentId}");
		}
		c.AddString($"Active shipments: {carried.Count} (at most {ActivitySettings.CargoMaxCarried.Value} per trader)");
	}

	private static void TaskCommand(string[] args, Terminal c)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			c.AddString("Enter a world first.");
			return;
		}
		if (args.Length < 3)
		{
			c.AddString("Usage: it task <offer|status|turnin> <traderId>");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[2]);
		if (traderDefinition == null)
		{
			c.AddString("Unknown trader ID.");
			return;
		}
		switch (args[1].ToLowerInvariant())
		{
		case "offer":
		{
			TraderActivityDefinition[] array = TraderActivityRegistry.OfferedBy(traderDefinition.Id).ToArray();
			if (array.Length == 0)
			{
				c.AddString("No contracts offered by this trader.");
				break;
			}
			TraderActivityDefinition[] array2 = array;
			foreach (TraderActivityDefinition traderActivityDefinition in array2)
			{
				c.AddString($"{traderActivityDefinition.Title}: Target={traderActivityDefinition.TargetPrefab} x{ContractTargets.Required(traderActivityDefinition, 1)}, reward=+{traderActivityDefinition.RewardSkillLevels:0} levels {traderActivityDefinition.RewardSkill}");
			}
			break;
		}
		case "status":
			c.AddString(TraderActivityService.GetStatus(localPlayer, traderDefinition.Id));
			break;
		case "turnin":
			c.AddString(TraderActivityService.TryTurnInPhysical(localPlayer, traderDefinition.Id) ? "Task interaction handled." : "No active task.");
			break;
		default:
			c.AddString("Usage: it task <offer|status|turnin> <traderId>");
			break;
		}
	}

	private static void PrintRoute(string[] args, Terminal c)
	{
		if (args.Length < 3)
		{
			c.AddString("Usage: it route <sourceTraderId> <targetTraderId>");
			return;
		}
		TraderDefinition traderDefinition = FindTrader(args[1]);
		TraderDefinition traderDefinition2 = FindTrader(args[2]);
		if (traderDefinition == null || traderDefinition2 == null)
		{
			c.AddString("Unknown trader ID.");
			return;
		}
		if (traderDefinition.Id == traderDefinition2.Id)
		{
			c.AddString("Same trader cannot receive its own shipment.");
			return;
		}
		if (traderDefinition2.IsLegendary)
		{
			c.AddString(traderDefinition.Name + " -> " + traderDefinition2.Name + ": legendary fixed reward table (no distance multiplier).");
			return;
		}
		float multiplier = RewardScaling.GetMultiplier(traderDefinition.BiomeTier, traderDefinition2.BiomeTier);
		c.AddString($"{traderDefinition.Name} (tier {traderDefinition.BiomeTier}) -> {traderDefinition2.Name} (tier {traderDefinition2.BiomeTier}) = x{multiplier:0.##}");
	}

	private static void CreaturesCommand(string[] args, Terminal c)
	{
		if (ZNetScene.instance == null)
		{
			c.AddString("World not loaded.");
			return;
		}
		string text = ((args.Length > 1) ? string.Join(" ", args.Skip(1)) : string.Empty);
		List<string> list = new List<string>();
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
			if (!(character == null))
			{
				string text2 = GameText.Localize(character.m_name);
				if (text.Length <= 0 || prefab.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					list.Add(prefab.name + " = " + text2 + (character.IsBoss() ? " [BOSS]" : ""));
				}
			}
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		foreach (string item in list)
		{
			c.AddString(item);
		}
		c.AddString($"{list.Count} creature prefabs.");
		try
		{
			string text3 = Path.Combine(Paths.ConfigPath, "ImmersiveTrader-creatures.txt");
			File.WriteAllLines(text3, list);
			c.AddString("Saved: " + text3);
		}
		catch (Exception ex)
		{
			c.AddString("Could not save list: " + ex.Message);
		}
	}

	private static void MietegCommand(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : "status");
		long num = LegendaryMietegSchedule.CurrentDay();
		if (!(text == "sites"))
		{
			if (text == "next")
			{
				if (!MultiplayerNetwork.IsServerAuthority)
				{
					c.AddString(MultiplayerNetwork.RequestMietegAdmin(relocate: true));
					return;
				}
				c.AddString(LegendaryMietegSchedule.Relocate(num, LegendaryMietegSchedule.ServerState()?.Site) ? "Mieteg moved." : "No generated Mieteg sites.");
			}
			if (LegendaryMietegSchedule.TryGetActive(out LegendaryMietegSchedule.State state))
			{
				c.AddString($"Mieteg: {state.Site} at {state.Position.x:0},{state.Position.z:0}; day {num}, stays until day {state.EndDay} (exclusive).");
			}
			else
			{
				c.AddString($"Mieteg: no active appearance known on this peer (day {num}).");
			}
			return;
		}
		if (!MultiplayerNetwork.IsServerAuthority)
		{
			c.AddString(MultiplayerNetwork.RequestMietegAdmin(relocate: false));
			return;
		}
		List<KeyValuePair<string, Vector3>> list = LegendaryMietegSchedule.GeneratedSites().ToList();
		foreach (KeyValuePair<string, Vector3> item in list)
		{
			c.AddString($"{item.Key} at {item.Value.x:0},{item.Value.z:0}");
		}
		c.AddString($"{list.Count} generated sites; chance per site {((list.Count > 1) ? (100f / (float)(list.Count - 1)) : 100f):0.#}%.");
	}

	private static void BoardCommand(string[] args, Terminal c)
	{
		if (((args.Length > 1) ? args[1].ToLowerInvariant() : "help") == "prefabs")
		{
			if (!(ZNetScene.instance == null))
			{
				string filter = ((args.Length > 2) ? string.Join(" ", args.Skip(2)) : string.Empty);
				List<string> list = (from p in ZNetScene.instance.m_prefabs
					where p != null && p.GetComponent<Piece>() != null && (filter.Length == 0 || p.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
					select p.name).OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase).ToList();
				foreach (string item in list.Take(200))
				{
					c.AddString(item);
				}
				c.AddString(string.Format("{0} building pieces{1}.", list.Count, (list.Count > 200) ? " (first 200 shown)" : string.Empty));
				try
				{
					string text = Path.Combine(Paths.ConfigPath, "ImmersiveTrader-pieces.txt");
					File.WriteAllLines(text, list);
					c.AddString("Saved: " + text);
					return;
				}
				catch (Exception ex)
				{
					c.AddString("Could not save list: " + ex.Message);
					return;
				}
			}
			c.AddString("Enter a world first.");
		}
		else
		{
			c.AddString("it board prefabs [text]");
		}
	}

	private static void BlueprintCommand(string[] args, Terminal c)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
		if (!(text == "build"))
		{
			if (text == "clear")
			{
				c.AddString($"Blueprint previews removed: {BlueprintLibrary.ClearPreviews()}.");
			}
			else
			{
				c.AddString("it blueprint build <name> [distance] | it blueprint clear   (the blueprints: it list blueprint)");
			}
		}
		else if (Player.m_localPlayer == null || ZNetScene.instance == null)
		{
			c.AddString("Enter a world first.");
		}
		else if (args.Length < 3)
		{
			c.AddString("Usage: it blueprint build <name> [distance]");
		}
		else
		{
			float distance = ((args.Length > 3 && float.TryParse(args[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result)) ? result : 6f);
			c.AddString(BlueprintLibrary.Preview(args[2], Player.m_localPlayer, distance));
		}
	}

	private static void ListBlueprints(Terminal c)
	{
		List<string> list = BlueprintLibrary.List().ToList();
		foreach (string item in list)
		{
			c.AddString("  " + item);
		}
		c.AddString($"{list.Count} blueprint(s) in {BlueprintLibrary.Folder}");
	}

	private static IEnumerator AimAtBoard(Player player, string traderId)
	{
		while (player != null && player.IsTeleporting())
		{
			TraderNoticeBoard traderNoticeBoard = TraderNoticeBoard.Standing(traderId);
			if (traderNoticeBoard != null)
			{
				Aim(player, traderNoticeBoard);
			}
			yield return null;
		}
	}

	private static void Aim(Player player, TraderNoticeBoard board)
	{
		Vector3 forward = board.transform.forward;
		Vector3 position = board.transform.position;
		TraderCaravan traderCaravan = TraderCaravan.Standing(board.TraderId);
		bool flag = TraderSafeZone.TryNearest(position, 80f, out var centre, out var radius);
		float[] array = new float[4] { 6f, 7.5f, 9f, 11f };
		foreach (float num in array)
		{
			float[] array2 = new float[10] { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f, 180f };
			foreach (float y in array2)
			{
				Vector3 vector = Quaternion.Euler(0f, y, 0f) * forward;
				Vector3 vector2 = position + vector * num;
				if (traderCaravan != null)
				{
					Vector3 vector3 = vector2 - traderCaravan.transform.position;
					vector3.y = 0f;
					if (vector3.magnitude < 6f)
					{
						continue;
					}
				}
				if (flag)
				{
					Vector3 vector4 = vector2 - centre;
					vector4.y = 0f;
					if (vector4.magnitude > radius)
					{
						continue;
					}
				}
				if (ZoneSystem.instance != null)
				{
					vector2.y = ZoneSystem.instance.GetGroundHeight(vector2);
				}
				if (!Physics.OverlapCapsule(vector2 + Vector3.up * 0.6f, vector2 + Vector3.up * 1.7f, 0.45f, -1, QueryTriggerInteraction.Ignore).Any((Collider hit) => hit != null && !hit.transform.IsChildOf(player.transform)))
				{
					TeleportSpot(player) = vector2 + Vector3.up * 0.2f;
					TeleportTurn(player) = Quaternion.LookRotation(-vector);
					return;
				}
			}
		}
	}

	private static void CampCommand(string[] args, Terminal c)
	{
		if (CampEditor.Command(args, c))
		{
			return;
		}
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : string.Empty);
		CampLayout.Placement placement2;
		switch (text)
		{
		case "undo":
		case "restore":
		{
			Player localPlayer4 = Player.m_localPlayer;
			if (localPlayer4 == null)
			{
				c.AddString("Enter a world first.");
				break;
			}
			TraderCampBlueprint camp = TraderCampBlueprint.Nearest(localPlayer4.transform.position, 120f);
			if (camp == null)
			{
				c.AddString("No camp building within 120 m.");
				break;
			}
			List<string> list4 = File.ReadAllLines(CampBlueprintConfig.FilePath).ToList();
			int num12 = list4.FindIndex((string l) =>
			{
				string[] array = (from x in l.Split(';')
					select x.Trim()).ToArray();
				return array != null && array.Length > 2 && array[0] == "building" && array[1] == camp.TraderId;
			});
			if (num12 < 0)
			{
				c.AddString("No building line for " + camp.TraderId + ".");
				break;
			}
			List<string> list5 = (from x in list4[num12].Split(';')
				select x.Trim()).ToList();
			List<int> list6 = (from x in list5.Select((string p, int i) => (p: p, i: i))
				where x.p.StartsWith("remove=", StringComparison.OrdinalIgnoreCase)
				select x.i).ToList();
			if (list6.Count == 0)
			{
				c.AddString(camp.TraderId + ": nothing is left out.");
				break;
			}
			if (text == "undo")
			{
				list5.RemoveAt(list6.Last());
			}
			else
			{
				foreach (int item in list6.OrderByDescending((int i) => i))
				{
					list5.RemoveAt(item);
				}
			}
			list4[num12] = string.Join(" ; ", list5);
			File.WriteAllLines(CampBlueprintConfig.FilePath, list4);
			int num13 = TraderCampBlueprint.RebuildAll();
			c.AddString(string.Format("{0}; {1} camp(s) rebuilt.", (text == "undo") ? "Last building brought back" : $"{list6.Count} building(s) brought back", num13));
			c.AddString("Now: " + list4[num12]);
			break;
		}
		case "caravan":
		{
			Player localPlayer2 = Player.m_localPlayer;
			if (localPlayer2 == null)
			{
				c.AddString("Enter a world first.");
				break;
			}
			TraderCaravan traderCaravan = TraderCaravan.Nearest(localPlayer2.transform.position, 120f);
			if (traderCaravan == null || traderCaravan.transform.parent == null)
			{
				c.AddString("No caravan within 120 m.");
				break;
			}
			string id2 = traderCaravan.TraderId;
			TraderCampBlueprint traderCampBlueprint2 = TraderCampBlueprint.Nearest(localPlayer2.transform.position, 120f);
			string text7;
			if (traderCampBlueprint2 != null && traderCampBlueprint2.TraderId == id2 && traderCampBlueprint2.ToFile(localPlayer2.transform.position, localPlayer2.transform.eulerAngles.y, out placement2, out Vector3 file2, out float fileYaw2))
			{
				text7 = "caravan  ; " + id2 + " ; file ; " + F2(file2.x) + " ; " + F2(file2.y) + " ; " + F2(file2.z) + " ; " + F2(fileYaw2);
			}
			else
			{
				Vector3 vector = traderCaravan.transform.parent.InverseTransformPoint(localPlayer2.transform.position);
				float num6 = Mathf.Repeat(localPlayer2.transform.eulerAngles.y - traderCaravan.transform.parent.eulerAngles.y, 360f);
				text7 = "caravan  ; " + id2 + " ; " + F2(vector.x) + " ; " + F2(vector.z) + " ; " + F2(num6);
				traderCaravan.Relocate(new Vector3(vector.x, 0f, vector.z), num6);
			}
			List<string> list2 = File.ReadAllLines(CampBlueprintConfig.FilePath).ToList();
			int num7 = list2.FindIndex((string l) =>
			{
				string[] array = (from x in l.Split(';')
					select x.Trim()).ToArray();
				return array != null && array.Length > 1 && array[0] == "caravan" && array[1] == id2;
			});
			if (num7 >= 0)
			{
				list2[num7] = text7;
			}
			else
			{
				list2.Add(text7);
			}
			File.WriteAllLines(CampBlueprintConfig.FilePath, list2);
			int num8 = TraderCampBlueprint.RebuildAll();
			c.AddString($"Saved: {text7} ({num8} camp(s) rebuilt). Send this line to keep it as the default.");
			break;
		}
		case "dummy":
			DummyCommands.Save(args, c);
			break;
		case "wagon":
		{
			Player localPlayer3 = Player.m_localPlayer;
			if (localPlayer3 == null)
			{
				c.AddString("Enter a world first.");
				break;
			}
			TraderWagon traderWagon = TraderWagon.Nearest(localPlayer3.transform.position, 120f);
			if (traderWagon == null || traderWagon.transform.parent == null)
			{
				c.AddString("No wagon spot within 120 m.");
				break;
			}
			string id3 = traderWagon.TraderId;
			TraderCampBlueprint traderCampBlueprint3 = TraderCampBlueprint.Nearest(localPlayer3.transform.position, 120f);
			string text8;
			if (traderCampBlueprint3 != null && traderCampBlueprint3.TraderId == id3 && traderCampBlueprint3.ToFile(localPlayer3.transform.position, localPlayer3.transform.eulerAngles.y, out placement2, out Vector3 file3, out float fileYaw3))
			{
				text8 = "wagon    ; " + id3 + " ; file ; " + F3(file3.x) + " ; " + F3(file3.y) + " ; " + F3(file3.z) + " ; " + F3(fileYaw3);
			}
			else
			{
				Vector3 vector2 = traderWagon.transform.parent.InverseTransformPoint(localPlayer3.transform.position);
				float num9 = Mathf.Repeat(localPlayer3.transform.eulerAngles.y - traderWagon.transform.parent.eulerAngles.y, 360f);
				text8 = "wagon    ; " + id3 + " ; " + F3(vector2.x) + " ; " + F3(vector2.z) + " ; " + F3(num9);
				traderWagon.Relocate(new Vector3(vector2.x, 0f, vector2.z), num9);
			}
			List<string> list3 = File.ReadAllLines(CampBlueprintConfig.FilePath).ToList();
			int num10 = list3.FindIndex((string l) =>
			{
				string[] array = (from x in l.Split(';')
					select x.Trim()).ToArray();
				return array != null && array.Length > 1 && array[0] == "wagon" && array[1] == id3;
			});
			if (num10 >= 0)
			{
				list3[num10] = text8;
			}
			else
			{
				list3.Add(text8);
			}
			File.WriteAllLines(CampBlueprintConfig.FilePath, list3);
			int num11 = TraderCampBlueprint.RebuildAll();
			c.AddString($"Saved: {text8} ({num11} camp(s) rebuilt). Send this line to keep it as the default.");
			break;
		}
		case "trader":
		case "drop":
		case "board":
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				c.AddString("Enter a world first.");
				break;
			}
			TraderCampBlueprint traderCampBlueprint = TraderCampBlueprint.Nearest(localPlayer.transform.position, 120f);
			if (traderCampBlueprint == null || !traderCampBlueprint.ToFile(localPlayer.transform.position, localPlayer.transform.eulerAngles.y, out CampLayout.Placement placement, out Vector3 file, out float fileYaw))
			{
				c.AddString("No camp building within 120 m.");
				break;
			}
			string id = traderCampBlueprint.TraderId;
			List<string> list = File.ReadAllLines(CampBlueprintConfig.FilePath).ToList();
			if (text == "board")
			{
				string text2 = "board    ; " + id + " ; file ; " + F(file.x) + " ; " + F(file.y) + " ; " + F(file.z) + " ; " + F(fileYaw);
				int num = list.FindIndex((string l) =>
				{
					string[] array = Fields(l);
					return array != null && array.Length > 1 && array[0] == "board" && array[1] == id;
				});
				if (num >= 0)
				{
					list[num] = text2;
				}
				else
				{
					list.Add(text2);
				}
				File.WriteAllLines(CampBlueprintConfig.FilePath, list);
				int num2 = TraderCampBlueprint.RebuildAll();
				c.AddString($"Saved: {text2} ({num2} camp(s) rebuilt). Send this line to keep it as the default.");
				break;
			}
			if (text == "trader")
			{
				CampBlueprintConfig.TraderSpot traderSpot = CampBlueprintConfig.TraderFor(id);
				string text3 = traderSpot?.Mode;
				bool flag = ((text3 == "inside" || text3 == "front") ? true : false);
				string text4 = (flag ? traderSpot.Mode : (traderSpot?.Base ?? "front"));
				string text5 = "trader   ; " + id + " ; file ; " + F(file.x) + " ; " + F(file.y) + " ; " + F(file.z) + " ; " + F(fileYaw) + " ; base=" + text4;
				int num3 = list.FindIndex((string l) =>
				{
					string[] array = Fields(l);
					return array != null && array.Length > 1 && array[0] == "trader" && array[1] == id;
				});
				if (num3 >= 0)
				{
					list[num3] = text5;
				}
				else
				{
					list.Add(text5);
				}
				File.WriteAllLines(CampBlueprintConfig.FilePath, list);
				c.AddString("Saved: " + text5);
				c.AddString("The trader stands here after re-entering the world (or 'it camps refresh' before they appear). Send this line to keep it as the default.");
				break;
			}
			(Vector3, Vector3) tuple = (from b in BlueprintLibrary.BuildingBounds(placement.Blueprint)
				orderby Vector2.Distance(new Vector2(file.x, file.z), new Vector2(Mathf.Clamp(file.x, b.Min.x, b.Max.x), Mathf.Clamp(file.z, b.Min.z, b.Max.z)))
				select b).FirstOrDefault();
			if (tuple.Item2 == tuple.Item1)
			{
				c.AddString("No building found next to you.");
				break;
			}
			string text6 = "remove=" + F(tuple.Item1.x - 0.5f) + " " + F(tuple.Item1.z - 0.5f) + " " + F(tuple.Item2.x + 0.5f) + " " + F(tuple.Item2.z + 0.5f) + " -1000 1000";
			int num4 = list.FindIndex((string l) =>
			{
				string[] array = Fields(l);
				return array != null && array.Length > 2 && array[0] == "building" && array[1] == id;
			});
			if (num4 < 0)
			{
				c.AddString("No building line for " + id + " in " + CampBlueprintConfig.FilePath + ".");
			}
			else
			{
				list[num4] = list[num4].TrimEnd() + " ; " + text6;
				File.WriteAllLines(CampBlueprintConfig.FilePath, list);
				int num5 = TraderCampBlueprint.RebuildAll();
				c.AddString($"Building left out ({text6}); {num5} camp(s) rebuilt. Send this remove= option to keep it as the default.");
			}
			break;
		}
		default:
			c.AddString("it camp undo | restore | caravan | wagon | dummy | trader | board | drop | edit | add [prefab] | remove | save | cancel   (the buildings: it list camp)");
			break;
		}
		static string F(float v)
		{
			return v.ToString("0.##", CultureInfo.InvariantCulture);
		}
		static string F2(float v)
		{
			return v.ToString("0.##", CultureInfo.InvariantCulture);
		}
		static string F3(float v)
		{
			return v.ToString("0.##", CultureInfo.InvariantCulture);
		}
		static string[] Fields(string line)
		{
			return (from x in line.Split(';')
				select x.Trim()).ToArray();
		}
	}

	private static void ListCamps(Terminal c)
	{
		CampBlueprintConfig.Reload();
		foreach (CampBlueprintConfig.Building building in CampBlueprintConfig.Buildings)
		{
			string text = (CampBlueprintConfig.TryFootprint(building, out var _, out var halfSize) ? $"{halfSize.x * 2f - 3f:0.#} x {halfSize.y * 2f - 3f:0.#} m" : "blueprint file missing");
			CampBlueprintConfig.TraderSpot traderSpot = CampBlueprintConfig.TraderFor(building.TraderId);
			CampBlueprintConfig.BoardSpot boardSpot = CampBlueprintConfig.BoardFor(building.TraderId);
			c.AddString($"  {building.TraderId}: {building.Blueprint} ({text}) at x={building.Offset.x:0.#}, z={building.Offset.y:0.#}, rot={building.RotationY:0}, margin={building.LevelMargin:0.#} m" + ((traderSpot != null) ? string.Format("; trader at x={0:0.#}, z={1:0.#}, y={2}", traderSpot.Offset.x, traderSpot.Offset.y, traderSpot.Height.HasValue ? traderSpot.Height.Value.ToString("0.##") : "auto") : string.Empty) + ((boardSpot != null) ? $"; board at x={boardSpot.Offset.x:0.#}, z={boardSpot.Offset.y:0.#}" : string.Empty));
		}
		c.AddString($"{CampBlueprintConfig.Buildings.Count} building(s) in {CampBlueprintConfig.FilePath}. 'it camps refresh' rebuilds them.");
		c.AddString("Editor: it camp edit | add [prefab] | remove | undo | save | cancel. Edits apply to this trader in all worlds using this config.");
	}
}
