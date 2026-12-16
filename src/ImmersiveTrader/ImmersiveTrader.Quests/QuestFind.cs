using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestFind
{
	internal sealed class Spec
	{
		internal string[] Names;

		internal Heightmap.Biome Biome;

		internal bool Land;

		internal float MinDist;

		internal float MaxDist = 100000f;

		internal int Pick = 1;

		internal int Skip;

		internal bool Exact;

		internal Spec Fallback;
	}

	private static CustomRPC rpc;

	private static readonly HashSet<string> wanted = new HashSet<string>();

	private static float nextRetry;

	private static readonly HashSet<string> sitesWanted = new HashSet<string>();

	internal const string TrailQuest = "troldad_02_dog_knows";

	private const Heightmap.Biome TroldadLand = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest;

	internal const string ToyQuest = "troldad_04_lost_toy";

	internal const string HomeQuest = "troldad_05_former_home";

	private const int TrailPoints = 6;

	private const int ToyPoints = 5;

	private const int HomePoints = 3;

	private const float TrailStartMin = 35f;

	private const float TrailStartMax = 70f;

	private const float TrailStepMin = 50f;

	private const float TrailStepMax = 100f;

	private const float TrailCampKeep = 35f;

	private const float WorldEdge = 10000f;

	private const float TrailNear = 20f;

	private const float TrailWade = 0.3f;

	private const float TrailSteep = 30f;

	private const int TrailAsks = 3;

	private static readonly Dictionary<string, int> trailAsked = new Dictionary<string, int>();

	private static CustomRPC trailRpc;

	private static readonly HashSet<string> trailWanted = new HashSet<string>();

	private static readonly Dictionary<long, Heightmap.Biome> zoneCorner = new Dictionary<long, Heightmap.Biome>();

	private static WorldGenerator zoneCornersOf;

	private const float PlaceReach = 87.5f;

	private const float TraceReach = 35f;

	private const float ForestDeep = 40f;

	private const float Cell = 32f;

	private static HashSet<long> land;

	private static Vector2 landOrigin;

	private static float landReach;

	private const float CrateMin = 350f;

	private const float CrateMax = 1000f;

	private const float CrateDry = 1f;

	private const int CratePick = 4;

	private static readonly string[] CrateHouses = new string[2] { "StoneHouse3", "StoneHouse4" };

	private static readonly string[] NotBuildings = new string[15]
	{
		"Crypt", "TrollCave", "BearCave", "Vendor", "Hildir", "GDKing", "Eikthyrnir", "StartTemple", "Runestone", "Dolmen",
		"ShipSetting", "BigRockClearing", "Greydwarf_camp", "_sunk", "ImmersiveTrader"
	};

	private const float ClanMin = 450f;

	private const float ToyMin = 120f;

	private const float TowerMin = 300f;

	private const float LandNear = 1000f;

	private static readonly string[] ClanRuins = new string[2] { "Ruin1", "Ruin2" };

	private static readonly string[] SkeletonTowers = new string[4] { "StoneTowerRuins07", "StoneTowerRuins08", "StoneTowerRuins09", "StoneTowerRuins10" };

	private const float DungeonMin = 200f;

	private static readonly string[] Crypts = new string[3] { "Crypt2", "Crypt3", "Crypt4" };

	private static readonly string[] TrollCaves = new string[1] { "TrollCave02" };

	private static readonly FieldInfo GeneratedZones = typeof(ZoneSystem).GetField("m_generatedZones", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly Dictionary<string, int> dungeonsGone = new Dictionary<string, int>();

	private const float LandReach = 3000f;

	private static float Sea
	{
		get
		{
			if (!ZoneSystem.instance)
			{
				return 30f;
			}
			return ZoneSystem.instance.m_waterLevel;
		}
	}

	private static bool IsServer
	{
		get
		{
			if (ZNet.instance != null)
			{
				return ZNet.instance.IsServer();
			}
			return false;
		}
	}

	private static float Height(Vector2 p)
	{
		return WorldGenerator.instance.GetHeight(p.x, p.y);
	}

	private static Vector2 Dir(float a)
	{
		return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
	}

	internal static void Init()
	{
		rpc = NetworkManager.Instance.AddRPC("IT_FindBuilding", OnServer, OnClient);
		trailRpc = NetworkManager.Instance.AddRPC("IT_QuestTrail", OnTrailServer, OnTrailClient);
	}

	internal static void Retry()
	{
		if (Time.time < nextRetry || ZNet.instance == null)
		{
			return;
		}
		nextRetry = Time.time + 30f;
		foreach (string item in sitesWanted.ToList())
		{
			QuestDef questDef = QuestCatalog.Get(item);
			if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active || QuestProgress.Var(questDef, "t") != null)
			{
				sitesWanted.Remove(item);
			}
			else
			{
				QuestSites.LayRudySite(questDef);
			}
		}
		foreach (string item2 in wanted.ToList())
		{
			QuestDef questDef2 = QuestCatalog.Get(item2);
			if (questDef2 == null || QuestProgress.GetState(questDef2) != QuestState.Active || QuestProgress.Var(questDef2, "t") != null)
			{
				wanted.Remove(item2);
				continue;
			}
			Vector2? vector = QuestProgress.Vec(questDef2, "o");
			if (!vector.HasValue && ItBridge.TryTraderPosition(questDef2.TraderId, out var position))
			{
				vector = new Vector2(position.x, position.z);
			}
			if (vector.HasValue)
			{
				RequestBuilding(questDef2, new Vector3(vector.Value.x, 0f, vector.Value.y));
			}
		}
		foreach (string item3 in trailWanted.ToList())
		{
			QuestDef questDef3 = QuestCatalog.Get(item3);
			if (questDef3 == null || QuestProgress.GetState(questDef3) != QuestState.Active || QuestProgress.Var(questDef3, "tp0") != null)
			{
				trailWanted.Remove(item3);
				continue;
			}
			Vector2? vector2 = QuestProgress.Vec(questDef3, "o");
			if (!vector2.HasValue && ItBridge.TryTraderPosition(questDef3.TraderId, out var position2))
			{
				vector2 = new Vector2(position2.x, position2.z);
			}
			if (vector2.HasValue)
			{
				RequestTrail(questDef3, new Vector3(vector2.Value.x, 0f, vector2.Value.y));
			}
		}
	}

	internal static void WantSite(string questId, bool wanted)
	{
		if (wanted)
		{
			sitesWanted.Add(questId);
		}
		else
		{
			sitesWanted.Remove(questId);
		}
	}

	internal static void Resume()
	{
		string[] rudySites = QuestSites.RudySites;
		foreach (string text in rudySites)
		{
			QuestDef questDef = QuestCatalog.Get(text);
			if (questDef != null && QuestProgress.GetState(questDef) == QuestState.Active && QuestProgress.Var(questDef, "t") == null)
			{
				sitesWanted.Add(text);
			}
		}
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) == QuestState.Active && QuestProgress.Var(item, "t") == null && QuestWorld.NeedsBuilding(item.Id))
			{
				wanted.Add(item.Id);
			}
		}
		QuestDef questDef2 = QuestCatalog.Get("troldad_02_dog_knows");
		if (questDef2 != null && QuestProgress.GetState(questDef2) == QuestState.Active && QuestProgress.Var(questDef2, "tp0") == null)
		{
			trailWanted.Add(questDef2.Id);
		}
		QuestDef questDef3 = QuestCatalog.Get("troldad_04_lost_toy");
		if (questDef3 != null && QuestProgress.GetState(questDef3) == QuestState.Active)
		{
			if (QuestProgress.Var(questDef3, "v2") == null)
			{
				QuestProgress.SetStep(questDef3, Mathf.Min(QuestProgress.Step(questDef3) + 1, questDef3.Objectives.Count - 1));
				QuestProgress.SetVar(questDef3, "v2", "old");
				Plugin.Instance.LoggerGarden("Quest " + questDef3.Id + ": taken before its trail was added; it goes on without the trail, at step " + QuestProgress.Step(questDef3) + ".");
			}
			else if (QuestProgress.Var(questDef3, "v2") == "1" && QuestProgress.Step(questDef3) == 0 && QuestProgress.Var(questDef3, "tp0") == null)
			{
				trailWanted.Add(questDef3.Id);
			}
		}
		QuestDef questDef4 = QuestCatalog.Get("troldad_05_former_home");
		if (questDef4 != null && QuestProgress.GetState(questDef4) == QuestState.Active && QuestProgress.Var(questDef4, "tp0") != null && QuestProgress.Var(questDef4, "v3") == null && QuestProgress.Step(questDef4) <= 1)
		{
			foreach (string item2 in QuestProgress.VarNames(questDef4))
			{
				if (item2 == "c0" || item2 == "t" || item2.StartsWith("site", StringComparison.Ordinal) || item2.StartsWith("tp", StringComparison.Ordinal) || item2.StartsWith("tc", StringComparison.Ordinal) || item2.StartsWith("ti", StringComparison.Ordinal))
				{
					QuestProgress.SetVar(questDef4, item2, null);
				}
			}
			Plugin.Instance.LoggerGarden("Quest " + questDef4.Id + ": its signs were laid as a trail by an older version; they are laid anew beside the clan's ruin.");
		}
		if (questDef4 != null && QuestProgress.GetState(questDef4) == QuestState.Active && QuestProgress.Var(questDef4, "tp0") == null)
		{
			trailWanted.Add(questDef4.Id);
		}
	}

	internal static void AskAgain(QuestDef q)
	{
		Vector2? vector = QuestProgress.Vec(q, "o");
		if (!vector.HasValue && ItBridge.TryTraderPosition(q.TraderId, out var position))
		{
			vector = new Vector2(position.x, position.z);
		}
		if (vector.HasValue)
		{
			RequestBuilding(q, new Vector3(vector.Value.x, 0f, vector.Value.y));
		}
		else
		{
			wanted.Add(q.Id);
		}
	}

	internal static void RequestBuilding(QuestDef q, Vector3 origin)
	{
		wanted.Add(q.Id);
		int result = 0;
		int.TryParse(QuestProgress.Var(q, "skip"), out result);
		if (IsServer)
		{
			Deliver(q.Id, FindBuilding(q.Id, new Vector2(origin.x, origin.z), result));
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(q.Id);
		zPackage.Write(origin.x);
		zPackage.Write(origin.z);
		zPackage.Write(result);
		rpc.SendPackage(ZNet.instance.GetServerPeer().m_uid, zPackage);
	}

	private static IEnumerator OnServer(long sender, ZPackage pkg)
	{
		string text = pkg.ReadString();
		float x = pkg.ReadSingle();
		float y = pkg.ReadSingle();
		int skip = ((pkg.GetPos() < pkg.Size()) ? pkg.ReadInt() : 0);
		Vector2? vector = FindBuilding(text, new Vector2(x, y), skip);
		ZPackage zPackage = new ZPackage();
		zPackage.Write(text);
		zPackage.Write(vector.HasValue);
		zPackage.Write(vector.HasValue ? vector.Value.x : 0f);
		zPackage.Write(vector.HasValue ? vector.Value.y : 0f);
		rpc.SendPackage(sender, zPackage);
		yield return null;
	}

	private static IEnumerator OnClient(long sender, ZPackage pkg)
	{
		string questId = pkg.ReadString();
		bool flag = pkg.ReadBool();
		float x = pkg.ReadSingle();
		float y = pkg.ReadSingle();
		Deliver(questId, flag ? new Vector2?(new Vector2(x, y)) : ((Vector2?)null));
		yield return null;
	}

	private static int TrailCount(string questId)
	{
		if (!(questId == "troldad_04_lost_toy"))
		{
			if (!(questId == "troldad_05_former_home"))
			{
				return 6;
			}
			return 3;
		}
		return 5;
	}

	internal static void RequestTrail(QuestDef q, Vector3 origin)
	{
		trailWanted.Add(q.Id);
		if (ZNet.instance == null)
		{
			return;
		}
		if (IsServer)
		{
			DeliverTrail(q.Id, LayTrail(q.Id, new Vector2(origin.x, origin.z)));
			return;
		}
		trailAsked.TryGetValue(q.Id, out var value);
		if (value >= 3)
		{
			if (!(q.Id == "troldad_04_lost_toy") || QuestProgress.Var(q, "t") != null)
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the server did not answer " + value + " times; the trail is laid here (the locations of the world are not known here).");
				DeliverTrail(q.Id, LayTrail(q.Id, new Vector2(origin.x, origin.z)));
			}
		}
		else
		{
			ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
			if (serverPeer != null)
			{
				trailAsked[q.Id] = value + 1;
				ZPackage zPackage = new ZPackage();
				zPackage.Write(q.Id);
				zPackage.Write(origin.x);
				zPackage.Write(origin.z);
				trailRpc.SendPackage(serverPeer.m_uid, zPackage);
			}
		}
	}

	private static IEnumerator OnTrailServer(long sender, ZPackage pkg)
	{
		string text = pkg.ReadString();
		float x = pkg.ReadSingle();
		float y = pkg.ReadSingle();
		List<Vector2> list = LayTrail(text, new Vector2(x, y));
		ZPackage zPackage = new ZPackage();
		zPackage.Write(text);
		zPackage.Write(list.Count);
		foreach (Vector2 item in list)
		{
			zPackage.Write(item.x);
			zPackage.Write(item.y);
		}
		trailRpc.SendPackage(sender, zPackage);
		yield return null;
	}

	private static IEnumerator OnTrailClient(long sender, ZPackage pkg)
	{
		string questId = pkg.ReadString();
		int num = pkg.ReadInt();
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < num; i++)
		{
			float x = pkg.ReadSingle();
			float y = pkg.ReadSingle();
			list.Add(new Vector2(x, y));
		}
		DeliverTrail(questId, list);
		yield return null;
	}

	private static void DeliverTrail(string questId, List<Vector2> points)
	{
		QuestDef questDef = QuestCatalog.Get(questId);
		if (questDef != null && QuestProgress.GetState(questDef) == QuestState.Active && QuestProgress.Var(questDef, "tp0") == null)
		{
			if (points == null || points.Count < TrailCount(questId))
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": no ground found for its trail (asking again in half a minute).");
				QuestTrouble.NoPlace(questDef);
			}
			else
			{
				trailWanted.Remove(questId);
				trailAsked.Remove(questId);
				QuestSites.StoreTrail(questDef, points);
			}
		}
	}

	private static List<Vector2> LayTrail(string questId, Vector2 origin)
	{
		List<Vector2> list = new List<Vector2>();
		if (WorldGenerator.instance == null)
		{
			return list;
		}
		if (questId == "troldad_04_lost_toy")
		{
			Vector2 vector = FromGiver("troldad", origin);
			QuestDef questDef = QuestCatalog.Get("troldad_04_lost_toy");
			Vector2? vector2;
			if (IsServer)
			{
				vector2 = FindBuilding(questId, vector, 0);
			}
			else
			{
				vector2 = ((questDef != null) ? QuestProgress.Vec(questDef, "t") : ((Vector2?)null));
			}
			if (!vector2.HasValue)
			{
				return list;
			}
			System.Random lot = LotOf(questId + "/trail");
			Vector2 vector3 = vector - vector2.Value;
			float heading = ((vector3.sqrMagnitude > 1f) ? Mathf.Repeat(Mathf.Atan2(vector3.y, vector3.x) * 57.29578f, 360f) : (-1f));
			Vector2? vector4 = vector2.Value;
			for (int i = 0; i < 5; i++)
			{
				vector4 = TrailNext(vector4.Value, 50f, 100f, ref heading, lot, Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest, deep: true);
				if (!vector4.HasValue)
				{
					break;
				}
				list.Add(vector4.Value);
			}
			list.Reverse();
			Plugin.Instance.LoggerGarden("Quest " + questId + ": trail of " + list.Count + " / " + 5 + " points laid back from the house at " + vector2.Value.ToString("F0") + ((list.Count > 0) ? (", first trace " + Vector2.Distance(vector2.Value, list[0]).ToString("F0") + " m from it, last " + Vector2.Distance(vector2.Value, list[list.Count - 1]).ToString("F0") + " m.") : "."));
			return list;
		}
		if (questId == "troldad_05_former_home")
		{
			QuestDef questDef2 = QuestCatalog.Get("troldad_03_clan_remains");
			Vector2? vector5;
			if (IsServer)
			{
				vector5 = FindBuilding("troldad_03_clan_remains", FromGiver("troldad", origin), 0);
			}
			else
			{
				vector5 = ((questDef2 != null) ? QuestProgress.Vec(questDef2, "t") : ((Vector2?)null));
			}
			if (!vector5.HasValue)
			{
				return list;
			}
			for (int j = 0; j < 3; j++)
			{
				list.Add(vector5.Value);
			}
			Plugin.Instance.LoggerGarden("Quest " + questId + ": its " + 3 + " signs and the remains of the home stand beside the clan's place at " + vector5.Value.ToString("F0") + ".");
			return list;
		}
		if (questId != "troldad_02_dog_knows")
		{
			return list;
		}
		float heading2 = -1f;
		Vector2? vector6 = TrailNext(origin, 35f, 70f, ref heading2, null, Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest, deep: true);
		for (int k = 0; k < 6; k++)
		{
			if (!vector6.HasValue)
			{
				break;
			}
			list.Add(vector6.Value);
			if (k < 5)
			{
				vector6 = TrailNext(vector6.Value, 50f, 100f, ref heading2, null, Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest, deep: true);
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + questId + ": trail of " + list.Count + " / " + 6 + " points laid from " + origin.ToString("F0") + ((list.Count > 0) ? (", first at " + Vector2.Distance(origin, list[0]).ToString("F0") + " m, last at " + Vector2.Distance(origin, list[list.Count - 1]).ToString("F0") + " m.") : "."));
		return list;
	}

	private static Heightmap.Biome ZoneCorner(int k, int l)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance != zoneCornersOf)
		{
			zoneCornersOf = instance;
			zoneCorner.Clear();
		}
		long key = ((long)k << 32) ^ (uint)l;
		if (zoneCorner.TryGetValue(key, out var value))
		{
			return value;
		}
		if (zoneCorner.Count > 200000)
		{
			zoneCorner.Clear();
		}
		Heightmap.Biome biome = instance.GetBiome((float)k * 64f - 32f, (float)l * 64f - 32f);
		zoneCorner[key] = biome;
		return biome;
	}

	internal static bool GroundIs(Vector2 p, Heightmap.Biome biome, float round = 0f, Heightmap.Biome beside = Heightmap.Biome.None)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		if ((instance.GetBiome(p.x, p.y) & biome) == 0)
		{
			return false;
		}
		Heightmap.Biome biome2 = biome | beside;
		int num = Mathf.FloorToInt((p.x - round + 32f) / 64f);
		int num2 = Mathf.FloorToInt((p.x + round + 32f) / 64f);
		int num3 = Mathf.FloorToInt((p.y - round + 32f) / 64f);
		int num4 = Mathf.FloorToInt((p.y + round + 32f) / 64f);
		for (int i = num; i <= num2; i++)
		{
			for (int j = num3; j <= num4; j++)
			{
				float num5 = Mathf.Clamp(p.x, (float)i * 64f - 32f, (float)i * 64f + 32f) - p.x;
				float num6 = Mathf.Clamp(p.y, (float)j * 64f - 32f, (float)j * 64f + 32f) - p.y;
				if (!(num5 * num5 + num6 * num6 > round * round) && ((ZoneCorner(i, j) & biome2) == 0 || (ZoneCorner(i + 1, j) & biome2) == 0 || (ZoneCorner(i, j + 1) & biome2) == 0 || (ZoneCorner(i + 1, j + 1) & biome2) == 0))
				{
					return false;
				}
			}
		}
		return true;
	}

	internal static int GroundRank(Vector2 p, Heightmap.Biome biome, float round)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null || (instance.GetBiome(p.x, p.y) & biome) == 0)
		{
			return 3;
		}
		if (!GroundIs(p, biome))
		{
			return 2;
		}
		if (!(round <= 0f) && !GroundIs(p, biome, round))
		{
			return 1;
		}
		return 0;
	}

	internal static float Reach(float radius)
	{
		return radius * 1.75f;
	}

	private static bool Deep(Vector2 p, Heightmap.Biome biome, Heightmap.Biome beside = Heightmap.Biome.None)
	{
		if ((WorldGenerator.instance.GetBiome(p.x, p.y) & biome) == 0)
		{
			return false;
		}
		for (int i = 1; i <= 2; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				Vector2 vector = p + Dir((float)j * MathF.PI / 4f) * (20f * (float)i);
				if ((WorldGenerator.instance.GetBiome(vector.x, vector.y) & (biome | beside)) == 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool TrailSpot(Vector2 p, float floor, Heightmap.Biome only = Heightmap.Biome.None, bool deep = false)
	{
		if (p.magnitude < 10000f && (only == Heightmap.Biome.None || (WorldGenerator.instance.GetBiome(p.x, p.y) & only) != 0) && Height(p) >= floor && TrailGentle(p) && (!deep || GroundIs(p, only, 35f, Heightmap.Biome.Ocean)) && !QuestSites.NearCamp(p, 35f))
		{
			return !InLocation(p);
		}
		return false;
	}

	private static bool TrailGentle(Vector2 p)
	{
		float num = Height(p);
		float num2 = Mathf.Tan(MathF.PI / 6f) * 2f;
		if (Mathf.Abs(Height(p + new Vector2(2f, 0f)) - num) <= num2 && Mathf.Abs(Height(p - new Vector2(2f, 0f)) - num) <= num2 && Mathf.Abs(Height(p + new Vector2(0f, 2f)) - num) <= num2)
		{
			return Mathf.Abs(Height(p - new Vector2(0f, 2f)) - num) <= num2;
		}
		return false;
	}

	private static bool InLocation(Vector2 p)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return false;
		}
		Vector3 vector = new Vector3(p.x, 0f, p.y);
		Vector2s zone = ZoneSystem.GetZone(vector);
		for (int i = -2; i <= 2; i++)
		{
			for (int j = -2; j <= 2; j++)
			{
				if (instance.m_locationInstances.TryGetValue(new Vector2s(zone.x + i, zone.y + j), out var value) && value.m_location != null)
				{
					Vector3 vector2 = value.m_position - vector;
					vector2.y = 0f;
					if (vector2.magnitude < value.m_location.m_exteriorRadius)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static Vector2? TrailNext(Vector2 from, float lo, float hi, ref float heading, System.Random lot = null, Heightmap.Biome only = Heightmap.Biome.None, bool deep = false)
	{
		float num = Mathf.Min(20f, lo);
		Vector2? result = TrailTry(from, lo, hi, wade: false, onwards: true, ref heading, lot, only, deep);
		if (!result.HasValue && num < lo)
		{
			result = TrailSaid(TrailTry(from, num, lo, wade: false, onwards: false, ref heading, lot, only, deep), from, "nearer, on dry ground");
		}
		float num2 = hi;
		float num3 = hi * 2f;
		while (!result.HasValue && num2 < 20000f)
		{
			result = TrailSaid(TrailTry(from, num2, num3, wade: false, onwards: false, ref heading, lot, only, deep), from, "further, on dry ground");
			num2 = num3;
			num3 *= 2f;
		}
		if (!result.HasValue)
		{
			result = TrailSaid(TrailTry(from, num, hi, wade: true, onwards: false, ref heading, lot, only, deep), from, "in shallow water");
		}
		return result;
	}

	private static Vector2? TrailSaid(Vector2? p, Vector2 from, string how)
	{
		if (p.HasValue)
		{
			Plugin.Instance.LoggerGarden("Quest trail: no ground in the asked ring, the point lies " + Vector2.Distance(from, p.Value).ToString("F0") + " m on, " + how + ".");
		}
		return p;
	}

	private static Vector2? TrailTry(Vector2 from, float a, float b, bool wade, bool onwards, ref float heading, System.Random lot = null, Heightmap.Biome only = Heightmap.Biome.None, bool deep = false)
	{
		float floor = (wade ? (Sea - 0.3f) : (Sea + 1.5f));
		float floor2 = (wade ? (Sea - 0.3f) : (Sea + 0.6f));
		for (int i = 0; i < 300; i++)
		{
			float num = ((onwards && heading >= 0f && i < 150) ? (heading + Draw(-45f, 45f)) : Draw(0f, 360f)) * (MathF.PI / 180f);
			Vector2 vector = from + Dir(num) * Draw(a, b);
			if (TrailSpot(vector, floor, only, deep) && QuestSites.PathAbove(from, vector, floor2))
			{
				heading = Mathf.Repeat(num * 57.29578f, 360f);
				return vector;
			}
		}
		return null;
		float Draw(float lo, float hi)
		{
			if (lot == null)
			{
				return UnityEngine.Random.Range(lo, hi);
			}
			return lo + (hi - lo) * (float)lot.NextDouble();
		}
	}

	internal static void RequestExtra(QuestDef q, Vector3 origin, string tag)
	{
		string text = q.Id + "#" + tag;
		if (IsServer)
		{
			Deliver(text, FindBuilding(text, new Vector2(origin.x, origin.z), 0));
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(text);
		zPackage.Write(origin.x);
		zPackage.Write(origin.z);
		rpc.SendPackage(ZNet.instance.GetServerPeer().m_uid, zPackage);
	}

	private static void Deliver(string questId, Vector2? target)
	{
		int num = questId.IndexOf('#');
		if (num > 0)
		{
			QuestDef questDef = QuestCatalog.Get(questId.Substring(0, num));
			if (questDef != null && QuestProgress.GetState(questDef) == QuestState.Active && target.HasValue)
			{
				string text = questId.Substring(num + 1);
				bool num2 = text == "boss" && QuestProgress.Var(questDef, text) == null && QuestProgress.Step(questDef) >= 4;
				QuestProgress.SetVec(questDef, text, target.Value);
				if (num2 && Minimap.instance != null)
				{
					Minimap.instance.AddPin(new Vector3(target.Value.x, 0f, target.Value.y), Minimap.PinType.Boss, Tr.T("Bonemass"), save: true, isChecked: false, 0L);
				}
			}
			return;
		}
		QuestDef questDef2 = QuestCatalog.Get(questId);
		if (questDef2 == null || QuestProgress.GetState(questDef2) != QuestState.Active || QuestProgress.Var(questDef2, "t") != null)
		{
			return;
		}
		if (!target.HasValue)
		{
			Plugin.Instance.LoggerGarden("Quest " + questId + ": no suitable location found (asking again in half a minute).");
			QuestTrouble.NoPlace(questDef2);
			return;
		}
		wanted.Remove(questId);
		QuestProgress.SetVec(questDef2, "t", target.Value);
		Vector2 v = Offset(target.Value, questDef2.Objectives[0].Radius);
		for (int i = 0; i < questDef2.Objectives.Count; i++)
		{
			if (QuestObjectives.HasCircle(questDef2.Objectives[i]))
			{
				QuestProgress.SetVec(questDef2, "c" + i, v);
			}
		}
		QuestSites.AfterTarget(questDef2, target.Value);
	}

	internal static Vector2 Offset(Vector2 target, float radius, System.Random lot = null)
	{
		float num = radius * ((lot != null) ? (0.3f + 0.45f * (float)lot.NextDouble()) : UnityEngine.Random.Range(0.3f, 0.75f));
		return target + Dir(((lot != null) ? ((float)lot.NextDouble()) : UnityEngine.Random.value) * MathF.PI * 2f) * num;
	}

	private static long Key(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private static bool Walkable(int x, int z)
	{
		return Height(new Vector2((float)x * 32f, (float)z * 32f)) > Sea - 1f;
	}

	private static HashSet<long> LandFrom(Vector2 origin, float reach)
	{
		if (land != null && (landOrigin - origin).sqrMagnitude < 1f && landReach >= reach)
		{
			return land;
		}
		HashSet<long> hashSet = new HashSet<long>();
		Queue<Vector2Int> queue = new Queue<Vector2Int>();
		int num = Mathf.RoundToInt(origin.x / 32f);
		int num2 = Mathf.RoundToInt(origin.y / 32f);
		for (int i = 0; i <= 4; i++)
		{
			if (queue.Count != 0)
			{
				break;
			}
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					if (Mathf.Max(Mathf.Abs(j), Mathf.Abs(k)) == i && Walkable(num + j, num2 + k) && hashSet.Add(Key(num + j, num2 + k)))
					{
						queue.Enqueue(new Vector2Int(num + j, num2 + k));
					}
				}
			}
		}
		int num3 = Mathf.CeilToInt(reach / 32f);
		while (queue.Count > 0)
		{
			Vector2Int vector2Int = queue.Dequeue();
			for (int l = 0; l < 4; l++)
			{
				int num4 = vector2Int.x + l switch
				{
					1 => -1,
					0 => 1,
					_ => 0,
				};
				int num5 = vector2Int.y + l switch
				{
					3 => -1,
					2 => 1,
					_ => 0,
				};
				if ((num4 - num) * (num4 - num) + (num5 - num2) * (num5 - num2) <= num3 * num3 && !hashSet.Contains(Key(num4, num5)) && Walkable(num4, num5))
				{
					hashSet.Add(Key(num4, num5));
					queue.Enqueue(new Vector2Int(num4, num5));
				}
			}
		}
		land = hashSet;
		landOrigin = origin;
		landReach = reach;
		return hashSet;
	}

	private static bool OnLand(HashSet<long> cells, Vector2 p)
	{
		int num = Mathf.RoundToInt(p.x / 32f);
		int num2 = Mathf.RoundToInt(p.y / 32f);
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (cells.Contains(Key(num + i, num2 + j)))
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static Spec SpecOf(string questId)
	{
		switch (questId)
		{
		case "midka_q1_supplies":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "StoneHouse3", "StoneHouse4" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.BlackForest;
			spec.Land = false;
			spec.MinDist = 350f;
			spec.Pick = 4;
			return spec;
		}
		case "midka_q2_miki":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "TrollCave02" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.BlackForest;
			spec.Land = false;
			spec.MinDist = 200f;
			return spec;
		}
		case "grelka_01_lost_runes":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "Mistlands_DvergrTownEntrance1", "Mistlands_DvergrTownEntrance2" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 200f;
			spec.MaxDist = 4000f;
			spec.Pick = 3;
			return spec;
		}
		case "grelka_02_sap_collectors":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "Mistlands_Excavation1", "Mistlands_Excavation2" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 100f;
			spec.MaxDist = 4000f;
			spec.Pick = 3;
			return spec;
		}
		case "grelka_03_marble_caravan#t1":
		{
			Spec spec = new Spec();
			spec.Names = new string[3] { "Mistlands_GuardTower1_new", "Mistlands_GuardTower2_new", "Mistlands_GuardTower3_new" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 30f;
			spec.MaxDist = 6000f;
			spec.Pick = 1;
			spec.Skip = 0;
			return spec;
		}
		case "grelka_03_marble_caravan#t2":
		{
			Spec spec = new Spec();
			spec.Names = new string[3] { "Mistlands_GuardTower1_new", "Mistlands_GuardTower2_new", "Mistlands_GuardTower3_new" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 30f;
			spec.MaxDist = 6000f;
			spec.Pick = 1;
			spec.Skip = 1;
			return spec;
		}
		case "grelka_03_marble_caravan#t3":
		{
			Spec spec = new Spec();
			spec.Names = new string[3] { "Mistlands_GuardTower1_new", "Mistlands_GuardTower2_new", "Mistlands_GuardTower3_new" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 30f;
			spec.MaxDist = 6000f;
			spec.Pick = 1;
			spec.Skip = 2;
			return spec;
		}
		case "grelka_04_grandfathers_outpost":
		{
			Spec spec = new Spec();
			spec.Names = new string[3] { "Mistlands_GuardTower1_ruined_new", "Mistlands_GuardTower1_ruined_new2", "Mistlands_GuardTower3_ruined_new" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = true;
			spec.MinDist = 0f;
			spec.MaxDist = 6000f;
			spec.Pick = 3;
			return spec;
		}
		case "midka_q5_ectoplasm":
		{
			Spec spec = new Spec();
			spec.Names = new string[3] { "Crypt2", "Crypt3", "Crypt4" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.BlackForest;
			spec.Land = false;
			spec.MinDist = 200f;
			return spec;
		}
		case "encek_01_man_who_came_back":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "SunkenCrypt" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 250f;
			spec.MaxDist = 3000f;
			spec.Pick = 4;
			return spec;
		}
		case "encek_04_name_on_stone":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "SunkenCrypt" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 250f;
			spec.MaxDist = 3000f;
			spec.Pick = 4;
			return spec;
		}
		case "encek_04_name_on_stone#boss":
		case "encek_05_proof_of_worth":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "Bonemass" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 0f;
			return spec;
		}
		case "encek_02_stolen_standard":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "SwampRuin" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 300f;
			spec.MaxDist = 2000f;
			spec.Pick = 5;
			return spec;
		}
		case "mokra_02_juicy_rumor":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "SwampHut" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 300f;
			spec.MaxDist = 2500f;
			spec.Pick = 5;
			return spec;
		}
		case "mokra_03_who_slept":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "SunkenCrypt" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 250f;
			spec.MaxDist = 3000f;
			spec.Pick = 4;
			return spec;
		}
		case "mokra_04_beautiful_smell":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "SwampHut", "SwampRuin" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 300f;
			spec.MaxDist = 2500f;
			spec.Pick = 6;
			return spec;
		}
		case "mokra_05_gossip_of_the_dead":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "Grave1" };
			spec.Biome = Heightmap.Biome.Swamp;
			spec.Land = false;
			spec.MinDist = 300f;
			spec.MaxDist = 3000f;
			spec.Pick = 4;
			return spec;
		}
		case "hrothgar_02_paper_cuts_deeper":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "MountainCave02" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 150f;
			spec.MaxDist = 4000f;
			spec.Pick = 3;
			return spec;
		}
		case "ylva_03_the_words_for_calm":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "StoneTowerRuins04", "StoneTowerRuins05" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 200f;
			spec.MaxDist = 4000f;
			spec.Pick = 3;
			return spec;
		}
		case "ragnar_04_the_smell_gets_out":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "GoblinCamp" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 0f;
			spec.Pick = 1;
			return spec;
		}
		case "bjarki_01_old_cultivator":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "WoodFarm1" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 0f;
			spec.Pick = 1;
			return spec;
		}
		case "ragnar_05_book_at_the_bottom":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "TarPit" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = false;
			spec.MinDist = 0f;
			spec.Pick = 1;
			return spec;
		}
		case "tyrron_04_combat_test":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "Mistlands_DvergrTownEntrance" };
			spec.Biome = Heightmap.Biome.Mistlands;
			spec.Land = false;
			spec.MinDist = 150f;
			spec.MaxDist = 4000f;
			spec.Pick = 3;
			return spec;
		}
		case "rudy_05_hunted":
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "Crypt" };
			spec.Biome = Heightmap.Biome.BlackForest;
			spec.Land = true;
			spec.MinDist = 350f;
			spec.Pick = 3;
			return spec;
		}
		case "troldad_03_clan_remains":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "Ruin1", "Ruin2" };
			spec.Exact = true;
			spec.Biome = Heightmap.Biome.BlackForest;
			spec.Land = true;
			spec.MinDist = 450f;
			spec.Pick = 4;
			return spec;
		}
		case "troldad_04_lost_toy":
		{
			Spec spec = new Spec();
			spec.Names = new string[2] { "WoodHouse", "Ruin" };
			spec.Biome = Heightmap.Biome.Meadows;
			spec.Land = true;
			spec.MinDist = 120f;
			spec.Pick = 4;
			return spec;
		}
		default:
		{
			Spec spec = new Spec();
			spec.Names = new string[1] { "StoneHouse" };
			spec.Biome = Heightmap.Biome.None;
			spec.Land = true;
			spec.MinDist = 500f;
			return spec;
		}
		}
	}

	private static bool NotBuilding(string name)
	{
		if (name.StartsWith("IT_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("TD_", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string[] notBuildings = NotBuildings;
		foreach (string value in notBuildings)
		{
			if (name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static Vector2? CratePlace(string questId, Vector2 origin)
	{
		List<KeyValuePair<float, Vector2>> list = new List<KeyValuePair<float, Vector2>>();
		List<KeyValuePair<float, Vector2>> list2 = new List<KeyValuePair<float, Vector2>>();
		List<KeyValuePair<float, Vector2>> list3 = new List<KeyValuePair<float, Vector2>>();
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string name = value.m_location?.m_prefabName;
			if (string.IsNullOrEmpty(name))
			{
				continue;
			}
			Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
			float num = Vector2.Distance(origin, vector);
			if (num < 350f || num > 1000f)
			{
				continue;
			}
			Heightmap.Biome biome = WorldGenerator.instance.GetBiome(vector.x, vector.y);
			if (biome != Heightmap.Biome.BlackForest && biome != Heightmap.Biome.Meadows)
			{
				continue;
			}
			KeyValuePair<float, Vector2> item = new KeyValuePair<float, Vector2>(num, vector);
			if (biome == Heightmap.Biome.BlackForest && CrateHouses.Any((string n) => string.Equals(name, n, StringComparison.OrdinalIgnoreCase)))
			{
				list.Add(item);
			}
			else if (!NotBuilding(name))
			{
				if (biome == Heightmap.Biome.BlackForest)
				{
					list2.Add(item);
				}
				else
				{
					list3.Add(item);
				}
			}
		}
		List<KeyValuePair<float, Vector2>>[] array = new List<KeyValuePair<float, Vector2>>[3] { list, list2, list3 };
		string[] array2 = new string[3] { "a wrecked stone house of the Black Forest", "another building of the Black Forest", "a building of the Meadows" };
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			if (array[num2].Count != 0)
			{
				List<KeyValuePair<float, Vector2>> list4 = array[num2].OrderBy((KeyValuePair<float, Vector2> v) => v.Key).Take(4).ToList();
				KeyValuePair<float, Vector2> keyValuePair = list4[LotOf(questId).Next(list4.Count)];
				Plugin.Instance.LoggerGarden("Quest " + questId + ": the crate goes to " + array2[num2] + ", " + keyValuePair.Key.ToString("F0") + " m away (" + list.Count + " stone houses, " + list2.Count + " other Black Forest buildings, " + list3.Count + " Meadows buildings within " + 350f.ToString("F0") + "-" + 1000f.ToString("F0") + " m).");
				return keyValuePair.Value;
			}
		}
		Heightmap.Biome[] array3 = new Heightmap.Biome[2]
		{
			Heightmap.Biome.BlackForest,
			Heightmap.Biome.Meadows
		};
		for (int num3 = 0; num3 < array3.Length; num3++)
		{
			Heightmap.Biome biome2 = array3[num3];
			Vector2? result = CrateGround(questId, origin, biome2, 350f, 1000f);
			if (result.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": no building within " + 350f.ToString("F0") + "-" + 1000f.ToString("F0") + " m, the crate goes on the ground of the " + biome2.ToString() + ", " + Vector2.Distance(origin, result.Value).ToString("F0") + " m away.");
				return result;
			}
		}
		for (float num4 = 340f; num4 >= 20f; num4 -= 20f)
		{
			Vector2? result2 = CrateGround(questId, origin, Heightmap.Biome.BlackForest, num4, num4) ?? CrateGround(questId, origin, Heightmap.Biome.Meadows, num4, num4);
			if (result2.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": no building and no dry ground within " + 350f.ToString("F0") + "-" + 1000f.ToString("F0") + " m, the crate goes on the ground " + num4.ToString("F0") + " m away.");
				return result2;
			}
		}
		return null;
	}

	private static Vector2? CrateGround(string questId, Vector2 origin, Heightmap.Biome biome, float min, float max)
	{
		List<Vector2> list = new List<Vector2>();
		int num = 3;
		for (float num2 = min; num2 <= max; num2 += 25f)
		{
			int num3 = Mathf.Max(8, Mathf.CeilToInt(MathF.PI * 2f * num2 / 25f));
			for (int i = 0; i < num3; i++)
			{
				Vector2 vector = origin + Dir((float)i * 2f * MathF.PI / (float)num3) * num2;
				if (Height(vector) > Sea + 1f)
				{
					int num4 = GroundRank(vector, biome, 87.5f);
					if (num4 < num)
					{
						num = num4;
						list.Clear();
					}
					if (num4 == num && num4 < 3)
					{
						list.Add(vector);
					}
				}
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list[LotOf(questId).Next(list.Count)];
	}

	private static Vector2? LandPlace(string questId, Vector2 origin, Heightmap.Biome biome, Func<string, bool> first, float min, string what, bool deep = false, Func<string, bool> second = null)
	{
		HashSet<long> land = LandFrom(origin, 3000f);
		List<KeyValuePair<float, KeyValuePair<Vector2, int>>> list = new List<KeyValuePair<float, KeyValuePair<Vector2, int>>>();
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string text = value.m_location?.m_prefabName;
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
			float num = Vector2.Distance(origin, vector);
			if (!(num < min) && WorldGenerator.instance.GetBiome(vector.x, vector.y) == biome)
			{
				int num2 = ((!first(text)) ? ((second != null && second(text)) ? 1 : 2) : 0);
				if (num2 != 2 || !NotBuilding(text))
				{
					list.Add(new KeyValuePair<float, KeyValuePair<Vector2, int>>(num, new KeyValuePair<Vector2, int>(vector, num2)));
				}
			}
		}
		Vector2[] array;
		if (deep)
		{
			array = new Vector2[2]
			{
				new Vector2(min, 1000f),
				new Vector2(1000f, 3000f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector2 band = array[i];
				List<KeyValuePair<float, KeyValuePair<Vector2, int>>> list2 = (from e in list
					where e.Key >= band.x && e.Key <= band.y && e.Value.Value == 0 && OnLand(land, e.Value.Key) && Deep(e.Value.Key, biome)
					orderby e.Key
					select e).Take(4).ToList();
				if (list2.Count != 0)
				{
					KeyValuePair<float, KeyValuePair<Vector2, int>> keyValuePair = list2[LotOf(questId).Next(list2.Count)];
					Plugin.Instance.LoggerGarden("Quest " + questId + ": its place is " + what + " deep in the " + biome.ToString() + " (" + 40f.ToString("F0") + " m of it all round) on the quest giver's land, " + keyValuePair.Key.ToString("F0") + " m from his camp (" + band.x.ToString("F0") + "-" + band.y.ToString("F0") + " m).");
					return keyValuePair.Value.Key;
				}
			}
			Plugin.Instance.LoggerGarden("Quest " + questId + ": no " + what.Replace("a ", "") + " deep in the " + biome.ToString() + " on the quest giver's land " + min.ToString("F0") + "-" + 3000f.ToString("F0") + " m away; its place is chosen without that.");
		}
		array = new Vector2[2]
		{
			new Vector2(min, 1000f),
			new Vector2(1000f, 3000f)
		};
		int[] array2;
		for (int i = 0; i < array.Length; i++)
		{
			Vector2 band2 = array[i];
			array2 = new int[3] { 0, 1, 2 };
			foreach (int rank in array2)
			{
				List<KeyValuePair<float, KeyValuePair<Vector2, int>>> list3 = (from e in list
					where e.Key >= band2.x && e.Key <= band2.y && e.Value.Value == rank && OnLand(land, e.Value.Key)
					orderby e.Key
					select e).Take(4).ToList();
				if (list3.Count != 0)
				{
					KeyValuePair<float, KeyValuePair<Vector2, int>> keyValuePair2 = list3[LotOf(questId).Next(list3.Count)];
					Plugin.Instance.LoggerGarden("Quest " + questId + ": its place is " + ((rank < 2) ? what : "another building") + " of the " + biome.ToString() + " on the quest giver's land, " + keyValuePair2.Key.ToString("F0") + " m from his camp (" + band2.x.ToString("F0") + "-" + band2.y.ToString("F0") + " m).");
					return keyValuePair2.Value.Key;
				}
			}
			Vector2? result = LandGround(questId, origin, biome, land, band2.x, band2.y);
			if (result.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": no building of the " + biome.ToString() + " on the quest giver's land " + band2.x.ToString("F0") + "-" + band2.y.ToString("F0") + " m away, its place is open ground of the " + biome.ToString() + " " + Vector2.Distance(origin, result.Value).ToString("F0") + " m from his camp.");
				return result;
			}
		}
		array2 = new int[3] { 0, 1, 2 };
		foreach (int rank2 in array2)
		{
			List<KeyValuePair<float, KeyValuePair<Vector2, int>>> list4 = (from e in list
				where e.Value.Value == rank2
				orderby e.Key
				select e).Take(1).ToList();
			if (list4.Count != 0)
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": nothing of the " + biome.ToString() + " on the quest giver's own land, its place is " + ((rank2 < 2) ? what : "another building") + " " + list4[0].Key.ToString("F0") + " m away, not on his land (it may need a boat).");
				return list4[0].Value.Key;
			}
		}
		for (float num4 = min - 10f; num4 >= 20f; num4 -= 20f)
		{
			Vector2? result2 = LandGround(questId, origin, biome, null, num4, num4);
			if (result2.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + questId + ": no place of the " + biome.ToString() + " from " + min.ToString("F0") + " m on, its place is ground of the " + biome.ToString() + " " + num4.ToString("F0") + " m from the quest giver's camp.");
				return result2;
			}
		}
		return null;
	}

	private static Vector2? LandGround(string questId, Vector2 origin, Heightmap.Biome biome, HashSet<long> land, float min, float max)
	{
		List<Vector2> list = new List<Vector2>();
		int num = 3;
		for (float num2 = min; num2 <= max; num2 += 25f)
		{
			int num3 = Mathf.Max(8, Mathf.CeilToInt(MathF.PI * 2f * num2 / 25f));
			for (int i = 0; i < num3; i++)
			{
				Vector2 vector = origin + Dir((float)i * 2f * MathF.PI / (float)num3) * num2;
				if (Height(vector) > Sea + 1f && (land == null || OnLand(land, vector)))
				{
					int num4 = GroundRank(vector, biome, 87.5f);
					if (num4 < num)
					{
						num = num4;
						list.Clear();
					}
					if (num4 == num && num4 < 3)
					{
						list.Add(vector);
					}
				}
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list[LotOf(questId).Next(list.Count)];
	}

	internal static Vector2 FromGiver(string traderId, Vector2 origin)
	{
		if (!ItBridge.TryTraderPosition(traderId, out var position))
		{
			return origin;
		}
		return new Vector2(position.x, position.z);
	}

	internal static System.Random LotOf(string questId)
	{
		long num = ((ZNet.instance != null) ? ZNet.instance.GetWorldUID() : 0);
		return new System.Random((int)(num ^ (num >> 32)) ^ questId.GetStableHashCode());
	}

	internal static bool HasOwnPlace(string questId)
	{
		switch (questId)
		{
		default:
			return MokraPlace(questId);
		case "rudy_05_hunted":
		case "grimvald_q1_recipe":
		case "midka_q1_supplies":
		case "midka_q2_miki":
		case "midka_q5_ectoplasm":
		case "troldad_03_clan_remains":
		case "troldad_04_lost_toy":
		case "encek_01_man_who_came_back":
		case "encek_02_stolen_standard":
		case "encek_04_name_on_stone":
			return true;
		}
	}

	private static bool MokraPlace(string questId)
	{
		switch (questId)
		{
		default:
			return questId == "mokra_05_gossip_of_the_dead";
		case "mokra_02_juicy_rumor":
		case "mokra_03_who_slept":
		case "mokra_04_beautiful_smell":
			return true;
		}
	}

	internal static string OwnPlaceLack(string questId)
	{
		if (!MokraPlace(questId))
		{
			switch (questId)
			{
			default:
				return "no dry ground of the Black Forest or the Meadows";
			case "midka_q5_ectoplasm":
			case "rudy_05_hunted":
				return "no burial chamber (Crypt2/Crypt3/Crypt4) stands in the Black Forest";
			case "midka_q2_miki":
				return "no troll cave (TrollCave02) stands in the Black Forest";
			case "troldad_03_clan_remains":
				return "no ruin, no other building and no dry ground of the Black Forest";
			case "troldad_04_lost_toy":
				return "no wooden house, no other building and no dry ground of the Meadows";
			case "grimvald_q1_recipe":
				return "no tower, no other building and no dry ground of the Black Forest";
			case "encek_02_stolen_standard":
				return "no stone ruin stands in the Swamp";
			case "encek_01_man_who_came_back":
			case "encek_04_name_on_stone":
				return "no sunken crypt stands in the Swamp";
			}
		}
		return "no " + string.Join(" or ", SpecOf(questId).Names) + " stands in the Swamp";
	}

	internal static Vector2? OwnPlace(string questId, out bool known)
	{
		known = false;
		if (!ZoneSystem.instance || WorldGenerator.instance == null || !ItBridge.TryTraderPosition(questId.StartsWith("rudy", StringComparison.Ordinal) ? "rudy_warg" : (questId.StartsWith("troldad", StringComparison.Ordinal) ? "troldad" : (questId.StartsWith("grimvald", StringComparison.Ordinal) ? "grimvald" : (questId.StartsWith("encek", StringComparison.Ordinal) ? "encek" : (questId.StartsWith("mokra", StringComparison.Ordinal) ? "mokra_dzika" : "midka")))), out var position))
		{
			return null;
		}
		known = true;
		return FindBuilding(questId, new Vector2(position.x, position.z), 0);
	}

	private static Vector2? DungeonPlace(string questId, string[] names, string what, Vector2 origin, int skip)
	{
		HashSet<Vector2s> hashSet = GeneratedZones?.GetValue(ZoneSystem.instance) as HashSet<Vector2s>;
		List<KeyValuePair<float, Vector2>> list = new List<KeyValuePair<float, Vector2>>();
		List<KeyValuePair<float, Vector2>> list2 = new List<KeyValuePair<float, Vector2>>();
		int num = 0;
		int num2 = 0;
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> locationInstance in ZoneSystem.instance.m_locationInstances)
		{
			ZoneSystem.LocationInstance value = locationInstance.Value;
			string name = value.m_location?.m_prefabName;
			if (name == null || !names.Any((string n) => string.Equals(name, n, StringComparison.OrdinalIgnoreCase)))
			{
				continue;
			}
			Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
			if (WorldGenerator.instance.GetBiome(vector.x, vector.y) == Heightmap.Biome.BlackForest)
			{
				num++;
				if (!value.m_placed && hashSet != null && hashSet.Contains(locationInstance.Key))
				{
					num2++;
					continue;
				}
				float num3 = Vector2.Distance(origin, vector);
				((num3 >= 200f) ? list : list2).Add(new KeyValuePair<float, Vector2>(num3, vector));
			}
		}
		List<KeyValuePair<float, Vector2>> list3 = list.OrderBy((KeyValuePair<float, Vector2> v) => v.Key).Concat(list2.OrderByDescending((KeyValuePair<float, Vector2> v) => v.Key)).ToList();
		dungeonsGone.TryGetValue(questId, out var value2);
		if (skip > value2)
		{
			value2 = skip;
			dungeonsGone[questId] = value2;
		}
		Plugin.Instance.LoggerGarden("Quest " + questId + ": " + num + " " + what + " in the Black Forest of this world, " + num2 + " never built, " + list.Count + " at " + 200f.ToString("F0") + " m or more from the quest giver, " + list2.Count + " nearer; " + value2 + " found gone" + ((value2 < list3.Count) ? (", the dungeon is " + list3[value2].Key.ToString("F0") + " m away.") : ": none is left."));
		if (value2 >= list3.Count)
		{
			return null;
		}
		return list3[value2].Value;
	}

	private static Vector2? EncekPlace(string questId, Vector2 origin, int skip)
	{
		Spec spec = SpecOf(questId);
		bool flag = Enumerable.Contains(spec.Names, "SunkenCrypt");
		HashSet<Vector2s> hashSet = GeneratedZones?.GetValue(ZoneSystem.instance) as HashSet<Vector2s>;
		List<KeyValuePair<float, Vector2>> list = new List<KeyValuePair<float, Vector2>>();
		int num = 0;
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> locationInstance in ZoneSystem.instance.m_locationInstances)
		{
			ZoneSystem.LocationInstance value = locationInstance.Value;
			string name = value.m_location?.m_prefabName;
			if (name == null || !spec.Names.Any((string n) => name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0))
			{
				continue;
			}
			Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
			if (spec.Biome == Heightmap.Biome.None || WorldGenerator.instance.GetBiome(vector.x, vector.y) == spec.Biome)
			{
				if (flag && !value.m_placed && hashSet != null && hashSet.Contains(locationInstance.Key))
				{
					num++;
				}
				else
				{
					list.Add(new KeyValuePair<float, Vector2>(Vector2.Distance(origin, vector), vector));
				}
			}
		}
		List<KeyValuePair<float, Vector2>> source = (from v in list
			orderby v.Key, v.Value.x, v.Value.y
			select v).ToList();
		List<KeyValuePair<float, Vector2>> pool = source.Where((KeyValuePair<float, Vector2> v) => v.Key >= spec.MinDist && v.Key <= spec.MaxDist).Take(spec.Pick).ToList();
		System.Random random = LotOf(questId);
		for (int num2 = pool.Count - 1; num2 > 0; num2--)
		{
			int index = random.Next(num2 + 1);
			KeyValuePair<float, Vector2> value2 = pool[num2];
			pool[num2] = pool[index];
			pool[index] = value2;
		}
		List<KeyValuePair<float, Vector2>> list2 = pool.Concat(from v in source
			where !pool.Contains(v)
			orderby (v.Key < spec.MinDist) ? 1 : 0, Mathf.Abs(v.Key - spec.MinDist)
			select v).ToList();
		int value3 = 0;
		if (flag)
		{
			dungeonsGone.TryGetValue(questId, out value3);
			if (skip > value3)
			{
				value3 = skip;
				dungeonsGone[questId] = value3;
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + questId + ": " + list.Count + " matching places in the world, " + num + " never built, " + pool.Count + " in range; " + value3 + " found gone.");
		if (value3 >= list2.Count)
		{
			return null;
		}
		return list2[value3].Value;
	}

	private static Vector2? FindBuilding(string questId, Vector2 origin, int skip)
	{
		if (!ZoneSystem.instance || WorldGenerator.instance == null)
		{
			return null;
		}
		switch (questId)
		{
		case "encek_01_man_who_came_back":
		case "encek_02_stolen_standard":
		case "encek_04_name_on_stone":
			return EncekPlace(questId, FromGiver("encek", origin), skip);
		default:
			if (MokraPlace(questId))
			{
				return EncekPlace(questId, FromGiver("mokra_dzika", origin), skip);
			}
			switch (questId)
			{
			case "midka_q1_supplies":
				return CratePlace(questId, FromGiver("midka", origin));
			case "grimvald_q1_recipe":
				return LandPlace(questId, FromGiver("grimvald", origin), Heightmap.Biome.BlackForest, (string n) => string.Equals(n, "StoneTowerRuins03", StringComparison.OrdinalIgnoreCase), 300f, "a tower", deep: false, (string n) => SkeletonTowers.Any((string r) => string.Equals(n, r, StringComparison.OrdinalIgnoreCase)));
			case "troldad_03_clan_remains":
				return LandPlace(questId, FromGiver("troldad", origin), Heightmap.Biome.BlackForest, (string n) => ClanRuins.Any((string r) => string.Equals(n, r, StringComparison.OrdinalIgnoreCase)), 450f, "a ruin", deep: true);
			case "troldad_04_lost_toy":
				return LandPlace(questId, FromGiver("troldad", origin), Heightmap.Biome.Meadows, (string n) => n.StartsWith("WoodHouse", StringComparison.OrdinalIgnoreCase), 120f, "a wooden house");
			case "midka_q2_miki":
				return DungeonPlace(questId, TrollCaves, "troll caves", FromGiver("midka", origin), skip);
			case "midka_q5_ectoplasm":
				return DungeonPlace(questId, Crypts, "burial chambers", FromGiver("midka", origin), skip);
			case "rudy_05_hunted":
				return DungeonPlace(questId, Crypts, "burial chambers", FromGiver("rudy_warg", origin), skip);
			default:
			{
				Spec spec = SpecOf(questId);
				Spec fallback = spec.Fallback;
				bool flag = spec.Land || (fallback?.Land ?? false);
				bool[] array = new bool[2] { true, false };
				foreach (bool flag2 in array)
				{
					if (!flag2 && !flag)
					{
						break;
					}
					Vector2? result = FindIn(questId, spec, origin, strict: true, flag2) ?? ((fallback != null) ? FindIn(questId + " (fallback)", fallback, origin, strict: true, flag2) : ((Vector2?)null)) ?? FindIn(questId, spec, origin, strict: false, flag2) ?? ((fallback != null) ? FindIn(questId + " (fallback)", fallback, origin, strict: false, flag2) : ((Vector2?)null));
					if (result.HasValue)
					{
						if (!flag2)
						{
							Plugin.Instance.LoggerGarden("Quest " + questId + ": nothing on the quest giver's own land, the place lies across water.");
						}
						return result;
					}
				}
				return null;
			}
			}
		}
	}

	private static Vector2? FindIn(string questId, Spec spec, Vector2 origin, bool strict, bool byLand)
	{
		List<KeyValuePair<float, Vector2>> list = new List<KeyValuePair<float, Vector2>>();
		int num = 0;
		HashSet<long> hashSet = ((spec.Land & byLand) ? LandFrom(origin, Mathf.Min(spec.MaxDist, 3000f)) : null);
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string name = value.m_location?.m_prefabName;
			if (name != null && spec.Names.Any((string n) => (!spec.Exact) ? (name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) : string.Equals(name, n, StringComparison.OrdinalIgnoreCase)))
			{
				num++;
				Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
				if ((spec.Biome == Heightmap.Biome.None || WorldGenerator.instance.GetBiome(vector.x, vector.y) == spec.Biome) && (hashSet == null || OnLand(hashSet, vector)))
				{
					list.Add(new KeyValuePair<float, Vector2>(Vector2.Distance(origin, vector), vector));
				}
			}
		}
		List<KeyValuePair<float, Vector2>> list2 = (from v in list
			where v.Key >= spec.MinDist && v.Key <= spec.MaxDist
			orderby v.Key
			select v).Skip(spec.Skip).Take(spec.Pick).ToList();
		Plugin.Instance.LoggerGarden("Quest " + questId + ": " + num + " matching locations in the world (" + string.Join("/", spec.Names) + "), " + list.Count + " usable" + ((hashSet != null) ? (" on the quest giver's land (" + hashSet.Count + " cells)") : (spec.Land ? " across water" : "")) + ", " + list2.Count + " in range.");
		if (list2.Count > 0)
		{
			return list2[UnityEngine.Random.Range(0, list2.Count)].Value;
		}
		if (strict)
		{
			return null;
		}
		return ((IEnumerable<KeyValuePair<float, Vector2>>)(from v in list
			orderby (v.Key < spec.MinDist) ? 1 : 0, Mathf.Abs(v.Key - spec.MinDist)
			select v)).Select((Func<KeyValuePair<float, Vector2>, Vector2?>)((KeyValuePair<float, Vector2> v) => v.Value)).FirstOrDefault();
	}

	internal static List<Vector2> FindNearestN(string[] names, Heightmap.Biome biome, Vector2 origin, int count, float minDist, float maxDist)
	{
		List<Vector2> list = new List<Vector2>();
		if (!ZoneSystem.instance || WorldGenerator.instance == null)
		{
			return list;
		}
		List<KeyValuePair<float, Vector2>> list2 = new List<KeyValuePair<float, Vector2>>();
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string name = value.m_location?.m_prefabName;
			if (name == null || !names.Any((string n) => string.Equals(name, n, StringComparison.OrdinalIgnoreCase)))
			{
				continue;
			}
			Vector2 vector = new Vector2(value.m_position.x, value.m_position.z);
			if (biome == Heightmap.Biome.None || WorldGenerator.instance.GetBiome(vector.x, vector.y) == biome)
			{
				float num = Vector2.Distance(origin, vector);
				if (!(num < minDist) && !(num > maxDist))
				{
					list2.Add(new KeyValuePair<float, Vector2>(num, vector));
				}
			}
		}
		foreach (KeyValuePair<float, Vector2> item in list2.OrderBy((KeyValuePair<float, Vector2> v) => v.Key).Take(count))
		{
			list.Add(item.Value);
		}
		return list;
	}

	private static float ShoreDistance(Vector2 p, float cap)
	{
		float num = cap;
		for (int i = 0; i < 16; i++)
		{
			Vector2 vector = Dir((float)i * MathF.PI / 8f);
			for (float num2 = 25f; num2 < num; num2 += 25f)
			{
				if (Height(p + vector * num2) >= Sea)
				{
					num = num2;
					break;
				}
			}
		}
		return num;
	}

	internal static Vector2? FindWater(Vector2 from, float minR, float maxR, float shoreMin, float shoreMax, System.Random lot = null, Func<Vector2, bool> free = null)
	{
		if (WorldGenerator.instance == null)
		{
			return null;
		}
		for (int i = 0; i < 900; i++)
		{
			float num = ((lot == null) ? UnityEngine.Random.value : ((float)lot.NextDouble()));
			float num2 = ((lot == null) ? UnityEngine.Random.Range(minR, maxR) : (minR + (float)lot.NextDouble() * (maxR - minR)));
			Vector2 vector = from + Dir(num * MathF.PI * 2f) * num2;
			if (!(vector.magnitude > 9000f) && !(Height(vector) > Sea - 3f) && WorldGenerator.instance.GetBiome(vector.x, vector.y) == Heightmap.Biome.Ocean && (free == null || free(vector)))
			{
				float num3 = ShoreDistance(vector, shoreMax + 50f);
				if (num3 >= shoreMin && num3 <= shoreMax)
				{
					return vector;
				}
			}
		}
		return null;
	}
}
