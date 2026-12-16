using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaLab
{
	internal const string Help = "lab help                         - this list\nlab tier <0-7|auto>              - SIMULATE the progress (0 = the sea is shut, 2 = Eikthyr, 3 = Elder, 4 = Bonemass, 5 = Moder, 6 = Yagluth, 7 = the Queen) (pirates, storms, shoals, crates read it); auto = the real ones. Shown in 'lab status'.\nlab sea                          - you to open water 300-4000 m away with a Karve under you (ready for any ship scenario)\nlab boat                         - a Karve 6 m ahead of you (on the water)\nlab pirates [tier]               - GALLERY: every corsair of the tier in a row, frozen, each with a label (role, kind, weapons); no tier = the simulated/real one\nlab ships                        - GALLERY: the hulls (Karve, Longship) side by side on the water, 30 m ahead\nlab wrecks                       - GALLERY: every wreck id you named, side by side afloat 30 m ahead; reports which ids the game does not have\nlab bp                          - the THREE islands of the blueprints (stronghold, Belmont, Fort): where they are in this world, their biome, the tier they need, whether they are up\nlab bp tp <1|2|3>               - you to the stronghold (1), the Belmont (2) or the Fort (3), at the sea beside it (a Karve under you); a tier too low for it is raised to 6 first\nlab islands [kind|all]           - GALLERY: the islands, side by side 260 m apart, ahead of you (not saved; 'lab clear' takes them away)\nlab run storm monsters|pirates|wrecks  - a storm event with that content, ahead of your ship\nlab run ship ram|board|patrol [karve|longship|drakkar] [distance] - a pirate ship for your ship (default 150 m)\nlab run board                    - a pirate ship 55 m off, broadside (boarding test)\nlab run island <kind>            - one island ahead of you\nlab run crowd [n]                - ARENA: n (default 6) random corsairs of the tier come for you; you are in god mode until 'lab clear'\nlab seed <n|off>                 - fix the random seed before every 'lab run' (same scenario again and again)\nlab again                        - the last 'lab run/pirates/ships/islands' once more (clears first)\nlab clear                        - takes away everything the lab made, the pirate ships, and ends god mode\nlab hud                          - on/off: tier, corsairs, pirate ships, storm on the screen\nlab selftest                     - one of every corsair + a pirate ship (if you stand on a ship) for 25 s, then a report: alive, armed, engaged, errors\nlab status                       - the state of the lab";

	private static readonly List<GameObject> made = new List<GameObject>();

	private static readonly List<ZDOID> madeIslands = new List<ZDOID>();

	private static string[] last;

	private static int? seed;

	private static bool god;

	private static LabRunner runner;

	private static readonly string[] BlueprintKinds = new string[3] { "stronghold_mountains", "belmont", "fort_torment" };

	internal static LabRunner Runner
	{
		get
		{
			if (runner == null)
			{
				GameObject gameObject = new GameObject("TD_SeaLab");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				runner = gameObject.AddComponent<LabRunner>();
			}
			return runner;
		}
	}

	private static void Say(Terminal.ConsoleEventArgs args, string text)
	{
		if (args != null && args.Context != null)
		{
			args.Context.AddString(text);
		}
		Host.Log.LogInfo("IT dung lab: " + text);
	}

	internal static void Run(Terminal.ConsoleEventArgs args)
	{
		List<string> list = new List<string>();
		for (int i = 2; i < args.Length; i++)
		{
			list.Add(args[i].ToLowerInvariant());
		}
		Exec(args, list.ToArray(), remember: true);
	}

	private static void Exec(Terminal.ConsoleEventArgs args, string[] t, bool remember)
	{
		Player localPlayer = Player.m_localPlayer;
		string text = ((t.Length != 0) ? t[0] : "help");
		if (text == "help")
		{
			Say(args, "lab help                         - this list\nlab tier <0-7|auto>              - SIMULATE the progress (0 = the sea is shut, 2 = Eikthyr, 3 = Elder, 4 = Bonemass, 5 = Moder, 6 = Yagluth, 7 = the Queen) (pirates, storms, shoals, crates read it); auto = the real ones. Shown in 'lab status'.\nlab sea                          - you to open water 300-4000 m away with a Karve under you (ready for any ship scenario)\nlab boat                         - a Karve 6 m ahead of you (on the water)\nlab pirates [tier]               - GALLERY: every corsair of the tier in a row, frozen, each with a label (role, kind, weapons); no tier = the simulated/real one\nlab ships                        - GALLERY: the hulls (Karve, Longship) side by side on the water, 30 m ahead\nlab wrecks                       - GALLERY: every wreck id you named, side by side afloat 30 m ahead; reports which ids the game does not have\nlab bp                          - the THREE islands of the blueprints (stronghold, Belmont, Fort): where they are in this world, their biome, the tier they need, whether they are up\nlab bp tp <1|2|3>               - you to the stronghold (1), the Belmont (2) or the Fort (3), at the sea beside it (a Karve under you); a tier too low for it is raised to 6 first\nlab islands [kind|all]           - GALLERY: the islands, side by side 260 m apart, ahead of you (not saved; 'lab clear' takes them away)\nlab run storm monsters|pirates|wrecks  - a storm event with that content, ahead of your ship\nlab run ship ram|board|patrol [karve|longship|drakkar] [distance] - a pirate ship for your ship (default 150 m)\nlab run board                    - a pirate ship 55 m off, broadside (boarding test)\nlab run island <kind>            - one island ahead of you\nlab run crowd [n]                - ARENA: n (default 6) random corsairs of the tier come for you; you are in god mode until 'lab clear'\nlab seed <n|off>                 - fix the random seed before every 'lab run' (same scenario again and again)\nlab again                        - the last 'lab run/pirates/ships/islands' once more (clears first)\nlab clear                        - takes away everything the lab made, the pirate ships, and ends god mode\nlab hud                          - on/off: tier, corsairs, pirate ships, storm on the screen\nlab selftest                     - one of every corsair + a pirate ship (if you stand on a ship) for 25 s, then a report: alive, armed, engaged, errors\nlab status                       - the state of the lab");
			return;
		}
		if (localPlayer == null || ZNetScene.instance == null)
		{
			Say(args, "Enter a world first.");
			return;
		}
		try
		{
			switch (text)
			{
			case "tier":
				Say(args, Tier(t));
				break;
			case "sea":
				Runner.StartCoroutine(GoToSea(args));
				break;
			case "boat":
				Say(args, (Boat(localPlayer) != null) ? "A Karve 6 m ahead." : "No water ahead of you.");
				break;
			case "pirates":
				if (remember)
				{
					last = t;
				}
				Clear(null);
				Say(args, GalleryPirates(localPlayer, (t.Length > 1) ? Parse(t[1], SeaProgress.Tier()) : SeaProgress.Tier()));
				break;
			case "ships":
				if (remember)
				{
					last = t;
				}
				Clear(null);
				Say(args, GalleryShips(localPlayer));
				break;
			case "bp":
				Say(args, Blueprints(localPlayer, t));
				break;
			case "wrecks":
				if (remember)
				{
					last = t;
				}
				Clear(null);
				Say(args, GalleryWrecks(localPlayer));
				break;
			case "islands":
				if (remember)
				{
					last = t;
				}
				Clear(null);
				Say(args, GalleryIslands(localPlayer, (t.Length > 1) ? t[1] : "all"));
				break;
			case "run":
				if (remember)
				{
					last = t;
				}
				Say(args, RunScenario(localPlayer, t));
				break;
			case "seed":
			{
				if (t.Length > 1 && int.TryParse(t[1], out var result))
				{
					seed = result;
					Say(args, "seed " + result + " before every run.");
				}
				else
				{
					seed = null;
					Say(args, "seed off.");
				}
				break;
			}
			case "again":
				if (last == null)
				{
					Say(args, "nothing to repeat yet.");
					break;
				}
				Clear(null);
				Exec(args, last, remember: false);
				break;
			case "clear":
				Say(args, Clear(localPlayer));
				break;
			case "hud":
				Say(args, LabHud.Toggle() ? "HUD on." : "HUD off.");
				break;
			case "selftest":
				Runner.StartCoroutine(SelfTest(args));
				break;
			case "status":
				Say(args, Status());
				break;
			default:
				Say(args, "lab help                         - this list\nlab tier <0-7|auto>              - SIMULATE the progress (0 = the sea is shut, 2 = Eikthyr, 3 = Elder, 4 = Bonemass, 5 = Moder, 6 = Yagluth, 7 = the Queen) (pirates, storms, shoals, crates read it); auto = the real ones. Shown in 'lab status'.\nlab sea                          - you to open water 300-4000 m away with a Karve under you (ready for any ship scenario)\nlab boat                         - a Karve 6 m ahead of you (on the water)\nlab pirates [tier]               - GALLERY: every corsair of the tier in a row, frozen, each with a label (role, kind, weapons); no tier = the simulated/real one\nlab ships                        - GALLERY: the hulls (Karve, Longship) side by side on the water, 30 m ahead\nlab wrecks                       - GALLERY: every wreck id you named, side by side afloat 30 m ahead; reports which ids the game does not have\nlab bp                          - the THREE islands of the blueprints (stronghold, Belmont, Fort): where they are in this world, their biome, the tier they need, whether they are up\nlab bp tp <1|2|3>               - you to the stronghold (1), the Belmont (2) or the Fort (3), at the sea beside it (a Karve under you); a tier too low for it is raised to 6 first\nlab islands [kind|all]           - GALLERY: the islands, side by side 260 m apart, ahead of you (not saved; 'lab clear' takes them away)\nlab run storm monsters|pirates|wrecks  - a storm event with that content, ahead of your ship\nlab run ship ram|board|patrol [karve|longship|drakkar] [distance] - a pirate ship for your ship (default 150 m)\nlab run board                    - a pirate ship 55 m off, broadside (boarding test)\nlab run island <kind>            - one island ahead of you\nlab run crowd [n]                - ARENA: n (default 6) random corsairs of the tier come for you; you are in god mode until 'lab clear'\nlab seed <n|off>                 - fix the random seed before every 'lab run' (same scenario again and again)\nlab again                        - the last 'lab run/pirates/ships/islands' once more (clears first)\nlab clear                        - takes away everything the lab made, the pirate ships, and ends god mode\nlab hud                          - on/off: tier, corsairs, pirate ships, storm on the screen\nlab selftest                     - one of every corsair + a pirate ship (if you stand on a ship) for 25 s, then a report: alive, armed, engaged, errors\nlab status                       - the state of the lab");
				break;
			}
		}
		catch (Exception ex)
		{
			Say(args, "lab " + text + " failed: " + ex.Message);
			Host.Log.LogError(ex);
		}
	}

	private static int Parse(string s, int fallback)
	{
		if (!int.TryParse(s, out var result))
		{
			return fallback;
		}
		return Mathf.Clamp(result, 1, 7);
	}

	private static string Tier(string[] t)
	{
		if (t.Length < 2)
		{
			return "lab tier <0-7|auto>: now " + SeaProgress.Describe() + ".";
		}
		if (t[1] == "auto")
		{
			SeaProgress.Sim = null;
			return "Progress: " + SeaProgress.Describe() + ".";
		}
		if (!int.TryParse(t[1], out var result))
		{
			return "lab tier <0-7|auto>";
		}
		SeaProgress.Sim = Mathf.Clamp(result, 0, 7);
		return "Progress: " + SeaProgress.Describe() + ". Pirates, storms, crates and shoals use it from now on (shoals: the open species change when they are next drawn).";
	}

	private static string Status()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("progress: ").Append(SeaProgress.Describe()).Append("\n");
		stringBuilder.Append("seed: ").Append(seed.HasValue ? seed.Value.ToString() : "off").Append(", god mode ")
			.Append(god ? "ON" : "off")
			.Append(", HUD ")
			.Append(LabHud.On ? "on" : "off")
			.Append("\n");
		stringBuilder.Append("lab objects: ").Append(Enumerable.Count(made, (GameObject g) => g != null)).Append(" things, ")
			.Append(madeIslands.Count)
			.Append(" islands; pirate ships ")
			.Append(PirateShip.All.Count)
			.Append(", corsairs ")
			.Append(SeaCorsair.All.Count)
			.Append("\n");
		stringBuilder.Append("last: ").Append((last == null) ? "-" : string.Join(" ", last));
		return stringBuilder.ToString();
	}

	private static Vector3 OnGround(Vector3 at)
	{
		if (Physics.Raycast(at + Vector3.up * 20f, Vector3.down, out var hitInfo, 60f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			at.y = hitInfo.point.y + 0.2f;
		}
		return at;
	}

	private static GameObject Spawn(string prefab, Vector3 at, Quaternion rot)
	{
		GameObject prefab2 = ZNetScene.instance.GetPrefab(prefab);
		if (prefab2 == null)
		{
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab2, at, rot);
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component != null && component.GetZDO() != null)
		{
			component.GetZDO().Persistent = false;
		}
		made.Add(gameObject);
		return gameObject;
	}

	private static GameObject Boat(Player player)
	{
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 at = player.transform.position + vector * 6f;
		at.y = SeaWater.Level + 0.4f;
		return Spawn("Karve", at, Quaternion.LookRotation(vector, Vector3.up));
	}

	private static Ship NearShip(Player player)
	{
		Ship ship = Ship.GetLocalShip();
		if (ship != null)
		{
			return ship;
		}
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
		return ship;
	}

	private static string GalleryPirates(Player player, int tier)
	{
		List<CorsairDef> list = (from d in SeaCorsairs.Defs.Values
			where d.Tier == tier
			orderby d.Role, d.Variant
			select d).ToList();
		if (list.Count == 0)
		{
			return "No corsair of tier " + tier + ".";
		}
		Vector3 right = player.transform.right;
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 vector2 = player.transform.position + vector * 9f;
		float num = 2.6f;
		int num2 = 0;
		StringBuilder stringBuilder = new StringBuilder();
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			CorsairDef corsairDef = list[num3];
			Vector3 at = OnGround(vector2 + right * (((float)num3 - (float)(list.Count - 1) * 0.5f) * num));
			GameObject gameObject = Spawn(corsairDef.Id, at, Quaternion.LookRotation(-vector, Vector3.up));
			if (gameObject == null)
			{
				stringBuilder.Append("(not made: ").Append(corsairDef.Id).Append(") ");
				continue;
			}
			Freeze(gameObject);
			string text = corsairDef.Role.ToString() + ((corsairDef.Variant.Length > 0) ? (" " + corsairDef.Variant) : "") + "\n" + ((corsairDef.Weapons != null) ? string.Join(", ", corsairDef.Weapons) : corsairDef.WeaponSource);
			if (Chat.instance != null)
			{
				Chat.instance.SetNpcText(gameObject, Vector3.up * 2.6f, 60f, 3600f, "", text, large: false);
			}
			num2++;
		}
		return num2 + " corsair(s) of tier " + tier + " stand frozen in a row 9 m ahead, left to right: role, kind, weapons above their heads. (" + SeaProgress.Describe() + ")" + ((stringBuilder.Length > 0) ? (" " + stringBuilder) : "");
	}

	private static void Freeze(GameObject go)
	{
		Runner.StartCoroutine(FreezeLater(go));
	}

	private static IEnumerator FreezeLater(GameObject go)
	{
		yield return new WaitForSeconds(0.8f);
		if (go == null)
		{
			yield break;
		}
		Humanoid component = go.GetComponent<Humanoid>();
		if (component != null)
		{
			component.EquipBestWeapon(null, null, null, null);
		}
		yield return null;
		if (!(go == null))
		{
			MonsterAI[] componentsInChildren = go.GetComponentsInChildren<MonsterAI>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			SeaCorsair[] componentsInChildren2 = go.GetComponentsInChildren<SeaCorsair>();
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = false;
			}
		}
	}

	private static string GalleryShips(Player player)
	{
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 right = player.transform.right;
		HullProfile[] array = new HullProfile[2]
		{
			HullProfile.Karve,
			HullProfile.Longship
		};
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 at = player.transform.position + vector * 30f + right * (((float)i - 0.5f) * 25f);
			at.y = SeaWater.Level + 0.4f;
			if (Spawn(array[i].Prefab, at, Quaternion.LookRotation(right, Vector3.up)) != null)
			{
				num++;
			}
		}
		return num + " hull(s) 30 m ahead (Karve left, Longship right). Pirate ships get the same hulls; more kinds come with the ship step. Stand over water for this.";
	}

	private static string Blueprints(Player player, string[] t)
	{
		if (t.Length >= 3 && t[1] == "tp")
		{
			if (!int.TryParse(t[2], out var result) || result < 1 || result > 3)
			{
				return "lab bp tp <1|2|3>";
			}
			string text = BlueprintKinds[result - 1];
			SeaSite seaSite = SeaWorld.IslandByKind(text);
			if (seaSite == null || !seaSite.Found)
			{
				return text + ": no place found in this world.";
			}
			int num = IslandPlans.RequiredTier(text, seaSite.Index);
			if (SeaProgress.Tier() < num || !SeaProgress.Open)
			{
				SeaProgress.Sim = 7;
			}
			Vector3 vector = Quaternion.Euler(0f, seaSite.Yaw, 0f) * Vector3.forward;
			float num2;
			if (text == "belmont")
			{
				num2 = 110f;
			}
			else
			{
				num2 = ((text == "fort_torment") ? 230f : 55f);
			}
			Vector3 to = seaSite.Pos + vector * num2;
			to.y = SeaWater.Level + 3f;
			Runner.StartCoroutine(AfterTeleport(player, to, seaSite.Yaw + 180f));
			return result + " = " + text + ": to " + to.x.ToString("0") + ", " + to.z.ToString("0") + " (a Karve under you in a moment). Progress: " + SeaProgress.Describe() + ".";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < BlueprintKinds.Length; i++)
		{
			string text2 = BlueprintKinds[i];
			SeaSite seaSite2 = SeaWorld.IslandByKind(text2);
			stringBuilder.Append(i + 1).Append(" = ").Append(text2)
				.Append(": ");
			if (seaSite2 == null || !seaSite2.Found)
			{
				stringBuilder.Append("no place found\n");
				continue;
			}
			LandStyle landStyle = IslandPlans.StyleFor(text2, seaSite2.Index);
			bool flag = false;
			foreach (SeaIsland item in SeaIsland.All)
			{
				if (item != null && item.Kind == text2)
				{
					flag = true;
				}
			}
			stringBuilder.Append(seaSite2.Pos.x.ToString("0")).Append(", ").Append(seaSite2.Pos.z.ToString("0"))
				.Append("  ")
				.Append(SeaWorld.Distance2D(player.transform.position, seaSite2.Pos).ToString("0"))
				.Append(" m  biome ")
				.Append(landStyle)
				.Append("  needs tier ")
				.Append(IslandPlans.RequiredTier(text2, seaSite2.Index))
				.Append(flag ? "  (up)" : "  (not up)")
				.Append("\n");
		}
		stringBuilder.Append("meadow stronghold: testdung sea tp stronghold_meadows (after Eikthyr)\n").Append("lab bp tp <1|2|3> takes you there.");
		return stringBuilder.ToString();
	}

	private static IEnumerator AfterTeleport(Player player, Vector3 to, float yaw)
	{
		player.TeleportTo(to, Quaternion.Euler(0f, yaw, 0f), distantTeleport: true);
		float until = Time.time + 20f;
		yield return new WaitForSeconds(1f);
		while (player != null && player.IsTeleporting() && Time.time < until)
		{
			yield return null;
		}
		yield return new WaitForSeconds(1.5f);
		if (!(player == null))
		{
			Vector3 vector = SeaWater.Flat(player.transform.forward);
			GameObject gameObject = Spawn("Karve", new Vector3(player.transform.position.x, SeaWater.Level + 0.4f, player.transform.position.z) + vector * 3f, Quaternion.LookRotation(vector, Vector3.up));
			if (gameObject != null)
			{
				player.transform.position = gameObject.transform.position + Vector3.up * 2.5f;
			}
		}
	}

	private static string GalleryWrecks(Player player)
	{
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 right = player.transform.right;
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		string[] asked = SeaWrecks.Asked;
		foreach (string text in asked)
		{
			((ZNetScene.instance.GetPrefab(text) != null) ? list : list2).Add(text);
		}
		int num = 0;
		foreach (string item in list)
		{
			Vector3 at = player.transform.position + vector * 30f + right * (((float)num++ - (float)(list.Count - 1) * 0.5f) * 14f);
			at.y = SeaWater.Level;
			GameObject gameObject = Spawn(item, at, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
			if (!(gameObject == null))
			{
				if (SeaWrecks.Wintry(item))
				{
					IslandBuilder.StripWinter(gameObject);
					SeaWrecks.Thaw(gameObject);
				}
				SeaWrecks.Float(gameObject);
			}
		}
		return list.Count + " wreck(s) afloat 30 m ahead (" + string.Join(", ", list) + "). THE GAME HAS NO: " + ((list2.Count == 0) ? "-" : string.Join(", ", list2)) + ".";
	}

	private static string GalleryIslands(Player player, string which)
	{
		List<string> list = ((which == "all" || which == "") ? SeaWorld.IslandKinds.ToList() : SeaWorld.IslandKinds.Where((string k) => k.StartsWith(which)).ToList());
		if (list.Count == 0)
		{
			return "kinds: " + string.Join(", ", SeaWorld.IslandKinds);
		}
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 right = player.transform.right;
		for (int num = 0; num < list.Count; num++)
		{
			Vector3 at = player.transform.position + vector * 180f + right * (((float)num - (float)(list.Count - 1) * 0.5f) * 260f);
			MakeIsland(list[num], at, vector);
		}
		return list.Count + " island(s) made 180 m ahead, 260 m apart (left to right: " + string.Join(", ", list) + "). They are not saved; they fill within a few seconds.";
	}

	private static void MakeIsland(string kind, Vector3 at, Vector3 forward)
	{
		at.y = SeaWater.Level;
		int stableHashCode = SeaNames.Island.GetStableHashCode();
		GameObject prefab = ZNetScene.instance.GetPrefab(SeaNames.Island);
		if (!(prefab == null))
		{
			ZDO zDO = ZDOMan.instance.CreateNewZDO(at, stableHashCode);
			zDO.Persistent = false;
			ZNetView component = prefab.GetComponent<ZNetView>();
			if (component != null)
			{
				zDO.Type = component.m_type;
				zDO.Distant = component.m_distant;
			}
			zDO.SetPrefab(stableHashCode);
			zDO.SetRotation(Quaternion.LookRotation(-forward, Vector3.up));
			zDO.Set(SeaNames.Key("site"), 900000 + UnityEngine.Random.Range(0, 100000));
			zDO.Set(SeaNames.Key("kind"), kind);
			madeIslands.Add(zDO.m_uid);
		}
	}

	private static string RunScenario(Player player, string[] t)
	{
		if (t.Length < 2)
		{
			return "lab run storm|ship|board|island|crowd ...";
		}
		if (seed.HasValue)
		{
			UnityEngine.Random.InitState(seed.Value);
		}
		switch (t[1])
		{
		case "storm":
		{
			Ship ship2 = NearShip(player);
			if (ship2 == null)
			{
				return "Stand on a ship first ('lab sea' or 'lab boat').";
			}
			string text2 = ((t.Length > 2 && (t[2] == "monsters" || t[2] == "wrecks" || t[2] == "pirates")) ? t[2] : "wrecks");
			ZPackage zPackage = new ZPackage();
			zPackage.Write(ship2.transform.position);
			zPackage.Write(SeaWater.Flat(ship2.transform.forward));
			zPackage.Write(data: true);
			zPackage.Write((!(text2 == "monsters")) ? ((!(text2 == "pirates")) ? 1 : 2) : 0);
			for (int num4 = 0; num4 < 7; num4++)
			{
				zPackage.Write(-1);
			}
			SeaEventNet.Force(zPackage);
			return "asked for a storm event (" + text2 + ") ahead of your ship.";
		}
		case "ship":
		case "board":
		{
			Ship ship = NearShip(player);
			if (ship == null)
			{
				return "Stand on a ship first ('lab sea' or 'lab boat').";
			}
			bool flag = t[1] == "board";
			int kind = ((flag || (t.Length > 2 && t[2].StartsWith("b"))) ? 1 : ((t.Length > 2 && t[2].StartsWith("p")) ? 2 : 0));
			string text = null;
			float distance = (flag ? 55f : 150f);
			for (int num3 = 2; num3 < t.Length; num3++)
			{
				float result2;
				if (t[num3] == "karve" || t[num3] == "longship" || t[num3] == "drakkar")
				{
					text = t[num3];
				}
				else if (float.TryParse(t[num3], out result2))
				{
					distance = Mathf.Clamp(result2, 30f, 400f);
				}
			}
			int tier2 = ((text == "drakkar") ? 7 : SeaProgress.Tier());
			if (!PirateSpawner.Spawn(ship, tier2, kind, distance, text, out var why))
			{
				return "No pirates: " + why;
			}
			return "A pirate ship of tier " + tier2 + " (" + PirateSpawner.KindName(kind) + ") " + distance.ToString("0") + " m off. 'testdung sea pirate status' for its state.";
		}
		case "island":
			if (t.Length < 3)
			{
				return "lab run island <kind>";
			}
			return GalleryIslands(player, t[2]);
		case "crowd":
		{
			int num = ((t.Length > 2 && int.TryParse(t[2], out var result)) ? Mathf.Clamp(result, 1, 30) : 6);
			int tier = SeaProgress.Tier();
			List<CorsairDef> list = SeaCorsairs.Defs.Values.Where((CorsairDef d) => d.Tier == tier && d.Role != CorsairRole.Boss).ToList();
			if (list.Count == 0)
			{
				return "No corsair of tier " + tier + ".";
			}
			SetGod(player, on: true);
			for (int num2 = 0; num2 < num; num2++)
			{
				float f = (float)num2 / (float)num * MathF.PI * 2f;
				Vector3 vector = OnGround(player.transform.position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 22f);
				Spawn(list[UnityEngine.Random.Range(0, list.Count)].Id, vector, Quaternion.LookRotation(player.transform.position - vector, Vector3.up));
			}
			return num + " corsair(s) of tier " + tier + " come for you from 22 m; you are in god mode ('lab clear' ends it).";
		}
		default:
			return "lab run storm|ship|board|island|crowd ...";
		}
	}

	private static void SetGod(Player player, bool on)
	{
		if (!(player == null))
		{
			player.SetGodMode(on);
			god = on;
		}
	}

	internal static string Clear(Player player)
	{
		int num = 0;
		GameObject[] array = made.ToArray();
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null))
			{
				ZNetView component = gameObject.GetComponent<ZNetView>();
				if (component != null && component.IsValid())
				{
					component.ClaimOwnership();
					ZNetScene.instance.Destroy(gameObject);
				}
				else
				{
					UnityEngine.Object.Destroy(gameObject);
				}
				num++;
			}
		}
		made.Clear();
		int num2 = 0;
		ZDOID[] array2 = madeIslands.ToArray();
		foreach (ZDOID id in array2)
		{
			ZDO zDO = ZDOMan.instance.GetZDO(id);
			if (zDO != null)
			{
				SeaIslandDirector.Clean(zDO);
				SeaIslandDirector.Remove(zDO);
				num2++;
			}
		}
		madeIslands.Clear();
		if (player != null)
		{
			num += PirateCount();
			ClearPirates();
			if (god)
			{
				SetGod(player, on: false);
			}
			return num + " object(s), " + num2 + " island(s) and the pirate ships removed; god mode off.";
		}
		return "";
	}

	private static int PirateCount()
	{
		return PirateShip.All.Count;
	}

	private static void ClearPirates()
	{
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
		}
	}

	private static IEnumerator GoToSea(Terminal.ConsoleEventArgs args)
	{
		Player player = Player.m_localPlayer;
		if (player == null)
		{
			yield break;
		}
		Vector3 vector = player.transform.position;
		bool flag = false;
		for (float num = 300f; num <= 4000f; num += 250f)
		{
			if (flag)
			{
				break;
			}
			for (int i = 0; i < 16; i++)
			{
				if (flag)
				{
					break;
				}
				float f = (float)i / 16f * MathF.PI * 2f;
				Vector3 vector2 = player.transform.position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
				vector2.y = SeaWater.Level;
				if (SeaWater.OpenWater(vector2, 60f, 20f))
				{
					vector = vector2;
					flag = true;
				}
			}
		}
		if (!flag)
		{
			Say(args, "No open water found within 4000 m.");
			yield break;
		}
		Say(args, "To open water " + SeaSpotText(vector) + " ...");
		player.TeleportTo(vector + Vector3.up * 3f, player.transform.rotation, distantTeleport: true);
		float until = Time.time + 20f;
		yield return new WaitForSeconds(1f);
		while (player != null && player.IsTeleporting() && Time.time < until)
		{
			yield return null;
		}
		yield return new WaitForSeconds(1.5f);
		if (!(player == null))
		{
			Vector3 vector3 = SeaWater.Flat(player.transform.forward);
			GameObject gameObject = Spawn("Karve", new Vector3(player.transform.position.x, SeaWater.Level + 0.4f, player.transform.position.z) + vector3 * 3f, Quaternion.LookRotation(vector3, Vector3.up));
			if (gameObject != null)
			{
				player.transform.position = gameObject.transform.position + Vector3.up * 2.5f;
			}
			Say(args, (gameObject != null) ? "On the Karve. Now 'lab run ...'." : "No Karve could be made.");
		}
	}

	private static string SeaSpotText(Vector3 p)
	{
		return p.x.ToString("0") + ", " + p.z.ToString("0");
	}

	private static IEnumerator SelfTest(Terminal.ConsoleEventArgs args)
	{
		Player player = Player.m_localPlayer;
		if (player == null)
		{
			yield break;
		}
		List<string> errors = new List<string>();
		int errorCount = 0;
		Application.LogCallback hook = (string msg, string stack, LogType type) =>
		{
			if (type == LogType.Exception || type == LogType.Error)
			{
				errorCount++;
				if (errors.Count < 6)
				{
					errors.Add((msg.Length > 140) ? msg.Substring(0, 140) : msg);
				}
			}
		};
		Application.logMessageReceived += hook;
		Clear(null);
		SetGod(player, on: true);
		List<CorsairDef> list = (from d in SeaCorsairs.Defs.Values
			orderby d.Tier, d.Role
			select d).ToList();
		List<KeyValuePair<CorsairDef, GameObject>> spawned = new List<KeyValuePair<CorsairDef, GameObject>>();
		Vector3 vector = SeaWater.Flat(player.transform.forward);
		Vector3 right = player.transform.right;
		Say(args, "selftest: " + list.Count + " corsairs, 25 s ...");
		int num = 10;
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			Vector3 at = OnGround(player.transform.position + vector * (30f + (float)(num2 / num) * 4f) + right * (((float)(num2 % num) - (float)num * 0.5f) * 3f));
			GameObject value = Spawn(list[num2].Id, at, Quaternion.LookRotation(-vector, Vector3.up));
			spawned.Add(new KeyValuePair<CorsairDef, GameObject>(list[num2], value));
		}
		string shipNote = "no pirate ship (not on a ship)";
		Ship ship = NearShip(player);
		if (ship != null)
		{
			shipNote = (PirateSpawner.Spawn(ship, SeaProgress.Tier(), 0, 120f, null, out var why) ? ("pirate ship of tier " + SeaProgress.Tier() + " sent") : ("pirate ship NOT made: " + why));
		}
		yield return new WaitForSeconds(25f);
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		List<string> list2 = new List<string>();
		foreach (KeyValuePair<CorsairDef, GameObject> pair in spawned)
		{
			GameObject value2 = pair.Value;
			if (value2 == null)
			{
				if (!spawned.Any((KeyValuePair<CorsairDef, GameObject> p) => p.Value != null && p.Key == pair.Key))
				{
					num4++;
					list2.Add(pair.Key.Id + ": gone/not made");
				}
				continue;
			}
			num7++;
			Humanoid component = value2.GetComponent<Humanoid>();
			if (component != null && component.GetCurrentWeapon() != null && component.GetCurrentWeapon().m_shared.m_name != null)
			{
				num5++;
			}
			else
			{
				list2.Add(pair.Key.Id + ": no weapon");
			}
			MonsterAI component2 = value2.GetComponent<MonsterAI>();
			if (component2 != null && component2.GetTargetCreature() != null)
			{
				num6++;
			}
		}
		string value3 = ((PirateShip.All.Count == 0) ? "no pirate ship alive" : string.Join(" | ", from p in PirateShip.All
			where p != null
			select p.Status()));
		Application.logMessageReceived -= hook;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("SELFTEST: ").Append(spawned.Count).Append(" corsairs made, ")
			.Append(num7)
			.Append(" alive, ")
			.Append(num5)
			.Append(" armed, ")
			.Append(num6)
			.Append(" have a target after 25 s; ")
			.Append(num3 + num4)
			.Append(" missing.\n");
		stringBuilder.Append("ship: ").Append(shipNote).Append(" -> ")
			.Append(value3)
			.Append("\n");
		stringBuilder.Append("errors/exceptions in the log during the test: ").Append(errorCount);
		foreach (string item in errors)
		{
			stringBuilder.Append("\n  ! ").Append(item);
		}
		foreach (string item2 in list2.Take(15))
		{
			stringBuilder.Append("\n  - ").Append(item2);
		}
		Say(args, stringBuilder.ToString());
		Clear(player);
	}
}
