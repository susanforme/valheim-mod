using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaCommands
{
	internal const string Help = "sea where                      - the islands of this world: where they are, how far, which are built\nsea tp <corsair1|corsair2|corsair3|wild1|wild2|wild3|stronghold_meadows|stronghold_mountains|belmont|fort_torment> - you, 55 m off the island's dock, a few metres over the water: have a ship ready (spawn Karve)\nsea pirates [karve|longship|drakkar] [ram|board|patrol] [tier 1-7] - a pirate ship at once, 190 m ahead of the ship you stand on (or the nearest one within 60 m)\nsea pirate status              - what every pirate ship is doing\nsea pirate clear               - every pirate ship and its crew gone\nsea pirate diag [on|off]       - the diagnostics run by themselves while a pirate ship exists (log 'diag' lines: a snapshot 3 s after it appears, a summary every second, the last three seconds of a man who falls into the water); no word = one more snapshot now; off = pause, on = resume\nsea cargo on|off               - you count as carrying cargo whatever you carry (on a ship you then draw water events as you enter squares of the ocean: 7.5% each, once a day of the game)\nsea corsair <1-7> <raider|archer|captain|axeman|brute|mage|boss> [kind] - one corsair 6 m ahead of you (tiers 1-2 leather and bronze, 3 Swamp/iron, 4 mountains, 5 plains, 6 Mistlands; the bear set for tiers 1-2 axeman/brute; mage at tier 6); [kind] = root, fenris, lox, vilebone, frost (see 'sea corsair list')\nsea corsair list               - every corsair that is made: tier, role, kind and the weapons he is born with\nsea island here <corsair1..3|wild1..3|stronghold_meadows|stronghold_mountains> - an island of that kind 60 m ahead of you, on the water (for looking; the world's own islands are at 'sea where')\nsea restock                    - the nearest island is filled again at once (its creatures and chests)\nsea ground [terrain|plain]     - how the grounds of the islands are drawn: no word = a report of the nearest; terrain = the game's terrain material; plain = a plain green one (if the terrain one does not show)\nsea guards                     - the nearest island: how many of its creatures live, whether its chest is made and emptied, whether its end has begun\nsea finale                     - the nearest island shakes at once and sinks after 60 s, as if its chest had just been emptied (a test; it cannot be undone)\nsea save                       - writes every piece standing on the nearest island (what it was made of and what was built on it) into the island's file; the island is made from that file when it is next made afresh\nsea island here <leviathan|belmont> [blackforest|swamp|mountains|plains] - postaw wyspe z zamkiem Leviathan lub Belmont\nsea island here execution <blackforest|swamp|plains> - wyspa z The Execution\nsea island here <mistvale|shadowkeep> - postaw Mistvale Keep lub The Shadow Keep na Mistlands\nsea remove <metres>            - TestDung: every island of ours that near goes from the world for good, with all on it (players' buildings and graves too; players and ships stay); host only\nsea level                      - what lies under and over you on the nearest island (heights of the ground, the water, every renderer that covers the place) into the console and the log\nsea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7] - that water event now, 200 m ahead of you (a storm: its nearer edge); what you leave out is drawn; no cargo, day or chance; a shoal is calm only\nsea events                     - the water events that run: what, where, how long\nsea shoal here                 - the same as 'sea event calm shoal'\nsea status                     - settings and counts";

	private static readonly string[] IslandVerbs = new string[11]
	{
		"where", "tp", "island", "restock", "ground", "edit", "save", "level", "guards", "finale",
		"remove"
	};

	private static string HostHelp()
	{
		List<string> list = new List<string>("sea where                      - the islands of this world: where they are, how far, which are built\nsea tp <corsair1|corsair2|corsair3|wild1|wild2|wild3|stronghold_meadows|stronghold_mountains|belmont|fort_torment> - you, 55 m off the island's dock, a few metres over the water: have a ship ready (spawn Karve)\nsea pirates [karve|longship|drakkar] [ram|board|patrol] [tier 1-7] - a pirate ship at once, 190 m ahead of the ship you stand on (or the nearest one within 60 m)\nsea pirate status              - what every pirate ship is doing\nsea pirate clear               - every pirate ship and its crew gone\nsea pirate diag [on|off]       - the diagnostics run by themselves while a pirate ship exists (log 'diag' lines: a snapshot 3 s after it appears, a summary every second, the last three seconds of a man who falls into the water); no word = one more snapshot now; off = pause, on = resume\nsea cargo on|off               - you count as carrying cargo whatever you carry (on a ship you then draw water events as you enter squares of the ocean: 7.5% each, once a day of the game)\nsea corsair <1-7> <raider|archer|captain|axeman|brute|mage|boss> [kind] - one corsair 6 m ahead of you (tiers 1-2 leather and bronze, 3 Swamp/iron, 4 mountains, 5 plains, 6 Mistlands; the bear set for tiers 1-2 axeman/brute; mage at tier 6); [kind] = root, fenris, lox, vilebone, frost (see 'sea corsair list')\nsea corsair list               - every corsair that is made: tier, role, kind and the weapons he is born with\nsea island here <corsair1..3|wild1..3|stronghold_meadows|stronghold_mountains> - an island of that kind 60 m ahead of you, on the water (for looking; the world's own islands are at 'sea where')\nsea restock                    - the nearest island is filled again at once (its creatures and chests)\nsea ground [terrain|plain]     - how the grounds of the islands are drawn: no word = a report of the nearest; terrain = the game's terrain material; plain = a plain green one (if the terrain one does not show)\nsea guards                     - the nearest island: how many of its creatures live, whether its chest is made and emptied, whether its end has begun\nsea finale                     - the nearest island shakes at once and sinks after 60 s, as if its chest had just been emptied (a test; it cannot be undone)\nsea save                       - writes every piece standing on the nearest island (what it was made of and what was built on it) into the island's file; the island is made from that file when it is next made afresh\nsea island here <leviathan|belmont> [blackforest|swamp|mountains|plains] - postaw wyspe z zamkiem Leviathan lub Belmont\nsea island here execution <blackforest|swamp|plains> - wyspa z The Execution\nsea island here <mistvale|shadowkeep> - postaw Mistvale Keep lub The Shadow Keep na Mistlands\nsea remove <metres>            - TestDung: every island of ours that near goes from the world for good, with all on it (players' buildings and graves too; players and ships stay); host only\nsea level                      - what lies under and over you on the nearest island (heights of the ground, the water, every renderer that covers the place) into the console and the log\nsea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7] - that water event now, 200 m ahead of you (a storm: its nearer edge); what you leave out is drawn; no cargo, day or chance; a shoal is calm only\nsea events                     - the water events that run: what, where, how long\nsea shoal here                 - the same as 'sea event calm shoal'\nsea status                     - settings and counts".Split('\n'));
		if (!Host.SeaIslands)
		{
			list.RemoveAll((string line) =>
			{
				string[] array = line.Split(' ');
				return array.Length > 1 && Array.IndexOf(IslandVerbs, array[1]) >= 0;
			});
		}
		list.Add("sea rowan                      - the fisherman Rowan on his anchored raft, on the water in front of you");
		return string.Join("\n", list.ConvertAll<string>(Host.SeaLine).ToArray());
	}

	private static void Say(SeaArgs args, string text)
	{
		if (args.Context != null)
		{
			args.Context.AddString(text);
		}
		Host.Log.LogInfo("IT sea: " + text);
	}

	internal static void Run(SeaArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		string text = ((args.Length > 2) ? args[2].ToLowerInvariant() : "help");
		if (text == "help")
		{
			Say(args, HostHelp());
			return;
		}
		if (localPlayer == null || ZNetScene.instance == null)
		{
			Say(args, "Enter a world first.");
			return;
		}
		try
		{
			if (!Host.SeaIslands && Array.IndexOf(IslandVerbs, text) >= 0)
			{
				Say(args, "This mod has no islands of the sea.");
				return;
			}
			switch (text)
			{
			case "rowan":
				Say(args, RowanFisher.Spawn(localPlayer));
				break;
			case "where":
				Say(args, Where(localPlayer.transform.position));
				break;
			case "tp":
				Teleport(args, localPlayer);
				break;
			case "pirates":
				Pirates(args, localPlayer);
				break;
			case "pirate":
				if (args.Length > 3 && args[3].ToLowerInvariant() == "clear")
				{
					Say(args, ClearPirates());
				}
				else if (args.Length > 3 && args[3].ToLowerInvariant() == "diag")
				{
					Say(args, SeaDiag.Switch((args.Length > 4) ? args[4].ToLowerInvariant() : ""));
				}
				else
				{
					Say(args, PirateStatus());
				}
				break;
			case "cargo":
				SeaHost.PretendCargo = args.Length <= 3 || !(args[3].ToLowerInvariant() == "off");
				Say(args, "cargo: " + (SeaHost.PretendCargo ? "you count as carrying some" : "only real cargo counts") + ".");
				break;
			case "corsair":
				Corsair(args, localPlayer);
				break;
			case "island":
				Island(args, localPlayer);
				break;
			case "restock":
				Restock(args, localPlayer);
				break;
			case "ground":
				Say(args, Land.Report((args.Length > 3) ? args[3].ToLowerInvariant() : "", localPlayer.transform.position));
				break;
			case "event":
				Event(args, localPlayer, 3);
				break;
			case "events":
				Say(args, (SeaEventClient.Instance != null) ? SeaEventClient.Instance.Report_(localPlayer.transform.position) : "no event client.");
				break;
			case "shoal":
				Event(args, localPlayer, -1);
				break;
			case "edit":
				IslandProtect.Editing = ((args.Length > 3) ? args[3].ToLowerInvariant() : "on") != "off";
				Say(args, IslandProtect.Editing ? "island editing is ON: the no-build zone is off, build, move and break anything on the island; then 'sea save' (written to the config folder)." : "island editing is OFF: the no-build zone is back.");
				break;
			case "save":
			{
				SeaIsland seaIsland3 = SeaFinale.IslandAt(localPlayer.transform.position);
				Say(args, (seaIsland3 == null) ? "No island is loaded within 160 m of you." : SeaPieces.Save(seaIsland3, IslandPlans.Radius(seaIsland3.Kind)));
				break;
			}
			case "level":
			{
				SeaIsland seaIsland2 = SeaFinale.IslandAt(localPlayer.transform.position);
				Say(args, (seaIsland2 == null) ? "No island is loaded within 160 m of you." : IslandProbe.Dump(seaIsland2, localPlayer.transform.position));
				break;
			}
			case "guards":
			case "finale":
			{
				SeaIsland seaIsland = SeaFinale.IslandAt(localPlayer.transform.position);
				if (seaIsland == null)
				{
					Say(args, "No island is loaded within 160 m of you.");
				}
				else if (text == "finale")
				{
					Say(args, seaIsland.BeginNow() ? (seaIsland.Kind + ": the island begins to shake; it sinks in a minute.") : "The island has no record yet.");
				}
				else
				{
					Say(args, seaIsland.Describe());
				}
				break;
			}
			case "status":
				Say(args, Status());
				break;
			default:
				Say(args, HostHelp());
				break;
			}
		}
		catch (Exception ex)
		{
			Say(args, "sea " + text + " failed: " + ex.Message);
			Host.Log.LogError(ex);
		}
	}

	private static string Where(Vector3 from)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (SeaSite island in SeaWorld.Islands)
		{
			stringBuilder.Append(island.Kind).Append(": ");
			if (!island.Found)
			{
				stringBuilder.Append("no place found\n");
				continue;
			}
			stringBuilder.Append(island.Pos.x.ToString("0")).Append(", ").Append(island.Pos.z.ToString("0"))
				.Append("  ")
				.Append(SeaWorld.Distance2D(from, island.Pos).ToString("0"))
				.Append(" m");
			bool flag = false;
			foreach (SeaIsland item in SeaIsland.All)
			{
				if (item != null && item.Kind == island.Kind)
				{
					flag = true;
				}
			}
			stringBuilder.Append(flag ? "  (loaded)" : "").Append("\n");
		}
		return stringBuilder.ToString().TrimEnd();
	}

	private static void Teleport(SeaArgs args, Player player)
	{
		if (args.Length < 4)
		{
			Say(args, "sea tp <corsair1..3|wild1..3|stronghold_meadows|stronghold_mountains|belmont|fort_torment>");
			return;
		}
		string kind = args[3].ToLowerInvariant();
		float num = 0f;
		SeaSite seaSite = SeaWorld.IslandByKind(kind);
		if (seaSite == null || !seaSite.Found)
		{
			Say(args, "no such island.");
			return;
		}
		Vector3 vector = Quaternion.Euler(0f, seaSite.Yaw, 0f) * Vector3.forward;
		float num2;
		if (seaSite.Kind == "stronghold_meadows")
		{
			num2 = 100f;
		}
		else if (seaSite.Kind == "belmont")
		{
			num2 = 110f;
		}
		else
		{
			num2 = ((seaSite.Kind == "fort_torment") ? 230f : 55f);
		}
		Vector3 pos = seaSite.Pos + vector * num2;
		pos.y = SeaWater.Level + 3f;
		num = seaSite.Yaw + 180f;
		Say(args, "to " + pos.ToString("0") + (player.TeleportTo(pos, Quaternion.Euler(0f, num, 0f), distantTeleport: true) ? "" : " (the game refused the teleport just now)"));
	}

	private static void Event(SeaArgs args, Player player, int first)
	{
		bool flag = false;
		SeaKind seaKind = SeaKind.Shoal;
		int data = -1;
		int data2 = -1;
		int data3 = -1;
		int data4 = -1;
		int data5 = -1;
		int data6 = -1;
		int data7 = -1;
		if (first >= 0)
		{
			if (args.Length < first + 2)
			{
				Say(args, "sea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7]");
				return;
			}
			string text = args[first].ToLowerInvariant();
			string text2 = args[first + 1].ToLowerInvariant();
			if (text != "storm" && text != "calm")
			{
				Say(args, "sea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7]");
				return;
			}
			flag = text == "storm";
			switch (text2)
			{
			case "monsters":
				seaKind = SeaKind.Monsters;
				break;
			case "wrecks":
				seaKind = SeaKind.Wrecks;
				break;
			case "pirates":
				seaKind = SeaKind.Pirates;
				break;
			default:
				if (text2 != "shoal")
				{
					Say(args, "sea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7]");
					return;
				}
				break;
			}
			if (flag && seaKind == SeaKind.Shoal)
			{
				Say(args, "a shoal is never in a storm.");
				return;
			}
			for (int i = first + 2; i < args.Length; i++)
			{
				string text3 = args[i].ToLowerInvariant();
				int num = Array.IndexOf(SeaRules.PirateSetNames, text3);
				if (num >= 0)
				{
					data = num;
					continue;
				}
				switch (text3)
				{
				case "discharge":
				case "discharges":
					data2 = 1;
					continue;
				case "normal":
					data2 = 0;
					continue;
				case "fog":
					data3 = 1;
					continue;
				case "nofog":
					data3 = 0;
					continue;
				case "drowned":
					data4 = 1;
					continue;
				case "nodrowned":
					data4 = 0;
					continue;
				case "fader":
					data5 = 1;
					data4 = 1;
					continue;
				case "nofader":
					data5 = 0;
					continue;
				case "rowan":
					data6 = 1;
					continue;
				case "wreck":
					data6 = 0;
					continue;
				}
				if (int.TryParse(text3, out var result))
				{
					data7 = Mathf.Clamp(result, 1, 7);
					continue;
				}
				Say(args, "not a word of the command: " + text3 + ". sea event <storm|calm> <monsters|wrecks|pirates|shoal> [ram|board|patrol|ram+patrol|board+patrol] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader] [rowan|wreck] [tier 1-7]");
				return;
			}
		}
		Ship localShip = Ship.GetLocalShip();
		Vector3 v = ((localShip != null) ? localShip.transform.position : player.transform.position);
		Vector3 v2 = SeaWater.Flat((localShip != null) ? localShip.transform.forward : player.transform.forward);
		ZPackage zPackage = new ZPackage();
		zPackage.Write(v);
		zPackage.Write(v2);
		zPackage.Write(flag);
		zPackage.Write((int)seaKind);
		zPackage.Write(data);
		zPackage.Write(data2);
		zPackage.Write(data3);
		zPackage.Write(data4);
		zPackage.Write(data5);
		zPackage.Write(data6);
		zPackage.Write(data7);
		SeaEventNet.Force(zPackage);
		Say(args, "asked the server for a " + (flag ? "storm" : "calm") + " event (" + seaKind.ToString().ToLowerInvariant() + ") ahead of you; '" + Host.SeaLine("sea events") + "' shows what runs (none: no deep open water there, see the server's log).");
	}

	private static void Pirates(SeaArgs args, Player player)
	{
		Ship ship = Ship.GetLocalShip();
		if (ship == null)
		{
			float num = 3600f;
			foreach (IMonoUpdater instance in Ship.Instances)
			{
				Ship ship2 = instance as Ship;
				if (!(ship2 == null) && !PirateShip.Is(ship2))
				{
					float sqrMagnitude = (ship2.transform.position - player.transform.position).sqrMagnitude;
					if (sqrMagnitude < num)
					{
						num = sqrMagnitude;
						ship = ship2;
					}
				}
			}
		}
		if (ship == null)
		{
			Say(args, "Stand on a ship (or within 60 m of one) first: spawn Karve.");
			return;
		}
		string forcedHull = null;
		int? num2 = null;
		int tier = PirateSpawner.TierNow();
		for (int i = 3; i < args.Length; i++)
		{
			string text = args[i].ToLowerInvariant();
			switch (text)
			{
			case "drakkar":
			case "vikingship_ashlands":
				forcedHull = "drakkar";
				tier = 7;
				continue;
			case "karve":
			case "longship":
			case "vikingship":
				forcedHull = text;
				continue;
			case "ram":
				num2 = 0;
				continue;
			case "board":
				num2 = 1;
				continue;
			case "patrol":
				num2 = 2;
				continue;
			}
			if (int.TryParse(text, out var result))
			{
				tier = Mathf.Clamp(result, 1, 7);
			}
		}
		bool flag = PirateSpawner.Spawn(ship, tier, num2 ?? ((UnityEngine.Random.value > 0.5f) ? 1 : 0), 190f, forcedHull, out var why);
		Say(args, flag ? ("A pirate ship of tier " + tier + " comes for the " + Utils.GetPrefabName(ship.gameObject) + ".") : ("No pirates: " + why + "."));
	}

	private static string PirateStatus()
	{
		if (PirateShip.All.Count == 0)
		{
			return "No pirate ship.";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (PirateShip item in PirateShip.All)
		{
			if (item != null)
			{
				stringBuilder.Append(item.Status()).Append(item.Owner ? "" : " (not yours)").Append("\n");
			}
		}
		return stringBuilder.ToString().TrimEnd();
	}

	private static string ClearPirates()
	{
		int num = 0;
		foreach (PirateShip item in new List<PirateShip>(PirateShip.All))
		{
			if (item == null)
			{
				continue;
			}
			ZNetView component = item.GetComponent<ZNetView>();
			ZDO zDO = ((component != null) ? component.GetZDO() : null);
			if (zDO != null)
			{
				for (int i = 0; i < 5; i++)
				{
					ZDOID zDOID = zDO.GetZDOID(SeaNames.Key("crew" + i));
					if (!zDOID.IsNone())
					{
						GameObject gameObject = ZNetScene.instance.FindInstance(zDOID);
						if (gameObject != null)
						{
							ZNetScene.instance.Destroy(gameObject);
						}
					}
				}
			}
			ZNetScene.instance.Destroy(item.gameObject);
			num++;
		}
		return num + " pirate ship(s) removed.";
	}

	private static void Corsair(SeaArgs args, Player player)
	{
		if (args.Length > 3 && args[3].ToLowerInvariant() == "list")
		{
			Say(args, SeaCorsairs.Listing());
			return;
		}
		int result = 1;
		CorsairRole role = CorsairRole.Raider;
		if (args.Length > 3)
		{
			int.TryParse(args[3], out result);
		}
		if (args.Length > 4)
		{
			string text = args[4].ToLowerInvariant();
			if (text.StartsWith("bo"))
			{
				Say(args, "The bosses are not spawned by this command any more: see them in the gallery (testdung lab pirates 2-7).");
				return;
			}
			role = (text.StartsWith("ax") ? CorsairRole.Axeman : (text.StartsWith("a") ? CorsairRole.Archer : (text.StartsWith("c") ? CorsairRole.Captain : (text.StartsWith("b") ? CorsairRole.Brute : (text.StartsWith("m") ? CorsairRole.Mage : CorsairRole.Raider)))));
		}
		string text2 = ((args.Length > 5) ? SeaCorsairs.IdWithVariant(result, role, args[5]) : SeaCorsairs.IdOf(result, role));
		if (text2 == null)
		{
			Say(args, "no such kind of " + role.ToString() + " in tier " + result + " (see 'sea corsair list').");
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(text2);
		if (prefab == null)
		{
			Say(args, text2 + " is not made (see the log: 'sea:' lines at the start of the world).");
			return;
		}
		Vector3 vector = player.transform.position + player.transform.forward * 6f + Vector3.up * 0.5f;
		if (Physics.Raycast(vector + Vector3.up * 10f, Vector3.down, out var hitInfo, 30f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			vector.y = hitInfo.point.y + 0.2f;
		}
		UnityEngine.Object.Instantiate(prefab, vector, Quaternion.LookRotation(-player.transform.forward, Vector3.up));
		Say(args, text2 + " 6 m ahead.");
	}

	private static void Island(SeaArgs args, Player player)
	{
		if (args.Length < 5 || args[3].ToLowerInvariant() != "here")
		{
			Say(args, "sea island here <kind>");
			return;
		}
		string text = args[4].ToLowerInvariant();
		if (Array.IndexOf(SeaWorld.IslandKinds, text) < 0)
		{
			Say(args, "kinds: " + string.Join(", ", SeaWorld.IslandKinds));
			return;
		}
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 position = player.transform.position + vector * 60f;
		position.y = SeaWater.Level;
		int stableHashCode = SeaNames.Island.GetStableHashCode();
		GameObject prefab = ZNetScene.instance.GetPrefab(SeaNames.Island);
		if (prefab == null)
		{
			Say(args, "the island prefab is not made.");
			return;
		}
		ZDO zDO = ZDOMan.instance.CreateNewZDO(position, stableHashCode);
		zDO.Persistent = true;
		ZNetView component = prefab.GetComponent<ZNetView>();
		if (component != null)
		{
			zDO.Type = component.m_type;
			zDO.Distant = component.m_distant;
		}
		zDO.SetPrefab(stableHashCode);
		zDO.SetRotation(Quaternion.LookRotation(-vector, Vector3.up));
		zDO.Set(SeaNames.Key("site"), 100 + UnityEngine.Random.Range(0, 100000));
		zDO.Set(SeaNames.Key("kind"), text);
		Say(args, text + " made at " + position.ToString("0") + " (the water, 60 m ahead; its dock faces you). 'testdung sea restock' fills it; there is no command to take it away: it is a world object like the others (use the game's own 'removeobject' or a new world).");
	}

	private static void Restock(SeaArgs args, Player player)
	{
		SeaIsland seaIsland = null;
		float num = float.MaxValue;
		foreach (SeaIsland item in SeaIsland.All)
		{
			if (!(item == null))
			{
				float sqrMagnitude = (item.transform.position - player.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					seaIsland = item;
				}
			}
		}
		if (seaIsland == null)
		{
			Say(args, "No island is loaded near you.");
			return;
		}
		ZNetView component = seaIsland.GetComponent<ZNetView>();
		if (component == null || !component.IsValid())
		{
			Say(args, "The island has no network object.");
			return;
		}
		if (!component.IsOwner())
		{
			component.ClaimOwnership();
		}
		component.GetZDO().Set(SeaNames.Key("stocked"), 0);
		Say(args, seaIsland.Kind + " " + Mathf.Sqrt(num).ToString("0") + " m away: filled again within a few seconds.");
	}

	private static string Status()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("pirates ").Append(SeaSettings.Pirates ? "on" : "off").Append(", cargo test ")
			.Append(SeaHost.PretendCargo ? "ON" : "off")
			.Append("\n");
		stringBuilder.Append("islands ").Append(SeaSettings.Islands ? "on" : "off").Append(", loaded ")
			.Append(SeaIsland.All.Count)
			.Append("; storms ")
			.Append(SeaSettings.Storms ? "on" : "off")
			.Append(" (")
			.Append(SeaSettings.StormDamagePercent.ToString(CultureInfo.InvariantCulture))
			.Append("%/s of the hull)\n");
		stringBuilder.Append("pirate ships ").Append(PirateShip.All.Count).Append(", corsairs made ")
			.Append(SeaCorsairs.Prefabs.Count)
			.Append("/")
			.Append(SeaCorsairs.Defs.Count)
			.Append(".");
		return stringBuilder.ToString();
	}
}
