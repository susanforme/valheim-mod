using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Dungeons;
using HypnoCode.ItIsle;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader;

internal static class DenPart
{
	private const float Water = 110f;

	private const float Apart = 300f;

	private const float ClearReach = 400f;

	private static bool on;

	internal const int MistIsland = 7;

	internal const int AshIsland = 8;

	internal static string Bonfire => Host.Id("TD_SeaIslandBonfire");

	internal static void Start(Plugin plugin, Harmony harmony)
	{
		plugin.gameObject.AddComponent<LevWatch>();
		Type[] array = new Type[27]
		{
			typeof(LevPatches.FindOne),
			typeof(LevPatches.FindMany),
			typeof(LevPatches.FindCompiler),
			typeof(LevPatches.CompilerWakes),
			typeof(LevPatches.Cut),
			typeof(LevBridgePatches.Wake),
			typeof(LevBridgePatches.NoHand),
			typeof(LevBridgePatches.NoKey),
			typeof(LevBridgePatches.NoText),
			typeof(LevCastlePatches.ChestTry),
			typeof(LevCastlePatches.ChestText),
			typeof(LevCastlePatches.BeachOnly),
			typeof(LevCastlePatches.NoSpawns),
			typeof(LevDrops.Float),
			typeof(LevSea.Weather),
			typeof(LevSea.Where),
			typeof(LevSea.NewWater),
			typeof(LevMenPatches.Idle),
			typeof(LevMenPatches.Returning),
			typeof(LevHard.NoDamage),
			typeof(LevHard.NoRemove),
			typeof(LevHard.NoHammer),
			typeof(LevHard.NoBreaking),
			typeof(SeaPiecePatches.NoCollapse),
			typeof(LevAshPatches.NoAsh),
			typeof(LevAshPatches.NoCinders),
			typeof(LevAshPatches.Still)
		};
		foreach (Type type in array)
		{
			try
			{
				harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("IT dens: patch " + type.Name + " failed and was skipped: " + ex.Message);
			}
		}
		SeaDens.Find = Find;
		SeaDens.Raise = Raise;
		SeaDens.Clear = Clear;
		SeaDens.KeeperDead = KeeperDead;
		on = true;
	}

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		if (on)
		{
			LevIsland.Register(scene, storage);
			Dictionary<int, GameObject> named = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
			Fire(scene, storage, named, "bonfire", Bonfire);
			Fire(scene, storage, named, "fire_pit", SeaNames.Fire);
			Fire(scene, storage, named, "piece_groundtorch_wood", SeaNames.Torch);
			Fire(scene, storage, named, "piece_groundtorch_green", SeaNames.TorchGreen);
		}
	}

	internal static void Release()
	{
		if (on)
		{
			LevIsland.Release();
		}
	}

	private static void Fire(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name)
	{
		GameObject prefab = scene.GetPrefab(source);
		if (prefab == null || prefab.GetComponent<Fireplace>() == null)
		{
			Plugin.Log.LogWarning("IT dens: the game has no fire " + source + ": " + name + " is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		Fireplace component = gameObject.GetComponent<Fireplace>();
		component.m_infiniteFuel = true;
		if (name == Bonfire)
		{
			component.m_disableCoverCheck = true;
		}
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
		}
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}

	private static LevLayout Layout(int island)
	{
		return island switch
		{
			6 => LevLayout.Shadow,
			5 => LevLayout.Mistvale,
			2 => LevLayout.Belmont,
			_ => LevLayout.Castle,
		};
	}

	private static int Land(int island, int tier)
	{
		if (island != 8)
		{
			if (island < 5)
			{
				if (tier < 7)
				{
					return Mathf.Clamp(tier - 1, 0, 4);
				}
				return 6;
			}
			return 5;
		}
		return 6;
	}

	private static bool Find(Vector3 from, Vector3 dir, int island, int tier, out Vector3 middle)
	{
		LevLayout levLayout = Layout(island);
		float num = 55f + levLayout.Grow + ((Land(island, tier) == 3) ? levLayout.Swell : 0f);
		middle = from + SeaWater.Flat(dir) * (200f + num);
		middle.y = SeaWater.Level;
		if (GoodPlace(middle, Land(island, tier) == 6))
		{
			return Near(middle, 300f).Count == 0;
		}
		return false;
	}

	internal static bool GoodPlace(Vector3 middle, bool ashlands)
	{
		if (!ashlands)
		{
			if (SeaWater.InTheTemperateSea(middle.x, middle.z))
			{
				return SeaWater.OpenWater(middle, 110f, 14f);
			}
			return false;
		}
		return SeaAshWater.Open(middle, 110f, 14f);
	}

	private static ZDOID Raise(Vector3 middle, Vector3 dir, int island, int tier, bool reuse)
	{
		LevLayout levLayout = Layout(island);
		int num = island switch
		{
			8 => 22,
			7 => 11,
			_ => 0,
		};
		if (reuse)
		{
			foreach (ZDO item in Near(middle, 100f))
			{
				if (LevLayout.Of(item) == levLayout && item.GetInt(LevCastle.K("variant")) == num)
				{
					return item.m_uid;
				}
			}
		}
		ZDO zDO = LevCastle.Create(middle, dir, Land(island, tier), levLayout, num);
		if (zDO == null)
		{
			return ZDOID.None;
		}
		zDO.SetOwner(0L);
		return zDO.m_uid;
	}

	private static void Clear(Vector3 at)
	{
		foreach (ZDO item in Near(at, 400f))
		{
			LevWatch.Drop(item, "the console makes another there");
		}
	}

	private static bool KeeperDead(ZDOID id)
	{
		ZDO zDO = ZDOMan.instance.GetZDO(id);
		if (zDO == null || zDO.GetInt(LevCastle.K("boss")) != 2)
		{
			return false;
		}
		if (LevCastle.Elapsed(zDO.GetLong(LevCastle.K("keeperAt"), 0L)) < 3f)
		{
			return false;
		}
		ZDOID zDOID = zDO.GetZDOID(LevCastle.K("keeper"));
		ZDO zDO2 = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
		if (zDO2 != null)
		{
			return zDO2.GetFloat(ZDOVars.s_health, 1f) <= 0f;
		}
		return true;
	}

	private static List<ZDO> Near(Vector3 at, float reach)
	{
		List<ZDO> list = WorldRecords.Of("it_lev_castle");
		List<ZDO> list2 = new List<ZDO>();
		HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
		foreach (ZDO item in list)
		{
			Vector3 vector = item.GetPosition() - at;
			vector.y = 0f;
			if (vector.magnitude <= reach && hashSet.Add(item.m_uid))
			{
				list2.Add(item);
			}
		}
		return list2;
	}

	internal static void Command(string[] args, int at, bool? asked, Terminal context)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			context.AddString("no player.");
			return;
		}
		int num = ((args.Length > at) ? args[at].ToLowerInvariant() : "") switch
		{
			"island1_ash" => 8,
			"island1_mist" => 7,
			"island6" => 6,
			"island5" => 5,
			"island2" => 2,
			"island1" => 1,
			_ => 0,
		};
		if (num == 0)
		{
			context.AddString("it event [storm|calm] den island1|island2|island5|island6|island1_mist|island1_ash [tier 1-5|7] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader]");
			return;
		}
		bool flag = asked ?? (UnityEngine.Random.value < 0.5f);
		int data = -1;
		int data2 = -1;
		int data3 = -1;
		int data4 = -1;
		int num2 = 0;
		for (int i = at + 1; i < args.Length; i++)
		{
			string text = args[i].ToLowerInvariant();
			switch (text)
			{
			case "discharge":
			case "discharges":
				data = 1;
				continue;
			case "normal":
				data = 0;
				continue;
			case "fog":
				data2 = 1;
				continue;
			case "nofog":
				data2 = 0;
				continue;
			case "drowned":
				data3 = 1;
				continue;
			case "nodrowned":
				data3 = 0;
				continue;
			case "fader":
				data4 = 1;
				data3 = 1;
				continue;
			case "nofader":
				data4 = 0;
				continue;
			case "tier":
				continue;
			}
			if (int.TryParse(text, out var result))
			{
				num2 = ((result >= 7) ? 7 : Mathf.Clamp(result, 1, 5));
				continue;
			}
			context.AddString("not a word of the command: " + text + ". it event [storm|calm] den island1|island2|island5|island6|island1_mist|island1_ash [tier 1-5|7] [discharge|normal] [fog|nofog] [drowned|nodrowned] [fader|nofader]");
			return;
		}
		if (num == 8 || (num == 1 && num2 == 7))
		{
			num = 8;
			num2 = 7;
		}
		else if (num >= 5)
		{
			num2 = 6;
		}
		else if (num2 == 0)
		{
			num2 = Mathf.Clamp(SeaProgress.Tier(), 1, 5);
		}
		Ship localShip = Ship.GetLocalShip();
		Vector3 v = ((localShip != null) ? localShip.transform.position : localPlayer.transform.position);
		Vector3 v2 = SeaWater.Flat((localShip != null) ? localShip.transform.forward : localPlayer.transform.forward);
		ZPackage zPackage = new ZPackage();
		zPackage.Write(v);
		zPackage.Write(v2);
		zPackage.Write(flag);
		zPackage.Write(4);
		zPackage.Write(-1);
		zPackage.Write(data);
		zPackage.Write(data2);
		zPackage.Write(data3);
		zPackage.Write(data4);
		zPackage.Write(-1);
		zPackage.Write(num2);
		zPackage.Write(num);
		SeaEventNet.Force(zPackage);
		context.AddString("asked the server for a " + (flag ? "storm" : "calm") + " den (" + num switch
		{
			8 => "island1_ash",
			7 => "island1_mist",
			_ => "island" + num,
		} + ", tier " + num2 + ") ahead of you; 'it event list' shows what runs (none: no deep open water there or a Leviathan within " + 300f.ToString("0") + " m, see the server's log).");
	}
}
