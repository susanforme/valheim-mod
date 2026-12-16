using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestSites
{
	private const float Dt = 0.25f;

	private static readonly Dictionary<string, GameObject> things = new Dictionary<string, GameObject>();

	private static readonly Dictionary<long, Vector3> dryKnown = new Dictionary<long, Vector3>();

	private static object dryWorld;

	private const float SummitNear = 200f;

	private const float SummitFar = 1500f;

	private const float SummitRead = 24f;

	private const float SummitStride = 48f;

	private const float RockNear = 40f;

	private const float RockFar = 60f;

	private const float RockFlatRound = 3f;

	private const float RockFlat = 1f;

	private static readonly MethodInfo MonsterTarget = AccessTools.Method(typeof(MonsterAI), "SetTarget", new Type[1] { typeof(Character) });

	internal const float HomeOff = 3f;

	private const float HomeWallMin = 1.5f;

	private const float HomeWallMax = 5f;

	private const float HomeApart = 4f;

	private const float HomeClear = 1.2f;

	private const float HomeBare = 10f;

	private const float HomeReach = 16f;

	private const float HomeWait = 10f;

	private static float homeSince = -1f;

	private static readonly float[] TrailNearFar = new float[5] { 0.7f, 1.3f, 0.5f, 1.6f, 2f };

	internal static readonly string[] RudySites = new string[2] { "rudy_02_broken_trail", "rudy_03_bait" };

	private static bool checkedEntry;

	private static readonly HashSet<string> onFloor = new HashSet<string> { "mokra_02_juicy_rumor" };

	private static readonly Dictionary<string, float> floorWait = new Dictionary<string, float>();

	private static readonly Dictionary<string, Vector3> floorless = new Dictionary<string, Vector3>();

	internal const float FloorWait = 10f;

	internal const float LaidLook = 0.25f;

	private const float FloorFell = 0.7f;

	private static float floorGoneSince = -1f;

	private static float floorLooked;

	internal const float FoundWithin = 20f;

	private const float HomePlace = 5f;

	private static readonly HashSet<int> homeLit = new HashSet<int>();

	private const float TraceHelp = 20f;

	private const float TracePulse = 60f;

	private const float TraceSteep = 30f;

	internal const float MarkRadius = 1f;

	private const float PulseRange = 40f;

	private static readonly Dictionary<string, float> traceIn = new Dictionary<string, float>();

	private static float nextPulse;

	private static readonly Color PulseTint = new Color(1f, 0.82f, 0.45f);

	private const float StagOn = 50f;

	private static readonly Dictionary<string, float> rockSeen = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> furnaceSeen = new Dictionary<string, float>();

	private static readonly string[][] BarrelWavesOf = new string[3][]
	{
		new string[1] { "Serpent" },
		new string[2] { "Serpent", "IT_SeaDragon" },
		new string[2] { "IT_Bilewyrm", "IT_SeaDragon" }
	};

	private const float ExposedTar = 0.35f;

	private const float WantedTar = 0.45f;

	private static LiquidVolume tarCache;

	private static float tarCacheAt = -100f;

	internal const float AnyKillReach = 80f;

	private const float AnyShort = 5f;

	private const float AnyEvery = 20f;

	private static readonly Dictionary<string, float> anyShortSince = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> anyNext = new Dictionary<string, float>();

	private static readonly Dictionary<string, List<GameObject>> extras = new Dictionary<string, List<GameObject>>();

	private static readonly List<KeyValuePair<float, Vector3>> walkUsed = new List<KeyValuePair<float, Vector3>>();

	private const float ClanKeep = 10f;

	private static readonly Dictionary<Pathfinding.AgentType, List<Vector3>> attackPool = new Dictionary<Pathfinding.AgentType, List<Vector3>>();

	private static readonly List<Vector3> attackUsed = new List<Vector3>();

	private static float notesWait = -1f;

	private static float nextSiteTry;

	private static float notesNext;

	private static readonly Dictionary<string, float> houseSeen = new Dictionary<string, float>();

	private const string ParchmentQuest = "ylva_03_the_words_for_calm";

	private const float OpenNear = 8f;

	private const float OpenFar = 20f;

	private const float OpenRoom = 1f;

	private const float OpenSteep = 25f;

	private static readonly HashSet<string> dwarfLogged = new HashSet<string>();

	private static readonly Dictionary<string, Vector3> dwarfSpots = new Dictionary<string, Vector3>();

	private static EnvSetup fogBase;

	private static readonly string sessionId = Guid.NewGuid().ToString("N");

	private static float nextRootScan;

	private static readonly Dictionary<string, Vector3> caravanSpots = new Dictionary<string, Vector3>();

	private static readonly Dictionary<string, float> caravanYaw = new Dictionary<string, float>();

	private static readonly HashSet<string> caravanSharedTold = new HashSet<string>();

	private static readonly Dictionary<string, float> ruinWait = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> campSnapped = new Dictionary<string, float>();

	private static readonly Dictionary<string, int> campChecks = new Dictionary<string, int>();

	private const float FireAhead = 6.5f;

	private static readonly string[] SeaWaves = new string[3]
	{
		Tr.N("Serpent"),
		"IT_SeaDragon",
		"IT_Bilewyrm"
	};

	private static readonly Dictionary<string, int> decorBuilt = new Dictionary<string, int>();

	private static Player decorFor;

	private static readonly Dictionary<string, KeyValuePair<string, int>> sceneryNames = new Dictionary<string, KeyValuePair<string, int>>();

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

	private static int Int(QuestDef q, string key)
	{
		int.TryParse(QuestProgress.Var(q, key), out var result);
		return result;
	}

	private static float Float(QuestDef q, string key)
	{
		float.TryParse(QuestProgress.Var(q, key), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
		return result;
	}

	private static Vector3 Ground(Vector2 p)
	{
		return new Vector3(p.x, ZoneSystem.instance ? ZoneSystem.instance.GetGroundHeight(new Vector3(p.x, 0f, p.y)) : 0f, p.y);
	}

	private static Vector3 Ground(Vector3 p)
	{
		return new Vector3(p.x, ZoneSystem.instance.GetGroundHeight(p), p.z);
	}

	internal static Vector3 Dry(Vector3 p)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return p;
		}
		if (dryWorld != instance)
		{
			dryKnown.Clear();
			dryWorld = instance;
		}
		long key = ((long)Mathf.RoundToInt(p.x * 2f) << 32) ^ (uint)Mathf.RoundToInt(p.z * 2f);
		if (dryKnown.TryGetValue(key, out var value))
		{
			return value;
		}
		bool flag = (bool)ZNetScene.instance && ZNetScene.instance.IsAreaReady(p);
		Vector3 vector = FindDry(p, instance, flag);
		if (flag)
		{
			dryKnown[key] = vector;
			if ((vector - p).sqrMagnitude > 1f)
			{
				Plugin.Instance.LoggerGarden("Quest object moved from " + p.ToString("F1") + " to " + vector.ToString("F1") + " (" + QuestObjectives.Flat(vector, p).ToString("F0") + " m): the first spot was under water or blocked.");
			}
		}
		return vector;
	}

	private static Vector3 FindDry(Vector3 p, ZoneSystem zs, bool solids, float steep = 90f)
	{
		bool found;
		return FindDry(p, zs, solids, steep, null, 0f, out found);
	}

	private static Vector3 FindDry(Vector3 p, ZoneSystem zs, bool solids, float steep, Vector2? ring, float reach, out bool found)
	{
		found = true;
		float num = Sea + 0.45f;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		float rise = ((steep >= 90f) ? float.MaxValue : Mathf.Tan(steep * (MathF.PI / 180f)));
		float groundHeight = zs.GetGroundHeight(p);
		if (groundHeight >= num && In(p.x, p.z) && Free(p.x, groundHeight, p.z) && Gentle(p.x, groundHeight, p.z))
		{
			return p;
		}
		for (int i = 0; i < 3; i++)
		{
			for (float num2 = 2f; num2 <= 40f; num2 += 2f)
			{
				for (int j = 0; j < 16; j++)
				{
					float f = (float)j / 16f * MathF.PI * 2f;
					Vector3 p2 = new Vector3(p.x + Mathf.Cos(f) * num2, 0f, p.z + Mathf.Sin(f) * num2);
					float groundHeight2 = zs.GetGroundHeight(p2);
					if (groundHeight2 >= num && In(p2.x, p2.z) && (i >= 1 || Free(p2.x, groundHeight2, p2.z)) && (i == 2 || Gentle(p2.x, groundHeight2, p2.z)))
					{
						found = i == 0;
						return new Vector3(p2.x, groundHeight2, p2.z);
					}
				}
			}
		}
		found = false;
		if (!In(p.x, p.z))
		{
			p = new Vector3(ring.Value.x, p.y, ring.Value.y);
		}
		return new Vector3(p.x, Mathf.Max(p.y, Sea + 0.05f), p.z);
		bool Free(float x, float h, float z)
		{
			if (solids)
			{
				return !Physics.CheckSphere(new Vector3(x, h + 1.1f, z), 0.8f, mask, QueryTriggerInteraction.Ignore);
			}
			return true;
		}
		bool Gentle(float x, float h, float z)
		{
			if (steep >= 90f)
			{
				return true;
			}
			for (int k = 0; k < 4; k++)
			{
				if (Mathf.Abs(zs.GetGroundHeight(new Vector3(x + k switch
				{
					1 => -1f,
					0 => 1f,
					_ => 0f,
				}, 0f, z + k switch
				{
					3 => -1f,
					2 => 1f,
					_ => 0f,
				})) - h) > rise)
				{
					return false;
				}
			}
			return true;
		}
		bool In(float x, float z)
		{
			if (ring.HasValue)
			{
				return Vector2.Distance(ring.Value, new Vector2(x, z)) <= reach;
			}
			return true;
		}
	}

	private static Heightmap.Biome ParseBiome(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			return (Heightmap.Biome)Enum.Parse(typeof(Heightmap.Biome), name);
		}
		return Heightmap.Biome.None;
	}

	internal static bool IsLand(Vector2 p, Heightmap.Biome biome, float round = 0f, int rank = 1)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		if (biome != Heightmap.Biome.None && QuestFind.GroundRank(p, biome, round) > rank)
		{
			return false;
		}
		return instance.GetHeight(p.x, p.y) >= Sea + 1.5f;
	}

	internal static bool PathDry(Vector2 a, Vector2 b)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		int num = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 8f));
		for (int i = 0; i <= num; i++)
		{
			Vector2 vector = Vector2.Lerp(a, b, (float)i / (float)num);
			if (instance.GetHeight(vector.x, vector.y) < Sea + 0.6f)
			{
				return false;
			}
		}
		return true;
	}

	internal static bool PathAbove(Vector2 a, Vector2 b, float floor)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		int num = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 8f));
		for (int i = 0; i <= num; i++)
		{
			Vector2 vector = Vector2.Lerp(a, b, (float)i / (float)num);
			if (instance.GetHeight(vector.x, vector.y) < floor)
			{
				return false;
			}
		}
		return true;
	}

	private static bool FlatEnough(Vector2 p, float radius, float maxDelta)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return true;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		for (int i = 0; i < 9; i++)
		{
			Vector2 vector = ((i == 0) ? p : (p + new Vector2(Mathf.Cos((float)i * MathF.PI / 4f), Mathf.Sin((float)i * MathF.PI / 4f)) * radius));
			float height = instance.GetHeight(vector.x, vector.y);
			num = Mathf.Min(num, height);
			num2 = Mathf.Max(num2, height);
		}
		return num2 - num <= maxDelta;
	}

	private static float Peak(Vector2 p, Vector2 from)
	{
		WorldGenerator instance = WorldGenerator.instance;
		float num = Vector2.Distance(p, from);
		if (num < 200f || num > 1500f || p.magnitude > 9500f || instance.GetBiome(p.x, p.y) != Heightmap.Biome.Mountain)
		{
			return float.MinValue;
		}
		return instance.GetHeight(p.x, p.y);
	}

	internal static Vector2 Climb(Vector2 p, Vector2 from)
	{
		float num = Peak(p, from);
		for (int i = 0; i < 80; i++)
		{
			Vector2 vector = p;
			float num2 = num;
			for (float num3 = -48f; num3 <= 48f; num3 += 4f)
			{
				for (float num4 = -48f; num4 <= 48f; num4 += 4f)
				{
					Vector2 vector2 = p + new Vector2(num3, num4);
					float num5 = Peak(vector2, from);
					if (num5 > num2)
					{
						num2 = num5;
						vector = vector2;
					}
				}
			}
			if (num2 <= num)
			{
				break;
			}
			p = vector;
			num = num2;
		}
		for (float num6 = 2f; num6 >= 0.5f; num6 *= 0.5f)
		{
			for (int j = 0; j < 20; j++)
			{
				Vector2 vector3 = p;
				float num7 = num;
				for (int k = -1; k <= 1; k++)
				{
					for (int l = -1; l <= 1; l++)
					{
						Vector2 vector4 = p + new Vector2((float)k * num6, (float)l * num6);
						float num8 = Peak(vector4, from);
						if (num8 > num7)
						{
							num7 = num8;
							vector3 = vector4;
						}
					}
				}
				if (num7 <= num)
				{
					break;
				}
				p = vector3;
				num = num7;
			}
		}
		return p;
	}

	internal static Vector2? Summit(Vector2 from)
	{
		if (WorldGenerator.instance == null)
		{
			return null;
		}
		List<KeyValuePair<float, Vector2>> list = new List<KeyValuePair<float, Vector2>>();
		for (float num = -1500f; num <= 1500f; num += 24f)
		{
			for (float num2 = -1500f; num2 <= 1500f; num2 += 24f)
			{
				Vector2 vector = from + new Vector2(num, num2);
				float num3 = Peak(vector, from);
				if (num3 > float.MinValue)
				{
					list.Add(new KeyValuePair<float, Vector2>(num3, vector));
				}
			}
		}
		list.Sort((KeyValuePair<float, Vector2> a, KeyValuePair<float, Vector2> b) => b.Key.CompareTo(a.Key));
		List<Vector2> list2 = new List<Vector2>();
		Vector2? result = null;
		float num4 = float.MinValue;
		foreach (KeyValuePair<float, Vector2> s in list)
		{
			if (list2.Count >= 12)
			{
				break;
			}
			if (!list2.Exists((Vector2 t) => Vector2.Distance(t, s.Value) < 48f))
			{
				list2.Add(s.Value);
				Vector2 vector2 = Climb(s.Value, from);
				float num5 = Peak(vector2, from);
				if (num5 > num4)
				{
					num4 = num5;
					result = vector2;
				}
			}
		}
		return result;
	}

	internal static void PutAltar(QuestDef q, Vector2 from, Vector2 at)
	{
		ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": the old altar is " + Vector2.Distance(from, at).ToString("F0") + " m from her, on the summit at " + at.x.ToString("F0") + ", " + at.y.ToString("F0") + ", height " + WorldGenerator.instance.GetHeight(at.x, at.y).ToString("F0") + ".");
		QuestProgress.SetVec(q, "t", at);
		QuestProgress.SetVec(q, "site", at);
		QuestProgress.SetVec(q, "c0", QuestFind.Offset(at, q.Objectives[0].Radius));
		QuestProgress.SetVar(q, "peak", "1");
	}

	private static float Spread(Vector2 p, float radius)
	{
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return 0f;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		for (int i = 0; i < 9; i++)
		{
			Vector2 vector = ((i == 0) ? p : (p + new Vector2(Mathf.Cos((float)i * MathF.PI / 4f), Mathf.Sin((float)i * MathF.PI / 4f)) * radius));
			float height = instance.GetHeight(vector.x, vector.y);
			num = Mathf.Min(num, height);
			num2 = Mathf.Max(num2, height);
		}
		return num2 - num;
	}

	private static Vector2? FindLand(Vector2 from, float minR, float maxR, Heightmap.Biome biome, bool dry = true, System.Random lot = null, Func<Vector2, bool> ok = null, float round = 0f)
	{
		int[][] array;
		if (biome != Heightmap.Biome.None)
		{
			array = ((!(round > 0f)) ? new int[2][]
			{
				new int[1] { 1 },
				new int[1] { 2 }
			} : new int[2][]
			{
				new int[2] { 0, 1 },
				new int[1] { 2 }
			});
		}
		else
		{
			array = new int[1][] { new int[1] { 1 } };
		}
		foreach (int[] array2 in array)
		{
			for (int j = 0; j < 2; j++)
			{
				float[] array3 = new float[4] { 1f, 2f, 4f, 8f };
				for (int k = 0; k < array3.Length; k++)
				{
					float num = array3[k];
					float num2 = ((num > 1f) ? (minR * 0.5f) : minR);
					float num3 = maxR * num;
					int[] array4 = array2;
					foreach (int num4 in array4)
					{
						for (int m = 0; m < 900; m++)
						{
							float f = Draw() * MathF.PI * 2f;
							Vector2 vector = from + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * (num2 + (num3 - num2) * Draw());
							if (vector.magnitude < 9000f && IsLand(vector, biome, round, num4) && (ok == null || ok(vector)) && (j == 1 || !dry || PathDry(from, vector)))
							{
								if (num > 1f || j == 1 || num4 == 2 || (num4 == 1 && round > 0f))
								{
									Plugin.Instance.LoggerGarden("Quest: land of the biome found at " + Vector2.Distance(from, vector).ToString("F0") + " m (search widened x" + num + ((j == 1) ? ", not dry all the way" : "") + ((num4 == 2) ? (", on the biome's edge: no zone of the " + biome.ToString() + " was found") : ((num4 == 1 && round > 0f) ? ", its circle reaches another biome's zone" : "")) + ").");
								}
								return vector;
							}
						}
					}
				}
			}
		}
		return null;
		float Draw()
		{
			if (lot == null)
			{
				return UnityEngine.Random.value;
			}
			return (float)lot.NextDouble();
		}
	}

	internal static bool NearCamp(Vector2 p, float r)
	{
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (!trader.IsLegendary && ItBridge.TryTraderPosition(trader.Id, out var position) && Vector2.Distance(p, new Vector2(position.x, position.z)) < r)
			{
				return true;
			}
		}
		return false;
	}

	internal static void StoreTrail(QuestDef q, List<Vector2> points)
	{
		if (q.Id == "troldad_05_former_home")
		{
			Vector2 vector = points[0];
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			Vector2 v = vector + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * UnityEngine.Random.Range(0f, 3f);
			for (int i = 0; i < points.Count; i++)
			{
				QuestProgress.SetVec(q, "tp" + i, vector);
				QuestProgress.SetVec(q, "tc" + i, v);
			}
			QuestProgress.SetVec(q, "site", vector);
			QuestProgress.SetVec(q, "t", vector);
			QuestProgress.SetVec(q, "c0", v);
			QuestProgress.SetVar(q, "v3", "1");
			QuestProgress.SetVar(q, "laid", null);
		}
		else
		{
			float radius = q.Objectives.FirstOrDefault((ObjectiveDef x) => x.Kind == ObjectiveKind.Trail && x.Investigate)?.Radius ?? q.Objectives[0].Radius;
			for (int num = 0; num < points.Count; num++)
			{
				QuestProgress.SetVec(q, "tp" + num, points[num]);
				QuestProgress.SetVec(q, "tc" + num, QuestFind.Offset(points[num], radius));
			}
			if (q.Id == "troldad_02_dog_knows")
			{
				QuestProgress.SetVec(q, "site", points[points.Count - 1]);
			}
		}
	}

	private static bool LayBeside(QuestDef q, Player player)
	{
		Vector2? vector = QuestProgress.Vec(q, "t");
		ZoneSystem instance = ZoneSystem.instance;
		if (!vector.HasValue || !instance)
		{
			return false;
		}
		Vector3 ruin = Ground(vector.Value);
		if (QuestObjectives.Flat(ruin, player.transform.position) > 60f || !QuestObjectives.CrateAreaReady(ruin))
		{
			return false;
		}
		int num = q.Objectives.FirstOrDefault((ObjectiveDef x) => x.Kind == ObjectiveKind.Trail && x.Investigate)?.Count ?? 3;
		int num2 = num + 1;
		int mask = LayerMask.GetMask("piece");
		int mask2 = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		int mask3 = LayerMask.GetMask("terrain");
		Collider[] array = Physics.OverlapSphere(ruin + Vector3.up * 2f, 16f, mask, QueryTriggerInteraction.Ignore).Where(QuestObjectives.CrateBuilt).ToArray();
		float num3 = ((array.Length != 0) ? 16f : 10f);
		float num4 = Mathf.Cos(MathF.PI / 6f);
		List<Vector3> list = new List<Vector3>();
		List<KeyValuePair<float, Vector3>> list2 = new List<KeyValuePair<float, Vector3>>();
		for (float num5 = 0f - num3; num5 <= num3; num5++)
		{
			for (float num6 = 0f - num3; num6 <= num3; num6++)
			{
				if (num5 * num5 + num6 * num6 > num3 * num3)
				{
					continue;
				}
				Vector3 vector2 = new Vector3(ruin.x + num5, 0f, ruin.z + num6);
				if (!instance.GetGroundHeight(vector2, out var height) || height < Sea + 0.45f)
				{
					continue;
				}
				vector2.y = height;
				if (!Physics.Raycast(vector2 + Vector3.up * 3f, Vector3.down, out var hitInfo, 6f, mask3, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < num4 || Physics.CheckSphere(vector2 + Vector3.up * 1.4000001f, 1.2f, mask2, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				if (array.Length == 0)
				{
					list.Add(vector2);
					continue;
				}
				float num7 = float.MaxValue;
				Collider[] array2 = array;
				for (int num8 = 0; num8 < array2.Length; num8++)
				{
					Bounds bounds = array2[num8].bounds;
					float num9 = Mathf.Max(Mathf.Max(bounds.min.x - vector2.x, vector2.x - bounds.max.x), 0f);
					float num10 = Mathf.Max(Mathf.Max(bounds.min.z - vector2.z, vector2.z - bounds.max.z), 0f);
					num7 = Mathf.Min(num7, Mathf.Sqrt(num9 * num9 + num10 * num10));
				}
				if (num7 < 1.5f || Physics.Raycast(vector2 + Vector3.up * 0.5f, Vector3.up, 8f, mask, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				bool flag = false;
				for (int num11 = 0; num11 < 4; num11++)
				{
					if (flag)
					{
						break;
					}
					Vector3 vector3 = Quaternion.Euler(0f, (float)num11 * 45f, 0f) * Vector3.forward;
					flag = Physics.Raycast(vector2 + Vector3.up, vector3, 10f, mask, QueryTriggerInteraction.Ignore) && Physics.Raycast(vector2 + Vector3.up, -vector3, 10f, mask, QueryTriggerInteraction.Ignore);
				}
				if (!flag)
				{
					if (num7 <= 5f)
					{
						list.Add(vector2);
					}
					else
					{
						list2.Add(new KeyValuePair<float, Vector3>(num7, vector2));
					}
				}
			}
		}
		List<Vector3> picks = new List<Vector3>();
		for (int num12 = list.Count - 1; num12 > 0; num12--)
		{
			int index = UnityEngine.Random.Range(0, num12 + 1);
			Vector3 value = list[num12];
			list[num12] = list[index];
			list[index] = value;
		}
		foreach (Vector3 item in list)
		{
			if (picks.Count >= num2)
			{
				break;
			}
			if (Apart(item))
			{
				picks.Add(item);
			}
		}
		int count = picks.Count;
		foreach (KeyValuePair<float, Vector3> item2 in list2.OrderBy((KeyValuePair<float, Vector3> e) => e.Key))
		{
			if (picks.Count >= num2)
			{
				break;
			}
			if (Apart(item2.Value))
			{
				picks.Add(item2.Value);
			}
		}
		int num13 = picks.Count - count;
		if (picks.Count < num2)
		{
			if (homeSince < 0f)
			{
				homeSince = Time.time;
			}
			if (Time.time - homeSince < 10f)
			{
				return false;
			}
			int num14 = 0;
			while (picks.Count < num2 && num14 < 16)
			{
				float f = (float)num14 * MathF.PI / 8f;
				Vector3 vector4 = FindDry(Ground(new Vector2(ruin.x + Mathf.Cos(f) * 8f, ruin.z + Mathf.Sin(f) * 8f)), instance, solids: true, 30f);
				if (Apart(vector4))
				{
					picks.Add(vector4);
				}
				num14++;
			}
			while (picks.Count < num2)
			{
				picks.Add(FindDry(ruin, instance, solids: true, 30f));
			}
		}
		homeSince = -1f;
		for (int num15 = 0; num15 < num; num15++)
		{
			QuestProgress.SetVec(q, "tp" + num15, new Vector2(picks[num15].x, picks[num15].z));
		}
		QuestProgress.SetVec(q, "site", new Vector2(picks[num].x, picks[num].z));
		QuestProgress.SetVar(q, "laid", "1");
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the " + num + " signs and the remains of the home stand beside the clan's place (" + array.Length + " wall pieces within " + 16f.ToString("F0") + " m): " + count + " of them " + 1.5f.ToString("F1") + "-" + 5f.ToString("F0") + " m from a wall (of " + list.Count + " such spots), " + num13 + " further from the walls, " + (num2 - count - num13) + " by the rule of free ground; " + string.Join(", ", picks.Select((Vector3 x) => QuestObjectives.Flat(x, ruin).ToString("F0") + " m")) + " from the middle of the place.");
		return true;
		bool Apart(Vector3 c)
		{
			foreach (Vector3 item3 in picks)
			{
				if (QuestObjectives.Flat(item3, c) < 4f)
				{
					return false;
				}
			}
			return true;
		}
	}

	private static void BuildTrail(QuestDef q, Vector2 start, int count, float spacing, Heightmap.Biome biome, float keepAway = 0f, Vector2? avoid = null, System.Random lot = null, float round = 0f)
	{
		Vector2 vector = start;
		float num = Draw(0f, 360f);
		QuestProgress.SetVec(q, "tp0", start);
		for (int i = 1; i < count; i++)
		{
			Vector2? vector2 = null;
			Vector2 from = vector;
			for (int j = 0; j <= 2; j++)
			{
				if (vector2.HasValue)
				{
					break;
				}
				if (j == 1 && round <= 0f)
				{
					continue;
				}
				for (int k = 0; k < 40; k++)
				{
					if (vector2.HasValue)
					{
						break;
					}
					float num2 = ((k < 25) ? (num + Draw(-45f, 45f)) : Draw(0f, 360f)) * (MathF.PI / 180f);
					Vector2 vector3 = from + new Vector2(Mathf.Cos(num2), Mathf.Sin(num2)) * spacing * Draw(0.85f, 1.15f);
					if (Fits(vector3, j))
					{
						vector2 = vector3;
						num = num2 * 57.29578f;
					}
				}
				float num3 = Draw(0f, 360f);
				float[] trailNearFar = TrailNearFar;
				foreach (float num4 in trailNearFar)
				{
					for (int m = 0; m < 16; m++)
					{
						if (vector2.HasValue)
						{
							break;
						}
						float num5 = (num3 + (float)m * 22.5f) * (MathF.PI / 180f);
						Vector2 vector4 = from + new Vector2(Mathf.Cos(num5), Mathf.Sin(num5)) * spacing * num4;
						if (Fits(vector4, j))
						{
							vector2 = vector4;
							num = num5 * 57.29578f;
							Plugin.Instance.LoggerGarden("Quest " + q.Id + ": trace " + (i + 1) + " has no such ground " + spacing.ToString("F0") + " m on; it lies " + (spacing * num4).ToString("F0") + " m on.");
						}
					}
				}
				if (vector2.HasValue && j > 0)
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": trace " + (i + 1) + ((j == 2) ? (" lies on the edge of the " + biome.ToString() + ": no zone of it was found round the trace before it.") : ": its circle reaches another biome's zone."));
				}
			}
			if (!vector2.HasValue)
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": trace " + (i + 1) + ": no land of the " + biome.ToString() + " was found round the trace before it; it lies " + spacing.ToString("F0") + " m east of it.");
			}
			vector = vector2 ?? (vector + new Vector2(spacing, 0f));
			QuestProgress.SetVec(q, "tp" + i, vector);
			bool Fits(Vector2 p, int rank)
			{
				if (IsLand(p, biome, round, rank) && PathDry(from, p))
				{
					if (!(keepAway <= 0f))
					{
						if (!NearCamp(p, keepAway))
						{
							if (avoid.HasValue)
							{
								return Vector2.Distance(p, avoid.Value) >= keepAway;
							}
							return true;
						}
						return false;
					}
					return true;
				}
				return false;
			}
		}
		QuestProgress.SetVec(q, "site", vector);
		float Draw(float lo, float hi)
		{
			if (lot == null)
			{
				return UnityEngine.Random.Range(lo, hi);
			}
			return lo + (hi - lo) * (float)lot.NextDouble();
		}
	}

	private static void BuildTrailTo(QuestDef q, Vector2 end, int count, float spacing, System.Random lot = null, Heightmap.Biome biome = Heightmap.Biome.None, float round = 0f)
	{
		Vector2 vector = Vector2.right;
		bool flag = false;
		for (int i = ((biome == Heightmap.Biome.None) ? 3 : 0); i <= 3; i++)
		{
			if (flag)
			{
				break;
			}
			for (int j = 0; j < 60; j++)
			{
				if (flag)
				{
					break;
				}
				float f = ((lot != null) ? ((float)lot.NextDouble()) : UnityEngine.Random.value) * MathF.PI * 2f;
				Vector2 vector2 = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
				bool flag2 = true;
				Vector2 a = end;
				for (int k = 0; (k < count) & flag2; k++)
				{
					Vector2 vector3 = end + vector2 * (spacing * ((float)k + 0.8f));
					flag2 = IsLand(vector3, (i != 3) ? biome : Heightmap.Biome.None, (i == 0) ? round : 0f, i) && PathDry(a, vector3);
					a = vector3;
				}
				if (flag2)
				{
					vector = vector2;
					flag = true;
					if (i > 0 && biome != Heightmap.Biome.None)
					{
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the trail to the place " + i switch
						{
							2 => "lies on the edge of the " + biome.ToString() + ".",
							3 => "leaves the " + biome.ToString() + ": no way of " + count + " points on its ground was found.",
							_ => "has a circle that reaches another biome's zone.",
						});
					}
				}
				else if (i == 3 && j == 59)
				{
					vector = vector2;
				}
			}
		}
		for (int l = 0; l < count; l++)
		{
			QuestProgress.SetVec(q, "tp" + (count - 1 - l), end + vector * (spacing * ((float)l + 0.8f)));
		}
		QuestProgress.SetVec(q, "site", end);
	}

	internal static void LayRudySite(QuestDef q)
	{
		QuestFind.WantSite(q.Id, wanted: true);
		if (WorldGenerator.instance == null)
		{
			return;
		}
		if (!ItBridge.TryTraderPosition("rudy_warg", out var position))
		{
			ItBridge.AskForCamps();
			return;
		}
		Vector2 vector = new Vector2(position.x, position.z);
		Heightmap.Biome biome = Heightmap.Biome.BlackForest;
		System.Random lot = QuestFind.LotOf(q.Id);
		float round = ((q.Id == "rudy_02_broken_trail") ? q.Objectives[1].Radius : QuestFind.Reach(q.Objectives[0].Radius));
		Vector2? vector2 = FindLand(vector, 200f, 450f, biome, dry: true, lot, (Vector2 p) => !NearCamp(p, 150f), round);
		if (!vector2.HasValue)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no ground of the Black Forest away from the camps (asking again in half a minute).");
			QuestTrouble.NoPlace(q);
			return;
		}
		QuestFind.WantSite(q.Id, wanted: false);
		if (q.Id == "rudy_02_broken_trail")
		{
			BuildTrail(q, vector2.Value, 5, 50f, biome, 120f, vector, lot, round);
		}
		else
		{
			QuestProgress.SetVec(q, "site", vector2.Value);
		}
		QuestProgress.SetVec(q, "t", vector2.Value);
		QuestProgress.SetVec(q, "c0", QuestFind.Offset(vector2.Value, q.Objectives[0].Radius, lot));
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the place of this world is at " + vector2.Value.ToString("F0") + ", " + Vector2.Distance(vector, vector2.Value).ToString("F0") + " m from Rudy's camp.");
	}

	private static void CryptEntrance(QuestDef q)
	{
		Vector2? vector = QuestProgress.Vec(q, "d") ?? QuestProgress.Vec(q, "t");
		if (vector.HasValue)
		{
			Vector2? vector2 = QuestProgress.Vec(q, "site");
			if (!vector2.HasValue || Vector2.Distance(vector2.Value, vector.Value) > 0.5f)
			{
				QuestProgress.SetVec(q, "site", vector.Value);
			}
		}
	}

	internal static void Begin(QuestDef q, Vector3 origin)
	{
		Vector2 vector = new Vector2(origin.x, origin.z);
		string id = q.Id;
		if (id == null)
		{
			return;
		}
		Heightmap.Biome biome2;
		bool flag3;
		Vector2? vector11;
		switch (id.Length)
		{
		case 20:
			switch (id[0])
			{
			default:
				return;
			case 'r':
				break;
			case 't':
				if (id == "troldad_02_dog_knows")
				{
					QuestFind.RequestTrail(q, origin);
				}
				return;
			}
			if (!(id == "rudy_02_broken_trail"))
			{
				break;
			}
			goto IL_0135;
		case 29:
			switch (id[10])
			{
			default:
				return;
			case '1':
			{
				if (!(id == "hrothgar_01_eyes_in_the_walls"))
				{
					return;
				}
				float num = UnityEngine.Random.value * MathF.PI * 2f;
				Vector2 vector2 = vector;
				for (int i = 0; i < 4; i++)
				{
					float f = num + (float)i * MathF.PI * 0.5f;
					Vector2 vector3 = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
					Vector2 vector4 = vector + vector3 * 70f;
					bool flag = false;
					float num2 = ((i == 3) ? 62f : q.Objectives[0].Radius);
					for (int j = 0; j <= 3; j++)
					{
						if (flag)
						{
							break;
						}
						for (float num3 = 70f; num3 <= 130f; num3 += 10f)
						{
							if (flag)
							{
								break;
							}
							Vector2 vector5 = vector + vector3 * num3;
							if (IsLand(vector5, (j != 3) ? Heightmap.Biome.Mountain : Heightmap.Biome.None, (j == 0) ? num2 : 0f, j))
							{
								vector4 = vector5;
								flag = true;
							}
						}
					}
					QuestProgress.SetVec(q, "tp" + i, vector4);
					vector2 = vector4;
				}
				Vector2 vector6 = vector2;
				bool flag2 = false;
				int num4 = int.MaxValue;
				float num5 = float.MaxValue;
				float num6 = Vector2.Distance(vector, vector2);
				for (int k = 0; k <= 3; k++)
				{
					if (flag2)
					{
						break;
					}
					for (int l = 0; l < 48; l++)
					{
						if (flag2)
						{
							break;
						}
						float f2 = UnityEngine.Random.value * MathF.PI * 2f;
						Vector2 vector7 = vector2 + new Vector2(Mathf.Cos(f2), Mathf.Sin(f2)) * UnityEngine.Random.Range(40f, 60f);
						if (!(Vector2.Distance(vector, vector7) < num6) && IsLand(vector7, (k != 3) ? Heightmap.Biome.Mountain : Heightmap.Biome.None, (k == 0) ? 40f : 0f, k))
						{
							float num7 = Spread(vector7, 3f);
							if (num7 <= 1f)
							{
								vector6 = vector7;
								flag2 = true;
								num5 = num7;
							}
							else if (k < num4 || (k == num4 && num7 < num5))
							{
								vector6 = vector7;
								num4 = k;
								num5 = num7;
							}
						}
					}
				}
				ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": what was left lies " + Vector2.Distance(vector2, vector6).ToString("F0") + " m from the last trace, " + Vector2.Distance(vector, vector6).ToString("F0") + " m from the fortress (the trace: " + num6.ToString("F0") + " m); " + ((num5 < float.MaxValue) ? ("the ground within " + 3f.ToString("F0") + " m of it rises and falls by " + num5.ToString("F1") + " m (" + (flag2 ? "flat" : "no flat point was found, this is the flattest of those looked at") + ").") : "no ground was found for it, it lies at the last trace."));
				QuestProgress.SetVec(q, "site", vector6);
				QuestProgress.SetVec(q, "t", vector6);
				QuestProgress.SetVec(q, "c2", vector6);
				return;
			}
			case '3':
				break;
			}
			if (!(id == "hrothgar_03_the_egg_goes_home"))
			{
				break;
			}
			goto IL_048a;
		case 12:
			if (!(id == "rudy_03_bait"))
			{
				break;
			}
			goto IL_0135;
		case 33:
			if (!(id == "ylva_01_fire_that_should_not_burn"))
			{
				break;
			}
			goto IL_048a;
		case 34:
			if (id == "ylva_05_what_the_mountain_answered")
			{
				Vector2? vector10 = Summit(vector);
				if (!vector10.HasValue)
				{
					Warn("No summit found.");
				}
				else
				{
					PutAltar(q, vector, vector10.Value);
				}
			}
			break;
		case 30:
		{
			if (!(id == "tyrron_03_banners_on_the_rocks"))
			{
				break;
			}
			Heightmap.Biome biome = Heightmap.Biome.Mistlands;
			List<Vector2> list = new List<Vector2>();
			for (int m = 0; m < 3; m++)
			{
				Vector2? vector8 = null;
				for (int n = 0; n < 80; n++)
				{
					if (vector8.HasValue)
					{
						break;
					}
					Vector2? c = FindLand(vector, 150f, 500f, biome, dry: false, null, null, 70f);
					if (!c.HasValue)
					{
						break;
					}
					if (!NearCamp(c.Value, 80f) && !list.Any((Vector2 p) => Vector2.Distance(p, c.Value) < 150f))
					{
						vector8 = c;
					}
				}
				if (!vector8.HasValue)
				{
					vector8 = FindLand(vector, 150f, 500f, biome, dry: false, null, null, 70f);
				}
				if (!vector8.HasValue)
				{
					Warn("No place in the Mistlands found for the banners.");
					return;
				}
				list.Add(vector8.Value);
			}
			List<Vector2> list2 = new List<Vector2>();
			Vector2 from = vector;
			while (list.Count > 0)
			{
				Vector2 vector9 = list.OrderBy((Vector2 p) => Vector2.Distance(p, from)).First();
				list.Remove(vector9);
				list2.Add(vector9);
				from = vector9;
			}
			for (int num8 = 0; num8 < list2.Count; num8++)
			{
				float f3 = UnityEngine.Random.value * MathF.PI * 2f;
				QuestProgress.SetVec(q, "bt" + num8, list2[num8]);
				QuestProgress.SetVec(q, "bc" + num8, list2[num8] + new Vector2(Mathf.Cos(f3), Mathf.Sin(f3)) * UnityEngine.Random.Range(5f, 20f));
			}
			QuestProgress.SetVec(q, "c0", QuestProgress.Vec(q, "bc0").Value);
			break;
		}
		case 19:
		{
			if (id == "ragnar_03_fine_wood" && ItBridge.TryTraderPosition(q.TraderId, out var position))
			{
				Vector2 v = new Vector2(position.x, position.z);
				QuestProgress.SetVec(q, "site", v);
				QuestProgress.SetVec(q, "t", v);
			}
			break;
		}
		case 22:
			{
				if (id == "troldad_05_former_home")
				{
					QuestFind.RequestTrail(q, origin);
				}
				break;
			}
			IL_0135:
			LayRudySite(q);
			break;
			IL_048a:
			biome2 = Heightmap.Biome.Mountain;
			flag3 = q.Id.StartsWith("ylva");
			vector11 = null;
			for (int num9 = 0; num9 < 80; num9++)
			{
				if (vector11.HasValue)
				{
					break;
				}
				Vector2? vector12 = FindLand(vector, 250f, 650f, biome2, dry: false, null, null, QuestFind.Reach(q.Objectives[0].Radius));
				if (vector12.HasValue && FlatEnough(vector12.Value, flag3 ? 9f : 5f, flag3 ? 2f : 3f))
				{
					vector11 = vector12;
				}
			}
			if (!vector11.HasValue)
			{
				vector11 = FindLand(vector, 250f, 650f, biome2, dry: false, null, null, QuestFind.Reach(q.Objectives[0].Radius));
				if (vector11.HasValue)
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no flat ground found, using an uneven spot.");
				}
			}
			if (!vector11.HasValue)
			{
				Warn("No place in the mountains found.");
				break;
			}
			QuestProgress.SetVec(q, "t", vector11.Value);
			QuestProgress.SetVec(q, "site", vector11.Value);
			QuestProgress.SetVec(q, "c0", QuestFind.Offset(vector11.Value, q.Objectives[0].Radius));
			break;
		}
	}

	private static Vector2 LandNear(Vector2 centre, float r)
	{
		for (int i = 0; i < 40; i++)
		{
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			Vector2 vector = centre + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * r;
			if (IsLand(vector, Heightmap.Biome.None) && PathDry(centre, vector))
			{
				return vector;
			}
		}
		WorldGenerator instance = WorldGenerator.instance;
		if (instance != null)
		{
			for (float num = 4f; num <= 60f; num += 4f)
			{
				for (int j = 0; j < 16; j++)
				{
					float f2 = (float)j / 16f * MathF.PI * 2f;
					Vector2 result = centre + new Vector2(Mathf.Cos(f2), Mathf.Sin(f2)) * num;
					if (instance.GetHeight(result.x, result.y) >= Sea + 0.6f)
					{
						return result;
					}
				}
			}
		}
		return centre + new Vector2(r, 0f);
	}

	internal static void AfterTarget(QuestDef q, Vector2 target)
	{
		string id = q.Id;
		if (id == null)
		{
			return;
		}
		switch (id.Length)
		{
		case 24:
			switch (id[0])
			{
			default:
				return;
			case 'g':
				break;
			case 'b':
				if (id == "bjarki_01_old_cultivator")
				{
					QuestProgress.SetVec(q, "site", LandNear(target, 10f));
				}
				return;
			case 'm':
				if (id == "mokra_04_beautiful_smell")
				{
					QuestProgress.SetVec(q, "site", LandNear(target, 28f));
				}
				return;
			}
			if (!(id == "grelka_02_sap_collectors"))
			{
				break;
			}
			goto IL_022b;
		case 28:
			switch (id[8])
			{
			case '4':
				if (id == "ragnar_04_the_smell_gets_out")
				{
					QuestProgress.SetVec(q, "site", target);
				}
				break;
			case '5':
				if (id == "ragnar_05_book_at_the_bottom")
				{
					QuestProgress.SetVec(q, "site", target);
				}
				break;
			}
			break;
		case 14:
			if (id == "rudy_05_hunted")
			{
				System.Random lot = QuestFind.LotOf(q.Id + "/trail");
				BuildTrailTo(q, target, 4, 50f, lot, Heightmap.Biome.BlackForest, q.Objectives[1].Radius);
				Vector2? vector = QuestProgress.Vec(q, "tp0");
				if (vector.HasValue)
				{
					QuestProgress.SetVec(q, "c0", QuestFind.Offset(vector.Value, q.Objectives[0].Radius, lot));
				}
			}
			break;
		case 23:
			if (id == "troldad_03_clan_remains")
			{
				QuestProgress.SetVec(q, "site", target);
				QuestProgress.SetVec(q, "site2", target + new Vector2(11f, 6f));
				QuestProgress.SetVec(q, "site3", target + new Vector2(-11f, 7f));
			}
			break;
		case 19:
			if (!(id == "troldad_04_lost_toy"))
			{
				break;
			}
			goto IL_022b;
		case 30:
			if (!(id == "grelka_04_grandfathers_outpost"))
			{
				break;
			}
			goto IL_022b;
		case 26:
			if (id == "ylva_03_the_words_for_calm")
			{
				QuestProgress.SetVec(q, "site", LandNear(target, 7f));
			}
			break;
		case 20:
			if (id == "mokra_02_juicy_rumor")
			{
				QuestProgress.SetVec(q, "site", LandNear(target, 14f));
			}
			break;
		case 27:
			if (id == "mokra_05_gossip_of_the_dead")
			{
				QuestProgress.SetVec(q, "site", LandNear(target, 8f));
			}
			break;
		case 15:
		case 16:
		case 17:
		case 18:
		case 21:
		case 22:
		case 25:
		case 29:
			break;
			IL_022b:
			QuestProgress.SetVec(q, "site", target);
			break;
		}
	}

	private static void Warn(string text)
	{
		Plugin.Instance.LoggerGarden("Quest: " + text);
		if ((bool)Player.m_localPlayer)
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
		}
	}

	internal static bool BirdsDone(QuestDef q, int i)
	{
		return Int(q, "birds." + q.Objectives[i].Biome) >= q.Objectives[i].Count;
	}

	internal static string Suffix(QuestDef q, int i)
	{
		ObjectiveDef objectiveDef = q.Objectives[i];
		switch (objectiveDef.Kind)
		{
		case ObjectiveKind.Trail:
			return " " + Mathf.Min(Int(q, "ti" + i), objectiveDef.Count) + "/" + objectiveDef.Count;
		case ObjectiveKind.Inspect:
			if (objectiveDef.Count > 1)
			{
				return " " + Mathf.Min(Int(q, "nfound" + i), objectiveDef.Count) + "/" + objectiveDef.Count;
			}
			break;
		case ObjectiveKind.KillCount:
			return " " + Mathf.Min(Int(q, "kills" + i), objectiveDef.Count) + "/" + objectiveDef.Count;
		case ObjectiveKind.Stoke:
			return " " + Mathf.Min(Int(q, "fdone" + i), objectiveDef.Count) + "/" + objectiveDef.Count;
		case ObjectiveKind.DestroyNests:
			return " " + Mathf.Min(Int(q, "nests"), objectiveDef.Count) + "/" + objectiveDef.Count;
		case ObjectiveKind.BirdKill:
			return " " + Mathf.Min(Int(q, "birds." + objectiveDef.Biome), objectiveDef.Count) + "/" + objectiveDef.Count;
		case ObjectiveKind.KillGroup:
		{
			string text = (string.IsNullOrEmpty(objectiveDef.Group) ? ("kg" + i) : objectiveDef.Group);
			int num = Int(q, text + ".n");
			if (num <= 0)
			{
				return "";
			}
			return " " + Mathf.Min(Int(q, text + ".dead"), num) + "/" + num;
		}
		case ObjectiveKind.HideNear:
			return "";
		}
		return "";
	}

	private static float Gate(QuestDef q)
	{
		if (!q.Id.StartsWith("mokra"))
		{
			return 45f;
		}
		return 130f;
	}

	private static float Reach(QuestDef q)
	{
		if (!q.Id.StartsWith("mokra"))
		{
			return 80f;
		}
		return 150f;
	}

	internal static Vector3? InteriorSite(Player player, QuestDef q, bool create)
	{
		string text = QuestProgress.Var(q, "isite");
		if (q.Id == "hrothgar_02_paper_cuts_deeper" && QuestProgress.Var(q, "isyaw") == null)
		{
			text = null;
		}
		Vector2? vector = QuestProgress.Vec(q, "t");
		if (text != null)
		{
			string[] array = text.Split(';');
			if (array.Length == 3 && float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				if (!vector.HasValue || QuestObjectives.SameZone(new Vector3(result, 0f, result3), new Vector3(vector.Value.x, 0f, vector.Value.y)))
				{
					bool flag = player.InInterior();
					if (!flag)
					{
						checkedEntry = false;
					}
					if (!flag || checkedEntry || !QuestDungeon.Settled(player) || QuestProgress.Var(q, "native") != null)
					{
						return new Vector3(result, result2, result3);
					}
					checkedEntry = true;
					bool flag2 = QuestDungeon.DryOnly(q) && QuestDungeon.Wet(new Vector3(result, result2 - 0.15f, result3));
					if (QuestDungeon.SpotIsReal(new Vector3(result, result2, result3)) && !flag2)
					{
						return new Vector3(result, result2, result3);
					}
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the saved dungeon prop " + (flag2 ? "stands under water" : "does not stand on a real floor") + ", placing it again.");
				}
				QuestProgress.SetVar(q, "isite", null);
				QuestProgress.SetVar(q, "native", null);
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the saved dungeon prop was not in the quest dungeon, placing it again.");
			}
		}
		if (!create || !player.InInterior() || !QuestObjectives.InTargetDungeon(player, q, Gate(q)) || !QuestDungeon.Settled(player))
		{
			return null;
		}
		if (Time.time < nextSiteTry)
		{
			return null;
		}
		nextSiteTry = Time.time + 1.5f;
		bool flag3 = q.Id == "encek_01_man_who_came_back" || q.Id == "encek_04_name_on_stone";
		Vector3 spot;
		if (q.Id == "hrothgar_02_paper_cuts_deeper")
		{
			if (!QuestDungeon.WardrobeSpot(player, out spot, out var yaw))
			{
				return null;
			}
			QuestProgress.SetVar(q, "isyaw", yaw.HasValue ? yaw.Value.ToString("R", CultureInfo.InvariantCulture) : "-");
		}
		else if (q.Id.StartsWith("mokra") | flag3)
		{
			if (!QuestDungeon.LetterSpot(player, out spot, q))
			{
				return null;
			}
		}
		else if (!QuestDungeon.FarthestFree(player, out spot))
		{
			return null;
		}
		QuestProgress.SetVar(q, "isite", spot.x.ToString("R", CultureInfo.InvariantCulture) + ";" + spot.y.ToString("R", CultureInfo.InvariantCulture) + ";" + spot.z.ToString("R", CultureInfo.InvariantCulture));
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": dungeon prop placed at " + spot.ToString("F0") + ".");
		return spot;
	}

	private static Vector3? SiteSpot(QuestDef q, string key)
	{
		Vector2? vector = QuestProgress.Vec(q, key);
		if (!vector.HasValue)
		{
			return null;
		}
		if (q.Id == "troldad_04_lost_toy" && key == "site")
		{
			return HouseSpot(q, key, vector.Value);
		}
		if (q.Id == "encek_02_stolen_standard" && key == "t")
		{
			return HouseSpot(q, "site", QuestProgress.Vec(q, "site") ?? vector.Value);
		}
		if (!onFloor.Contains(q.Id))
		{
			Vector3 vector2 = Dry(Ground(vector.Value));
			return (key == "cv" && q.Id == "grelka_03_marble_caravan") ? CaravanSpot(q.Id, vector2) : vector2;
		}
		if (QuestProgress.Var(q, key + "f") != null && float.TryParse(QuestProgress.Var(q, key + "y"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			Vector3 vector3 = new Vector3(vector.Value.x, result, vector.Value.y);
			if (!FloorGone(q, vector3))
			{
				return vector3;
			}
			LayAgain(q, key, vector3);
			return null;
		}
		if (floorless.TryGetValue(q.Id, out var value))
		{
			return value;
		}
		Vector2? vector4 = QuestProgress.Vec(q, "t");
		Player localPlayer = Player.m_localPlayer;
		if (!vector4.HasValue || !localPlayer)
		{
			return null;
		}
		Vector3 vector5 = Ground(vector4.Value);
		if (QuestObjectives.Flat(vector5, localPlayer.transform.position) > 60f)
		{
			return null;
		}
		if (ZNetScene.instance == null || !ZNetScene.instance.IsAreaReady(vector5))
		{
			return null;
		}
		if (FloorSpot(vector5, 10f, out var spot))
		{
			QuestProgress.SetVec(q, key, new Vector2(spot.x, spot.z));
			QuestProgress.SetVar(q, key + "y", spot.y.ToString("R", CultureInfo.InvariantCulture));
			QuestProgress.SetVar(q, key + "f", "1");
			floorWait.Remove(q.Id);
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the thing stands on a floor of the building at " + spot.ToString("F1") + ", " + QuestObjectives.Flat(spot, vector5).ToString("F1") + " m from the middle of the place, " + (spot.y - vector5.y).ToString("F1") + " m above the ground.");
			return spot;
		}
		if (!floorWait.TryGetValue(q.Id, out var value2))
		{
			floorWait[q.Id] = Time.time;
			return null;
		}
		if (Time.time - value2 < 10f)
		{
			return null;
		}
		value = Dry(vector5);
		floorless[q.Id] = value;
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no floor found in the building after 10 s (" + Physics.OverlapSphere(vector5 + Vector3.up * 3f, 10f, LayerMask.GetMask("piece")).Length + " built colliders within 10 m), the thing stands on the ground at " + value.ToString("F1") + ", " + QuestObjectives.Flat(value, vector5).ToString("F0") + " m from the middle of the place.");
		return value;
	}

	internal static Vector3 StandAt(string what, Vector3 pos, out bool stands)
	{
		stands = QuestObjectives.SurfaceUnder(pos, out Vector3 top, out string what2);
		if (!stands)
		{
			Plugin.Instance.LoggerGarden("Quest thing " + what + ": nothing to stand on at " + pos.ToString("F1") + ", it is put at that point.");
			return pos;
		}
		if (Mathf.Abs(top.y - pos.y) > 0.05f)
		{
			Plugin.Instance.LoggerGarden("Quest thing " + what + ": stands on " + what2 + " at " + top.ToString("F1") + ", " + (top.y - pos.y).ToString("F1") + " m from the asked height.");
		}
		return top;
	}

	internal static GameObject Laid(QuestDef q, string look, Vector3 pos)
	{
		string text = ((q != null) ? (q.Id + " ") : "") + look;
		Vector3 pos2 = StandAt(text, pos, out var stands);
		GameObject gameObject = QuestVisuals.Build(look, pos2);
		if (gameObject.transform.childCount == 0)
		{
			Plugin.Instance.LoggerGarden("Quest thing " + text + ": the look drew nothing at " + pos2.ToString("F1") + ".");
		}
		if (stands)
		{
			gameObject.AddComponent<QuestLaid>();
		}
		return gameObject;
	}

	internal static bool Supported(Vector3 at)
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && QuestObjectives.Flat(at, localPlayer.transform.position) <= 60f && QuestObjectives.CrateAreaReady(at))
		{
			return Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, 1f, LayerMask.GetMask("piece", "static_solid", "Default", "Default_small", "terrain"), QueryTriggerInteraction.Ignore);
		}
		return true;
	}

	private static bool FloorGone(QuestDef q, Vector3 spot)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !(QuestObjectives.Flat(spot, localPlayer.transform.position) <= 60f) || !QuestObjectives.CrateAreaReady(spot) || Physics.Raycast(spot + Vector3.up * 0.3f, Vector3.down, 1f, LayerMask.GetMask("piece", "static_solid", "terrain"), QueryTriggerInteraction.Ignore))
		{
			floorGoneSince = -1f;
			return false;
		}
		if (floorGoneSince < 0f || Time.time - floorLooked > 1f)
		{
			floorGoneSince = Time.time;
		}
		floorLooked = Time.time;
		return Time.time - floorGoneSince >= 10f;
	}

	private static void LayAgain(QuestDef q, string key, Vector3 old)
	{
		QuestProgress.SetVar(q, key + "f", null);
		QuestProgress.SetVar(q, key + "y", null);
		floorGoneSince = -1f;
		floorWait.Remove(q.Id);
		string[] array = things.Keys.Where((string n) => n.StartsWith("D:" + q.Id + "ns", StringComparison.Ordinal) || n.StartsWith("I:" + q.Id + "#", StringComparison.Ordinal)).ToArray();
		foreach (string key2 in array)
		{
			if ((bool)things[key2])
			{
				UnityEngine.Object.Destroy(things[key2]);
			}
			things.Remove(key2);
			decorBuilt.Remove(key2);
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the floor under the thing at " + old.ToString("F1") + " is gone, laid again.");
	}

	private static Vector3? HouseSpot(QuestDef q, string key, Vector2 v)
	{
		if (QuestProgress.Var(q, key + "f") != null && float.TryParse(QuestProgress.Var(q, key + "y"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return new Vector3(v.x, result, v.y);
		}
		if (floorless.TryGetValue(q.Id, out var value))
		{
			return value;
		}
		Vector2 p = QuestProgress.Vec(q, "t") ?? v;
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return null;
		}
		Vector3 vector = Ground(p);
		if (QuestObjectives.Flat(vector, localPlayer.transform.position) > 60f)
		{
			return null;
		}
		if (QuestObjectives.CrateAreaReady(vector) && QuestObjectives.CrateSpot(vector, out Vector3 spot, out string where))
		{
			QuestProgress.SetVec(q, key, new Vector2(spot.x, spot.z));
			QuestProgress.SetVar(q, key + "y", spot.y.ToString("R", CultureInfo.InvariantCulture));
			QuestProgress.SetVar(q, key + "f", "1");
			floorWait.Remove(q.Id);
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the thing lies " + where + ", " + QuestObjectives.Flat(spot, vector).ToString("F1") + " m from the middle of the place.");
			return spot;
		}
		if (!floorWait.TryGetValue(q.Id, out var value2))
		{
			floorWait[q.Id] = Time.time;
			return null;
		}
		if (Time.time - value2 < 30f)
		{
			return null;
		}
		Vector3 value3 = Dry(vector);
		floorless[q.Id] = value3;
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no spot for the thing found in half a minute, it lies on the ground at " + value3.ToString("F1") + " for this session.");
		return value3;
	}

	private static bool FloorSpot(Vector3 centre, float reach, out Vector3 spot)
	{
		spot = centre;
		float num = float.MaxValue;
		bool result = false;
		int mask = LayerMask.GetMask("piece");
		float y = Mathf.Max(centre.y, Sea) + 16f;
		for (float num2 = 0f - reach; num2 <= reach; num2++)
		{
			for (float num3 = 0f - reach; num3 <= reach; num3++)
			{
				float num4 = num2 * num2 + num3 * num3;
				if (num4 > reach * reach || num4 >= num)
				{
					continue;
				}
				RaycastHit[] array = Physics.RaycastAll(new Vector3(centre.x + num2, y, centre.z + num3), Vector3.down, 24f, mask, QueryTriggerInteraction.Ignore);
				if (array.Length == 0)
				{
					continue;
				}
				Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
				for (int num5 = 0; num5 < array.Length; num5++)
				{
					RaycastHit raycastHit = array[num5];
					WearNTear componentInParent = raycastHit.collider.GetComponentInParent<WearNTear>();
					if (raycastHit.normal.y < 0.8f || raycastHit.point.y < Sea + 0.3f || !componentInParent || componentInParent.name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) < 0 || (num5 > 0 && array[num5 - 1].point.y - raycastHit.point.y < 1.5f) || Physics.CheckSphere(raycastHit.point + Vector3.up * 0.75f, 0.45f, mask, QueryTriggerInteraction.Ignore))
					{
						continue;
					}
					int num6 = 0;
					Vector3[] array2 = new Vector3[4]
					{
						new Vector3(0.6f, 0f, 0f),
						new Vector3(-0.6f, 0f, 0f),
						new Vector3(0f, 0f, 0.6f),
						new Vector3(0f, 0f, -0.6f)
					};
					foreach (Vector3 vector in array2)
					{
						if (Physics.Raycast(raycastHit.point + vector + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 0.8f, mask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hitInfo.point.y - raycastHit.point.y) < 0.4f)
						{
							num6++;
						}
					}
					if (num6 >= 2)
					{
						num = num4;
						spot = raycastHit.point;
						result = true;
						break;
					}
				}
			}
		}
		return result;
	}

	private static void TickNearSite(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector3? vector = null;
		vector = ((!o.InDungeon) ? SiteSpot(q, o.SiteKey) : InteriorSite(player, q, create: true));
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 position = player.transform.position;
		if (!(Mathf.Abs(position.y - vector.Value.y) > 12f))
		{
			if (QuestProgress.Var(q, "native") == null)
			{
				Decor(q, "ns" + step, vector.Value, o.Look, position);
			}
			if (QuestObjectives.Flat(vector.Value, position) <= o.Observe)
			{
				QuestProgress.Advance(q);
			}
		}
	}

	internal static void CreditBoss(string name)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || string.IsNullOrEmpty(name))
		{
			return;
		}
		Plugin.Instance.LoggerGarden("Quest boss kill credited to this player: " + name + ".");
		foreach (QuestDef item in QuestCatalog.All)
		{
			if (QuestProgress.GetState(item) != QuestState.Active)
			{
				continue;
			}
			int num = QuestProgress.Step(item);
			if (num < item.Objectives.Count)
			{
				ObjectiveDef objectiveDef = item.Objectives[num];
				if (objectiveDef.Kind == ObjectiveKind.KillBoss && string.Equals(objectiveDef.Creature, name, StringComparison.OrdinalIgnoreCase))
				{
					QuestProgress.Advance(item);
					localPlayer.Message(MessageHud.MessageType.Center, Tr.F("The {0} falls.", name));
				}
			}
		}
	}

	internal static Vector3? Sought(QuestDef q, int step)
	{
		ObjectiveDef objectiveDef = ((step + 1 < q.Objectives.Count) ? q.Objectives[step + 1] : null);
		if (objectiveDef == null || !QuestObjectives.IsSitePhase(objectiveDef.Kind) || objectiveDef.InDungeon)
		{
			return null;
		}
		string text = (QuestProgress.Vec(q, objectiveDef.SiteKey).HasValue ? objectiveDef.SiteKey : "t");
		Vector2? vector = QuestProgress.Vec(q, text);
		if (!vector.HasValue)
		{
			return null;
		}
		Vector3 vector2 = new Vector3(vector.Value.x, 0f, vector.Value.y);
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || QuestObjectives.Flat(vector2, localPlayer.transform.position) > 90f)
		{
			return vector2;
		}
		return SiteSpot(q, text) ?? vector2;
	}

	private static void Prepare(Player player, QuestDef q, int step)
	{
		if (!Sought(q, step).HasValue)
		{
			return;
		}
		int num = step + 1;
		ObjectiveDef objectiveDef = q.Objectives[num];
		Vector3 position = player.transform.position;
		switch (objectiveDef.Kind)
		{
		case ObjectiveKind.Inspect:
		case ObjectiveKind.PlaceBait:
			EnsureInteract(player, q, num, objectiveDef);
			break;
		case ObjectiveKind.NearSite:
		{
			Vector3? vector2 = SiteSpot(q, objectiveDef.SiteKey);
			if (vector2.HasValue && QuestProgress.Var(q, "native") == null)
			{
				Decor(q, "ns" + num, vector2.Value, objectiveDef.Look, position);
			}
			break;
		}
		case ObjectiveKind.KillGroup:
		{
			Vector2? vector3 = QuestProgress.Vec(q, objectiveDef.SiteKey);
			if (vector3.HasValue && !string.IsNullOrEmpty(objectiveDef.Look))
			{
				Decor(q, "grp" + num, Dry(Ground(vector3.Value)), objectiveDef.Look, position);
			}
			break;
		}
		case ObjectiveKind.RevealCaravan:
		{
			Vector3? vector = SiteSpot(q, objectiveDef.SiteKey);
			if (vector.HasValue && !(QuestObjectives.Flat(vector.Value, position) > 130f) && (!ZNetScene.instance || ZNetScene.instance.IsAreaReady(vector.Value)) && (!things.TryGetValue("D:" + q.Id + "cvscene", out GameObject value) || !value))
			{
				BuildCaravanScene(q, vector.Value);
			}
			break;
		}
		}
	}

	private static void RockStays(Player player, QuestDef q)
	{
		int num = -1;
		for (int i = 0; i < q.Objectives.Count; i++)
		{
			if (num >= 0)
			{
				break;
			}
			if (q.Objectives[i].Kind == ObjectiveKind.Inspect)
			{
				num = i;
			}
		}
		if (num < 0)
		{
			return;
		}
		string key = "D:" + q.Id + "keep" + num;
		if (!things.TryGetValue(key, out GameObject value) || !value)
		{
			Vector3? vector = SiteSpot(q, q.Objectives[num].SiteKey);
			if (vector.HasValue && !(QuestObjectives.Flat(vector.Value, player.transform.position) > 70f) && (!ZNetScene.instance || ZNetScene.instance.IsAreaReady(vector.Value)))
			{
				things[key] = Laid(q, q.Objectives[num].Look, vector.Value);
			}
		}
	}

	internal static void Tick(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (q.Id == "ylva_01_fire_that_should_not_burn")
		{
			FulingCamp(player, q);
		}
		if (q.Id == "ylva_05_what_the_mountain_answered" && step <= 2)
		{
			QuestRite.Altar(player, q);
		}
		if (q.Id == "hrothgar_01_eyes_in_the_walls" && (o.Kind == ObjectiveKind.ReachAtNight || o.Kind == ObjectiveKind.KillGroup))
		{
			RockStays(player, q);
		}
		if (q.Id == "troldad_05_former_home" && QuestProgress.Var(q, "v3") == "1")
		{
			HomeScene(player, q, step);
			if (o.Kind == ObjectiveKind.Trail || o.Kind == ObjectiveKind.Inspect)
			{
				return;
			}
		}
		switch (o.Kind)
		{
		case ObjectiveKind.Marker:
			Prepare(player, q, step);
			PrepareTrail(player, q, step);
			break;
		case ObjectiveKind.DestroySite:
			TickDestroy(player, q, step, o);
			break;
		case ObjectiveKind.SeaGauntlet:
			TickSea(player, q, step, o);
			break;
		case ObjectiveKind.Trail:
			TickTrail(player, q, step, o);
			break;
		case ObjectiveKind.KillGroup:
			TickGroup(player, q, step, o);
			break;
		case ObjectiveKind.Inspect:
		case ObjectiveKind.PlaceBait:
			EnsureInteract(player, q, step, o);
			break;
		case ObjectiveKind.NearSite:
			TickNearSite(player, q, step, o);
			break;
		case ObjectiveKind.Stoke:
			TickStoke(player, q, step, o);
			break;
		case ObjectiveKind.TarBook:
			TickTarBook(player, q, step, o);
			break;
		case ObjectiveKind.KillCount:
			if (Int(q, "kills" + step) >= o.Count)
			{
				QuestProgress.Advance(q);
			}
			break;
		case ObjectiveKind.KillTally:
			QuestTally.Tick(player, q, step, o);
			break;
		case ObjectiveKind.Collect:
			if (!string.IsNullOrEmpty(o.Look))
			{
				TickRockThings(player, q, step, o);
			}
			break;
		case ObjectiveKind.DestroyNests:
			if (Int(q, "nests") >= o.Count)
			{
				QuestProgress.Advance(q);
			}
			break;
		case ObjectiveKind.BirdKill:
			if (Int(q, "birds." + o.Biome) >= o.Count)
			{
				QuestProgress.Advance(q);
			}
			break;
		case ObjectiveKind.HideNear:
			TickHide(player, q, step, o);
			break;
		case ObjectiveKind.WaitInside:
			if (player.InInterior() && (!QuestProgress.Vec(q, "t").HasValue || QuestObjectives.InTargetDungeon(player, q)))
			{
				float num = Float(q, "wait" + step) + 0.25f;
				QuestProgress.SetVar(q, "wait" + step, num.ToString("R", CultureInfo.InvariantCulture));
				if (num >= o.Seconds)
				{
					player.Message(MessageHud.MessageType.Center, Tr.T("You hear strange noises outside..."));
					QuestProgress.Advance(q);
				}
			}
			break;
		case ObjectiveKind.LeaveDungeon:
			if (!player.InInterior())
			{
				if (q.Id == "rudy_05_hunted")
				{
					CryptEntrance(q);
				}
				else
				{
					QuestProgress.SetVec(q, "site", new Vector2(player.transform.position.x, player.transform.position.z));
				}
				QuestProgress.Advance(q);
			}
			break;
		case ObjectiveKind.AskDwarf:
			TickAskDwarf(player, q, step, o);
			break;
		case ObjectiveKind.PlaceAtRoots:
			TickPlaceAtRoots(player, q, step, o);
			break;
		case ObjectiveKind.RevealCaravan:
			TickRevealCaravan(player, q, step, o);
			break;
		case ObjectiveKind.LightBeacons:
			TickLightBeacons(player, q, step, o);
			break;
		case ObjectiveKind.Near:
		case ObjectiveKind.EnterByBoat:
		case ObjectiveKind.ReachAtNight:
		case ObjectiveKind.Pickup:
		case ObjectiveKind.TurnIn:
		case ObjectiveKind.Gather:
		case ObjectiveKind.EncounterWait:
		case ObjectiveKind.EncounterKill:
		case ObjectiveKind.ReachNear:
		case ObjectiveKind.EnterDungeon:
		case ObjectiveKind.KillTracked:
		case ObjectiveKind.ReadLetter:
		case ObjectiveKind.GoToTrader:
		case ObjectiveKind.Deliver:
		case ObjectiveKind.KillBoss:
			break;
		}
	}

	private static void HomeScene(Player player, QuestDef q, int step)
	{
		int ts = q.Objectives.FindIndex((ObjectiveDef x) => x.Kind == ObjectiveKind.Trail && x.Investigate);
		int hs = q.Objectives.FindIndex((ObjectiveDef x) => x.Look == "homeglow");
		int fs = q.Objectives.FindIndex((ObjectiveDef x) => x.Look == "figurine");
		if (ts < 0 || hs < 0 || fs < 0)
		{
			return;
		}
		Vector3 position = player.transform.position;
		if (step <= fs)
		{
			Dictionary<string, string> customData = player.m_customData;
			string key = "it.placed." + QuestProgress.Tag + ".figurine";
			if (customData != null && customData.Remove(key))
			{
				if (things.TryGetValue("P:figurine", out GameObject value) && (bool)value)
				{
					UnityEngine.Object.Destroy(value);
				}
				things.Remove("P:figurine");
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the figurine of an earlier run is taken away; this run lays its own.");
			}
		}
		if (QuestProgress.Var(q, "laid") == null && !LayBeside(q, player))
		{
			return;
		}
		ObjectiveDef to = q.Objectives[ts];
		if (step == ts && QuestProgress.Var(q, "trm") == null)
		{
			for (int num = 0; num < Int(q, "ti" + ts) && num < to.Count; num++)
			{
				QuestProgress.SetVar(q, "tr" + num, "1");
			}
			QuestProgress.SetVar(q, "trm", "1");
		}
		Vector2? vector = QuestProgress.Vec(q, "tc0");
		bool num2 = step == ts && vector.HasValue && !player.InInterior() && Vector2.Distance(vector.Value, new Vector2(position.x, position.z)) <= to.Radius;
		string key2 = "D:" + q.Id + "signs";
		if (!num2)
		{
			traceIn.Remove(key2);
		}
		else if (!traceIn.ContainsKey(key2))
		{
			traceIn[key2] = Time.time;
		}
		float num3 = (num2 ? (Time.time - traceIn[key2]) : 0f);
		GameObject gameObject = null;
		float num4 = float.MaxValue;
		for (int num5 = 0; num5 < to.Count; num5++)
		{
			Vector2? vector2 = QuestProgress.Vec(q, "tp" + num5);
			if (!vector2.HasValue)
			{
				continue;
			}
			bool flag = step > ts || QuestProgress.Var(q, "tr" + num5) != null;
			string key3 = "D:" + q.Id + "tp" + num5;
			if (!things.TryGetValue(key3, out GameObject value2) || !value2)
			{
				Decor(q, "tp" + num5, Ground(vector2.Value), to.Look, position, lay: false);
				if ((!things.TryGetValue(key3, out value2) || !value2) && !flag && num3 >= 20f)
				{
					value2 = (things[key3] = QuestVisuals.Build("mark", new Vector3(vector2.Value.x, QuestGroundRing.Surface(vector2.Value.x, vector2.Value.y), vector2.Value.y)));
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": sign " + (num5 + 1) + " did not come in " + 20f.ToString("F0") + " s in its circle; a mark on the ground stands in for it.");
				}
			}
			if ((!value2 | flag) || step != ts)
			{
				continue;
			}
			if (!value2.GetComponent<QuestInvestigate>())
			{
				value2.layer = LayerMask.NameToLayer("piece_nonsolid");
				BoxCollider boxCollider = value2.GetComponent<BoxCollider>();
				if (!boxCollider)
				{
					boxCollider = value2.AddComponent<BoxCollider>();
				}
				boxCollider.center = new Vector3(0f, 0.5f, 0f);
				boxCollider.size = new Vector3(2f, 1f, 2f);
				int which = num5;
				GameObject thing = value2;
				QuestInvestigate questInvestigate = value2.AddComponent<QuestInvestigate>();
				questInvestigate.Centre = Vector3.zero;
				questInvestigate.Quest = q;
				questInvestigate.Locks = to.LockMove;
				questInvestigate.Done = () =>
				{
					HomeSignRead(q, ts, to, which, thing);
				};
				QuestMarkers.ForSign(value2);
			}
			float num6 = QuestObjectives.Flat(value2.transform.position, position);
			if (num6 < num4)
			{
				num4 = num6;
				gameObject = value2;
			}
		}
		if ((bool)gameObject && num3 >= 60f)
		{
			Pulse(player, gameObject);
		}
		Vector3? vector3 = SiteSpot(q, "site");
		if (!vector3.HasValue)
		{
			return;
		}
		string key4 = "D:" + q.Id + "home";
		if (!things.TryGetValue(key4, out GameObject value3) || !value3)
		{
			Decor(q, "home", vector3.Value, "home", position);
			if (!things.TryGetValue(key4, out value3) || !value3)
			{
				return;
			}
		}
		ObjectiveDef objectiveDef = q.Objectives[hs];
		ObjectiveDef fo = q.Objectives[fs];
		if (step >= hs && homeLit.Add(value3.GetInstanceID()))
		{
			QuestVisuals.Aglow(value3);
		}
		if (step == hs)
		{
			if (!value3.GetComponent<QuestInteract>())
			{
				HomeBox(value3);
				GameObject thing2 = value3;
				QuestInteract questInteract = value3.AddComponent<QuestInteract>();
				questInteract.Title = QuestVisuals.TitleOf("home");
				questInteract.Prompt = objectiveDef.Prompt;
				questInteract.Action = (Player p) => HomeLooked(q, hs, thing2);
			}
		}
		else
		{
			if (step != fs)
			{
				return;
			}
			if (!value3.GetComponent<QuestInteract>() && !value3.GetComponent<QuestInvestigate>())
			{
				HomeBox(value3);
				GameObject thing3 = value3;
				QuestInvestigate questInvestigate2 = value3.AddComponent<QuestInvestigate>();
				questInvestigate2.Centre = Vector3.zero;
				questInvestigate2.Quest = q;
				questInvestigate2.Duration = 5f;
				questInvestigate2.Label = fo.Prompt;
				questInvestigate2.Near = 3f;
				questInvestigate2.Hands = true;
				questInvestigate2.Locks = fo.LockMove;
				questInvestigate2.Ready = () => HomeHas(fo);
				questInvestigate2.Done = () =>
				{
					HomePlaced(q, fs, fo, thing3);
				};
			}
			if ((bool)value3.GetComponent<QuestInvestigate>() && !value3.GetComponent<QuestMarker>())
			{
				QuestMarkers.ForSign(value3);
			}
		}
	}

	private static void HomeBox(GameObject pile)
	{
		pile.layer = LayerMask.NameToLayer("piece_nonsolid");
		BoxCollider boxCollider = pile.GetComponent<BoxCollider>();
		if (!boxCollider)
		{
			boxCollider = pile.AddComponent<BoxCollider>();
		}
		boxCollider.size = new Vector3(2.2f, 1.4f, 2.2f);
		boxCollider.center = new Vector3(0f, 0.7f, 0f);
	}

	private static void HomeSignRead(QuestDef q, int step, ObjectiveDef o, int idx, GameObject sign)
	{
		if ((bool)sign)
		{
			QuestInvestigate component = sign.GetComponent<QuestInvestigate>();
			if ((bool)component)
			{
				UnityEngine.Object.Destroy(component);
			}
			BoxCollider component2 = sign.GetComponent<BoxCollider>();
			if ((bool)component2)
			{
				UnityEngine.Object.Destroy(component2);
			}
			QuestMarker component3 = sign.GetComponent<QuestMarker>();
			if ((bool)component3)
			{
				component3.Stop();
			}
			if (sign.name == "IT quest scenery mark")
			{
				UnityEngine.Object.Destroy(sign);
				things.Remove("D:" + q.Id + "tp" + idx);
			}
		}
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || QuestProgress.Var(q, "tr" + idx) != null)
		{
			return;
		}
		QuestProgress.SetVar(q, "tr" + idx, "1");
		int num = 0;
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "tr" + i) != null)
			{
				num++;
			}
		}
		QuestProgress.SetVar(q, "ti" + step, num.ToString());
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": sign " + (idx + 1) + " looked at (" + num + " / " + o.Count + "); it stays where it is.");
		if (num >= o.Count)
		{
			QuestProgress.Advance(q);
		}
	}

	private static bool HomeLooked(QuestDef q, int step, GameObject pile)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			return true;
		}
		QuestInteract questInteract = (pile ? pile.GetComponent<QuestInteract>() : null);
		if ((bool)questInteract)
		{
			UnityEngine.Object.Destroy(questInteract);
		}
		QuestProgress.Advance(q);
		return true;
	}

	private static bool HomeHas(ObjectiveDef o)
	{
		if (string.IsNullOrEmpty(o.NeedItem) || QuestObjectives.ItemCount(o.NeedItem) >= 1)
		{
			return true;
		}
		Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("You have nothing to leave here."));
		return false;
	}

	private static void HomePlaced(QuestDef q, int step, ObjectiveDef o, GameObject pile)
	{
		QuestInvestigate questInvestigate = (pile ? pile.GetComponent<QuestInvestigate>() : null);
		if ((bool)questInvestigate)
		{
			UnityEngine.Object.Destroy(questInvestigate);
		}
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || !HomeHas(o))
		{
			return;
		}
		if (!string.IsNullOrEmpty(o.NeedItem))
		{
			QuestObjectives.Take(o.NeedItem, 1);
		}
		Vector3 pos = (pile ? pile.transform.position : Player.m_localPlayer.transform.position);
		Persist(o.Look, pos);
		if (!things.TryGetValue("P:" + o.Look, out GameObject value) || !value)
		{
			things["P:" + o.Look] = QuestVisuals.Build(o.Look, pos);
		}
		if ((bool)pile)
		{
			BoxCollider component = pile.GetComponent<BoxCollider>();
			if ((bool)component)
			{
				UnityEngine.Object.Destroy(component);
			}
			QuestMarker component2 = pile.GetComponent<QuestMarker>();
			if ((bool)component2)
			{
				component2.Stop();
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the figurine is laid at the remains of the home, at " + pos.ToString("F1") + ".");
		QuestProgress.Advance(q);
	}

	private static void PrepareTrail(Player player, QuestDef q, int step)
	{
		if (!QuestProgress.LeadsTrail(q, step))
		{
			return;
		}
		ObjectiveDef objectiveDef = q.Objectives[step + 1];
		int trailFrom = objectiveDef.TrailFrom;
		Vector2? vector = QuestProgress.Vec(q, "tp" + trailFrom);
		if (vector.HasValue)
		{
			if (objectiveDef.Investigate)
			{
				TickTrace(player, q, step + 1, objectiveDef, trailFrom, vector.Value);
			}
			else
			{
				Decor(q, "tp" + trailFrom, Dry(Ground(vector.Value)), objectiveDef.Look, player.transform.position, lay: false);
			}
		}
	}

	private static void TickTrail(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		int num = Int(q, "ti" + step);
		int idx = o.TrailFrom + num;
		Vector2? vector = QuestProgress.Vec(q, "tp" + idx);
		if (!vector.HasValue)
		{
			return;
		}
		if (o.Investigate)
		{
			TickTrace(player, q, step, o, idx, vector.Value);
			return;
		}
		Vector3 vector2 = Dry(Ground(vector.Value));
		Vector3 position = player.transform.position;
		Decor(q, "tp" + idx, vector2, o.Look, position, lay: false);
		if (!(QuestObjectives.Flat(vector2, position) > o.Radius))
		{
			num++;
			QuestProgress.SetVar(q, "ti" + step, num.ToString());
			QuestVisuals.Dust(vector2);
			if (num >= o.Count)
			{
				QuestProgress.SetVec(q, "site", vector.Value);
				QuestProgress.Advance(q);
			}
		}
	}

	private static void TickTrace(Player player, QuestDef q, int step, ObjectiveDef o, int idx, Vector2 p)
	{
		bool flag = q.Id == "rudy_02_broken_trail" || q.Id == "rudy_05_hunted" || q.Id == "hrothgar_01_eyes_in_the_walls";
		if (!QuestProgress.Vec(q, "tc" + idx).HasValue)
		{
			QuestProgress.SetVec(q, "tc" + idx, flag ? p : QuestFind.Offset(p, o.Radius));
		}
		string key = "D:" + q.Id + "tp" + idx;
		Vector3 position = player.transform.position;
		bool flag2 = q.Id == "troldad_05_former_home" && QuestProgress.Var(q, "v3") == "1";
		if (flag2 && QuestProgress.Var(q, "laid") == null && LayBeside(q, player))
		{
			Vector2? vector = QuestProgress.Vec(q, "tp" + idx);
			if (vector.HasValue)
			{
				p = vector.Value;
			}
		}
		bool flag3 = flag2 && QuestProgress.Var(q, "laid") == null;
		bool flag4 = !player.InInterior() && Vector2.Distance(QuestProgress.Vec(q, "tc" + idx).Value, new Vector2(position.x, position.z)) <= o.Radius;
		if (!flag4)
		{
			traceIn.Remove(key);
		}
		else if (!traceIn.ContainsKey(key))
		{
			traceIn[key] = Time.time;
		}
		bool flag5 = flag4 && Time.time - traceIn[key] >= 20f;
		if (!things.TryGetValue(key, out GameObject trace) || !trace)
		{
			Vector3 vector2 = Ground(p);
			if (QuestObjectives.Flat(vector2, position) > 90f)
			{
				return;
			}
			if (!flag3 && (!ZNetScene.instance || ZNetScene.instance.IsAreaReady(vector2)))
			{
				bool found = true;
				Vector3 vector3 = (((bool)ZoneSystem.instance && !flag2) ? FindDry(vector2, ZoneSystem.instance, solids: true, 30f, QuestProgress.Vec(q, "tc" + idx), o.Radius, out found) : vector2);
				if (QuestObjectives.Flat(vector3, vector2) > 1f)
				{
					p = new Vector2(vector3.x, vector3.z);
					QuestProgress.SetVec(q, "tp" + idx, p);
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": trace " + (idx + 1) + " moved " + QuestObjectives.Flat(vector3, vector2).ToString("F0") + " m within its circle.");
				}
				if (found)
				{
					Decor(q, "tp" + idx, vector3, o.Look, position, lay: false);
				}
				else
				{
					things[key] = QuestVisuals.Build("mark", new Vector3(p.x, QuestGroundRing.Surface(p.x, p.y), p.y));
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no free ground in the circle of trace " + (idx + 1) + "; a mark on the ground stands in for it.");
				}
			}
			if ((!things.TryGetValue(key, out trace) || !trace) & flag5)
			{
				things[key] = (trace = QuestVisuals.Build("mark", new Vector3(p.x, QuestGroundRing.Surface(p.x, p.y), p.y)));
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": trace " + (idx + 1) + " did not come in " + 20f.ToString("F0") + " s in its circle; a mark on the ground stands in for it.");
			}
			if (!trace)
			{
				return;
			}
		}
		if (flag4 && Time.time - traceIn[key] >= 60f)
		{
			Pulse(player, trace);
		}
		if ((bool)trace.GetComponent<QuestInvestigate>())
		{
			return;
		}
		bool flag6 = false;
		Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
		foreach (Transform item in trace.transform)
		{
			if (!(item.name != "paw"))
			{
				Vector3 vector4 = trace.transform.InverseTransformPoint(item.position);
				if (!flag6)
				{
					bounds = new Bounds(vector4, Vector3.zero);
					flag6 = true;
				}
				else
				{
					bounds.Encapsulate(vector4);
				}
			}
		}
		trace.layer = LayerMask.NameToLayer("piece_nonsolid");
		BoxCollider boxCollider = trace.AddComponent<BoxCollider>();
		if (flag6)
		{
			boxCollider.center = new Vector3(bounds.center.x, bounds.center.y + 0.3f, bounds.center.z);
			boxCollider.size = new Vector3(bounds.size.x + 0.8f, bounds.size.y + 0.8f, bounds.size.z + 0.8f);
		}
		else
		{
			boxCollider.center = new Vector3(0f, 0.5f, 0f);
			boxCollider.size = new Vector3(2f, 1f, 2f);
		}
		QuestInvestigate questInvestigate = trace.AddComponent<QuestInvestigate>();
		questInvestigate.Centre = (flag6 ? bounds.center : Vector3.zero);
		questInvestigate.Quest = q;
		questInvestigate.Locks = o.LockMove;
		questInvestigate.Done = () =>
		{
			TraceRead(q, step, o, idx, trace);
		};
		if (q.Id == "troldad_05_former_home")
		{
			QuestMarkers.ForSign(trace);
		}
	}

	private static void Pulse(Player player, GameObject trace)
	{
		if (Time.time < nextPulse)
		{
			return;
		}
		SE_Finder sE_Finder = (ObjectDB.instance ? (ObjectDB.instance.GetStatusEffect("Wishbone".GetStableHashCode()) as SE_Finder) : null);
		if (sE_Finder == null)
		{
			nextPulse = Time.time + 5f;
			return;
		}
		float num = Mathf.Clamp01(Utils.DistanceXZ(player.transform.position, trace.transform.position) / 40f);
		nextPulse = Time.time + Mathf.Lerp(sE_Finder.m_closeFrequency, sE_Finder.m_distantFrequency, num);
		EffectList.EffectData[] effectPrefabs = ((num < 0.2f) ? sE_Finder.m_pingEffectNear : ((num < 0.6f) ? sE_Finder.m_pingEffectMed : sE_Finder.m_pingEffectFar)).m_effectPrefabs;
		foreach (EffectList.EffectData effectData in effectPrefabs)
		{
			if (effectData != null && effectData.m_enabled && !(effectData.m_prefab == null))
			{
				bool forceDisableInit = ZNetView.m_forceDisableInit;
				ZNetView.m_forceDisableInit = true;
				GameObject gameObject;
				try
				{
					gameObject = UnityEngine.Object.Instantiate(effectData.m_prefab, player.transform.position, player.transform.rotation);
				}
				finally
				{
					ZNetView.m_forceDisableInit = forceDisableInit;
				}
				ZNetView[] componentsInChildren = gameObject.GetComponentsInChildren<ZNetView>(includeInactive: true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					UnityEngine.Object.Destroy(componentsInChildren[j]);
				}
				ZSyncTransform[] componentsInChildren2 = gameObject.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
				for (int j = 0; j < componentsInChildren2.Length; j++)
				{
					UnityEngine.Object.Destroy(componentsInChildren2[j]);
				}
				if (effectData.m_attach)
				{
					gameObject.transform.SetParent(player.transform, worldPositionStays: true);
				}
				try
				{
					Amber(gameObject);
				}
				catch (Exception ex)
				{
					Plugin.Instance.LoggerGarden("Quest pulse: the effect could not be coloured (" + ex.Message + ").");
				}
				UnityEngine.Object.Destroy(gameObject, 6f);
			}
		}
	}

	private static Color Tinted(Color was)
	{
		float num = Mathf.Max(was.r, Mathf.Max(was.g, was.b));
		return new Color(PulseTint.r * num, PulseTint.g * num, PulseTint.b * num, was.a);
	}

	private static void TintMaterial(Material m)
	{
		if (m == null)
		{
			return;
		}
		string[] array = new string[3] { "_Color", "_TintColor", "_EmissionColor" };
		foreach (string name in array)
		{
			if (m.HasProperty(name))
			{
				m.SetColor(name, Tinted(m.GetColor(name)));
			}
		}
	}

	private static void Amber(GameObject go)
	{
		Light[] componentsInChildren = go.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].color = PulseTint;
		}
		ParticleSystem[] componentsInChildren2 = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren2)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			ParticleSystem.MinMaxGradient startColor = main.startColor;
			float a = ((startColor.mode == ParticleSystemGradientMode.Color) ? startColor.color.a : 1f);
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(PulseTint.r, PulseTint.g, PulseTint.b, a));
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			if (colorOverLifetime.enabled && colorOverLifetime.color.mode == ParticleSystemGradientMode.Gradient && colorOverLifetime.color.gradient != null)
			{
				Gradient gradient = colorOverLifetime.color.gradient;
				GradientColorKey[] colorKeys = gradient.colorKeys;
				for (int j = 0; j < colorKeys.Length; j++)
				{
					colorKeys[j].color = Tinted(colorKeys[j].color);
				}
				Gradient gradient2 = new Gradient();
				gradient2.SetKeys(colorKeys, gradient.alphaKeys);
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient2);
			}
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			if (!(component == null))
			{
				if (component.sharedMaterial != null)
				{
					TintMaterial(component.material);
				}
				if (component.trailMaterial != null)
				{
					Material material = new Material(component.trailMaterial);
					TintMaterial(material);
					component.trailMaterial = material;
				}
			}
		}
	}

	private static void TraceRead(QuestDef q, int step, ObjectiveDef o, int idx, GameObject trace)
	{
		traceIn.Remove("D:" + q.Id + "tp" + idx);
		if ((bool)trace)
		{
			QuestVisuals.Dust(trace.transform.position);
			UnityEngine.Object.Destroy(trace);
		}
		things.Remove("D:" + q.Id + "tp" + idx);
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			return;
		}
		int num = Int(q, "ti" + step);
		if (o.TrailFrom + num != idx)
		{
			return;
		}
		Vector2? vector = QuestProgress.Vec(q, "tp" + idx);
		num++;
		QuestProgress.SetVar(q, "ti" + step, num.ToString());
		if (num >= o.Count)
		{
			if (vector.HasValue && (q.Id == "troldad_02_dog_knows" || (q.Id == "troldad_05_former_home" && QuestProgress.Var(q, "v3") != "1")))
			{
				QuestProgress.SetVec(q, "site", vector.Value);
			}
			if (vector.HasValue && q.Id == "rudy_02_broken_trail")
			{
				QuestProgress.SetVec(q, "site", StagSpot(q, idx, vector.Value));
			}
			if (vector.HasValue && q.Id == "rudy_05_hunted")
			{
				QuestProgress.SetVec(q, "site", vector.Value);
			}
			QuestProgress.Advance(q);
		}
	}

	private static Vector2 StagSpot(QuestDef q, int idx, Vector2 last)
	{
		Vector2? vector = QuestProgress.Vec(q, "tp" + (idx - 1));
		System.Random random = QuestFind.LotOf(q.Id + "/stag");
		Vector2 vector2 = ((vector.HasValue && (last - vector.Value).sqrMagnitude > 1f) ? (last - vector.Value) : Vector2.right);
		float num = Mathf.Atan2(vector2.y, vector2.x) * 57.29578f;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 40; j++)
			{
				float f = ((j == 0) ? num : ((j < 25) ? (num + (float)(random.NextDouble() * 90.0 - 45.0)) : ((float)random.NextDouble() * 360f))) * (MathF.PI / 180f);
				Vector2 vector3 = last + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * 50f;
				if (IsLand(vector3, (i != 3) ? Heightmap.Biome.BlackForest : Heightmap.Biome.None, (i == 0) ? 54f : 0f, i) && PathDry(last, vector3) && (i == 3 || !NearCamp(vector3, 120f)))
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the stag lies " + 50f.ToString("F0") + " m from the last trace, at " + vector3.ToString("F0") + i switch
					{
						1 => " (its circle reaches another biome's zone)",
						2 => " (on the edge of the Black Forest)",
						3 => " (no free ground of the Black Forest there)",
						_ => "",
					} + ".");
					return vector3;
				}
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no dry land " + 50f.ToString("F0") + " m from the last trace; the stag lies at the trace.");
		return last;
	}

	private static void TickRockThings(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector3 position = player.transform.position;
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "bf" + i) != null)
			{
				continue;
			}
			Vector2? vector = QuestProgress.Vec(q, "bt" + i);
			if (!vector.HasValue)
			{
				continue;
			}
			string key = "I:" + q.Id + "#" + step + "." + i;
			if (things.TryGetValue(key, out GameObject value) && (bool)value)
			{
				continue;
			}
			Vector3 vector2 = Ground(vector.Value);
			if (QuestObjectives.Flat(vector2, position) > 75f)
			{
				continue;
			}
			if ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector2))
			{
				rockSeen.Remove(key);
				continue;
			}
			if (!Vec3(QuestProgress.Var(q, "bs" + i), out var v))
			{
				if (!rockSeen.TryGetValue(key, out var value2))
				{
					rockSeen[key] = Time.time;
					continue;
				}
				if (Time.time - value2 < 4f)
				{
					continue;
				}
				if (!RockTop(vector2, 18f, out v, out string what))
				{
					v = Dry(vector2);
					what = Tr.T("the ground (nothing loaded to stand on)");
				}
				QuestProgress.SetVar(q, "bs" + i, v.x.ToString("R", CultureInfo.InvariantCulture) + ";" + v.y.ToString("R", CultureInfo.InvariantCulture) + ";" + v.z.ToString("R", CultureInfo.InvariantCulture));
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": thing " + (i + 1) + " stands on " + what + " at " + v.ToString("F1") + ", " + (v.y - ZoneSystem.instance.GetGroundHeight(v)).ToString("F1") + " m above the ground below it, " + QuestObjectives.Flat(v, vector2).ToString("F0") + " m from its place.");
			}
			GameObject go = Laid(q, o.Look, v);
			go.layer = LayerMask.NameToLayer("piece_nonsolid");
			BoxCollider boxCollider = go.AddComponent<BoxCollider>();
			boxCollider.size = new Vector3(1.6f, 2.4f, 1.6f);
			boxCollider.center = new Vector3(0f, 1.2f, 0f);
			int kk = i;
			QuestInteract questInteract = go.AddComponent<QuestInteract>();
			questInteract.Title = QuestVisuals.TitleOf(o.Look);
			questInteract.Prompt = o.Prompt;
			questInteract.Action = (Player p) => RockThingTaken(q, step, o, kk, go, key);
			things[key] = go;
		}
	}

	private static bool RockThingTaken(QuestDef q, int step, ObjectiveDef o, int k, GameObject go, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || QuestProgress.Var(q, "bf" + k) != null)
		{
			return true;
		}
		if (QuestProgress.Blocked(new RewardDef[1]
		{
			new RewardDef(o.Item, 1)
		}))
		{
			return true;
		}
		QuestProgress.SetVar(q, "bf" + k, "1");
		QuestProgress.GiveSome(o.Item, 1);
		things.Remove(key);
		UnityEngine.Object.Destroy(go);
		int num = 0;
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "bf" + i) != null)
			{
				num++;
			}
		}
		Player.m_localPlayer?.Message(MessageHud.MessageType.Center, QuestObjectives.DisplayName(o.Item) + " " + num + " / " + o.Count);
		return true;
	}

	private static bool Vec3(string raw, out Vector3 v)
	{
		v = default;
		string[] array = raw?.Split(';');
		if (array == null || array.Length != 3 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
		{
			return false;
		}
		v = new Vector3(result, result2, result3);
		return true;
	}

	private static bool RockTop(Vector3 centre, float reach, out Vector3 spot, out string what)
	{
		spot = centre;
		what = "";
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "Default_small");
		int mask2 = LayerMask.GetMask("Default", "static_solid", "terrain", "Default_small", "piece");
		int num = LayerMask.NameToLayer("terrain");
		float num2 = float.MinValue;
		float num3 = float.MinValue;
		Vector3 vector = centre;
		string text = null;
		for (float num4 = 0f - reach; num4 <= reach; num4 += 1.5f)
		{
			for (float num5 = 0f - reach; num5 <= reach; num5 += 1.5f)
			{
				if (num4 * num4 + num5 * num5 > reach * reach || !Physics.Raycast(new Vector3(centre.x + num4, centre.y + 120f, centre.z + num5), Vector3.down, out var hitInfo, 260f, mask, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.7f || hitInfo.point.y < Sea + 0.5f || Physics.CheckCapsule(hitInfo.point + Vector3.up * 0.7f, hitInfo.point + Vector3.up * 2.2f, 0.35f, mask2, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				if (hitInfo.collider.gameObject.layer == num || (bool)hitInfo.collider.GetComponentInParent<Heightmap>())
				{
					if (hitInfo.point.y > num3)
					{
						num3 = hitInfo.point.y;
						vector = hitInfo.point;
					}
					continue;
				}
				string text2 = RockName(hitInfo.collider);
				if (text2 != null)
				{
					float num6 = hitInfo.point.y - instance.GetGroundHeight(hitInfo.point);
					if (!(num6 < 2f) && !(num6 > 30f) && hitInfo.point.y > num2)
					{
						num2 = hitInfo.point.y;
						spot = hitInfo.point;
						text = text2;
					}
				}
			}
		}
		if (text != null)
		{
			what = Tr.F("the rock {0}", text);
			return true;
		}
		if (num3 > float.MinValue)
		{
			spot = vector;
			what = Tr.F("the highest ground (no rock top within {0} m)", reach.ToString("F0"));
			return true;
		}
		return false;
	}

	private static string RockName(Collider c)
	{
		Transform transform = c.transform;
		while ((bool)transform)
		{
			string name = transform.name;
			if (name.IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("cliff", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return name.Replace("(Clone)", "");
			}
			transform = transform.parent;
		}
		return null;
	}

	private static List<Vector3> FurnaceSpots(QuestDef q, int step, ObjectiveDef o, Vector3 camp)
	{
		List<Vector3> list = new List<Vector3>();
		bool flag = true;
		for (int i = 0; i < o.Count; i++)
		{
			Vector2? vector = QuestProgress.Vec(q, "fs" + step + "." + i);
			float.TryParse(QuestProgress.Var(q, "fsy" + step + "." + i), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			if (!vector.HasValue)
			{
				flag = false;
				break;
			}
			list.Add(new Vector3(vector.Value.x, result, vector.Value.y));
		}
		if (flag)
		{
			return list;
		}
		string key = q.Id + "#" + step;
		if (!furnaceSeen.TryGetValue(key, out var value))
		{
			furnaceSeen[key] = Time.time;
			return null;
		}
		if (Time.time - value < 6f)
		{
			return null;
		}
		string[] names = new string[6] { "smelter", "charcoal_kiln", "blastfurnace", "piece_oven", "blackforge", "forge" };
		Dictionary<int, KeyValuePair<string, Vector3>> dictionary = new Dictionary<int, KeyValuePair<string, Vector3>>();
		Collider[] array = Physics.OverlapSphere(camp, 60f, -1, QueryTriggerInteraction.Collide);
		foreach (Collider collider in array)
		{
			Transform transform = (collider ? collider.transform : null);
			while (transform != null)
			{
				if (transform.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
				{
					string text = transform.name.Substring("ImmersiveTrader_Board_".Length);
					if (Array.IndexOf(names, text) >= 0)
					{
						dictionary[transform.GetInstanceID()] = new KeyValuePair<string, Vector3>(text, transform.position);
					}
					break;
				}
				transform = transform.parent;
			}
		}
		if (dictionary.Count == 0)
		{
			Transform[] array2 = UnityEngine.Object.FindObjectsOfType<Transform>();
			foreach (Transform transform2 in array2)
			{
				if (transform2.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal) && !(QuestObjectives.Flat(transform2.position, camp) > 60f))
				{
					string text2 = transform2.name.Substring("ImmersiveTrader_Board_".Length);
					if (Array.IndexOf(names, text2) >= 0)
					{
						dictionary[transform2.GetInstanceID()] = new KeyValuePair<string, Vector3>(text2, transform2.position);
					}
				}
			}
		}
		list = (from keyValuePair in dictionary.Values
			orderby Array.IndexOf(names, keyValuePair.Key), Mathf.Round(keyValuePair.Value.x * 10f), Mathf.Round(keyValuePair.Value.z * 10f)
			select keyValuePair.Value).Take(o.Count).ToList();
		int count = list.Count;
		for (int num = count; num < o.Count; num++)
		{
			float f = (float)(num - count) * MathF.PI * 2f / (float)Mathf.Max(1, o.Count - count) + 0.7f;
			Vector3 vector2 = camp + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 14f;
			list.Add(Dry(Ground(new Vector3(vector2.x, 0f, vector2.z))));
			QuestProgress.SetVar(q, "fsm" + step + "." + num, "1");
		}
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			QuestProgress.SetVec(q, "fs" + step + "." + num2, new Vector2(list[num2].x, list[num2].z));
			QuestProgress.SetVar(q, "fsy" + step + "." + num2, list[num2].y.ToString("R", CultureInfo.InvariantCulture));
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + count + " furnace(s) of the camp found within 60 m of " + camp.ToString("F0") + ((count < o.Count) ? (", " + (o.Count - count) + " of the quest's own put beside it") : "") + ".");
		return list;
	}

	private static void TickStoke(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector2? vector = QuestProgress.Vec(q, o.SiteKey);
		if (!vector.HasValue)
		{
			if (!ItBridge.TryTraderPosition(q.TraderId, out var position))
			{
				ItBridge.AskForCamps();
				return;
			}
			vector = new Vector2(position.x, position.z);
			QuestProgress.SetVec(q, o.SiteKey, vector.Value);
		}
		Vector3 vector2 = Ground(vector.Value);
		Vector3 position2 = player.transform.position;
		if (QuestObjectives.Flat(vector2, position2) > 85f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector2)))
		{
			return;
		}
		List<Vector3> list = FurnaceSpots(q, step, o, vector2);
		if (list == null)
		{
			return;
		}
		for (int i = 0; i < list.Count && i < o.Count; i++)
		{
			string key = "I:" + q.Id + "#" + step + "." + i;
			if (QuestProgress.Var(q, "fsm" + step + "." + i) != null)
			{
				Decor(q, "stove" + step + "." + i, list[i], "stove", position2);
			}
			GameObject value2;
			if (QuestProgress.Var(q, "fd" + step + "." + i) != null)
			{
				string key2 = "D:" + q.Id + "fire" + step + "." + i;
				if (!things.TryGetValue(key2, out GameObject value) || !value)
				{
					GameObject gameObject = new GameObject("IT quest furnace fire");
					gameObject.transform.position = list[i];
					QuestVisuals.Glow(gameObject, new Color(1f, 0.6f, 0.25f), new Vector3(0f, 1f, 0f), 6f, 1.1f);
					things[key2] = gameObject;
				}
			}
			else if ((!things.TryGetValue(key, out value2) || !value2) && !(QuestObjectives.Flat(list[i], position2) > 45f))
			{
				GameObject go = new GameObject("IT quest furnace");
				go.transform.position = list[i];
				go.layer = LayerMask.NameToLayer("piece_nonsolid");
				BoxCollider boxCollider = go.AddComponent<BoxCollider>();
				boxCollider.size = new Vector3(3f, 2.6f, 3f);
				boxCollider.center = new Vector3(0f, 1.1f, 0f);
				QuestInteract questInteract = go.AddComponent<QuestInteract>();
				questInteract.Title = Tr.T("Cold furnace");
				questInteract.Prompt = o.Prompt;
				int kk = i;
				questInteract.Action = (Player p) => Stoked(q, step, o, kk, go, key);
				things[key] = go;
			}
		}
	}

	private static bool Stoked(QuestDef q, int step, ObjectiveDef o, int k, GameObject go, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || QuestProgress.Var(q, "fd" + step + "." + k) != null)
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return true;
		}
		int num = QuestObjectives.ItemCount(o.NeedItem);
		if (num < o.GiveCount)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.F("Each furnace takes {0} {1}. You have {2}.", o.GiveCount, QuestObjectives.DisplayName(o.NeedItem), num));
			return true;
		}
		QuestObjectives.Take(o.NeedItem, o.GiveCount);
		QuestProgress.SetVar(q, "fd" + step + "." + k, "1");
		int num2 = Int(q, "fdone" + step) + 1;
		QuestProgress.SetVar(q, "fdone" + step, num2.ToString());
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("vfx_FireAddFuel") : null);
		if ((bool)gameObject)
		{
			UnityEngine.Object.Instantiate(gameObject, go.transform.position + Vector3.up * 1f, Quaternion.identity);
		}
		QuestInteract component = go.GetComponent<QuestInteract>();
		if ((bool)component)
		{
			UnityEngine.Object.Destroy(component);
		}
		BoxCollider component2 = go.GetComponent<BoxCollider>();
		if ((bool)component2)
		{
			UnityEngine.Object.Destroy(component2);
		}
		things.Remove(key);
		QuestVisuals.Glow(go, new Color(1f, 0.6f, 0.25f), new Vector3(0f, 1f, 0f), 6f, 1.1f);
		things["D:" + q.Id + "fire" + step + "." + k] = go;
		if (num2 >= o.Count)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.F("All {0} furnaces are burning.", o.Count));
			QuestProgress.Advance(q);
		}
		else
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.F("The furnace roars. {0} / {1} lit.", num2, o.Count));
		}
		return true;
	}

	private static void BarrelWaves(Player player)
	{
		QuestDef questDef = QuestCatalog.Get("bjarki_03_kelp_barrels");
		if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active || WorldGenerator.instance == null || ZNetScene.instance == null)
		{
			return;
		}
		int num = Mathf.Min(QuestObjectives.ItemCount("IT_BjarkiBarrel"), BarrelWavesOf.Length);
		int num2 = Int(questDef, "bw");
		if (num <= num2)
		{
			return;
		}
		Vector3 position = player.transform.position;
		if (WorldGenerator.instance.GetHeight(position.x, position.z) > Sea - 3f)
		{
			return;
		}
		Ship ship = player.GetControlledShip() ?? player.GetStandingOnShip();
		Vector3 vector = (ship ? ship.transform.forward : player.transform.forward);
		vector.y = 0f;
		vector.Normalize();
		for (int i = num2; i < num; i++)
		{
			int num3 = 0;
			string[] array = BarrelWavesOf[i];
			foreach (string text in array)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(text);
				if (!prefab)
				{
					Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": sea creature '" + text + "' not found, skipped.");
					continue;
				}
				Vector3 vector2 = position + vector * 50f;
				for (int k = 0; k < 24; k++)
				{
					Vector3 vector3 = position + Quaternion.Euler(0f, UnityEngine.Random.Range(-110f, 110f), 0f) * vector * UnityEngine.Random.Range(42f, 66f);
					if (WorldGenerator.instance.GetHeight(vector3.x, vector3.z) < Sea - 5f)
					{
						vector2 = vector3;
						break;
					}
				}
				vector2.y = Floating.GetLiquidLevel(vector2) - 1.2f;
				GameObject gameObject = UnityEngine.Object.Instantiate(prefab, vector2, Quaternion.LookRotation(-vector));
				BaseAI component = gameObject.GetComponent<BaseAI>();
				if ((bool)component)
				{
					component.Alert();
				}
				QuestDungeon.Remember(questDef, "bw." + i + "." + num3, gameObject);
				num3++;
			}
			Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": barrel " + (i + 1) + " lifted, " + num3 + " sea creature(s) rise.");
		}
		QuestProgress.SetVar(questDef, "bw", num.ToString());
		player.Message(MessageHud.MessageType.Center, num switch
		{
			2 => Tr.T("The sea heaves. Something big has woken."),
			1 => Tr.T("The water begins to boil round the boat."),
			_ => Tr.T("The water goes black and cold. The worst of them has found you."),
		});
	}

	private static LiquidVolume TarOf(Vector3 pit)
	{
		if ((bool)tarCache && Time.time - tarCacheAt < 3f)
		{
			return tarCache;
		}
		tarCacheAt = Time.time;
		tarCache = null;
		float num = 1600f;
		foreach (LiquidVolume item in Alive<LiquidVolume>.All())
		{
			if ((bool)item && item.m_liquidType == LiquidType.Tar)
			{
				float sqrMagnitude = new Vector2(item.transform.position.x - pit.x, item.transform.position.z - pit.z).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					tarCache = item;
				}
			}
		}
		return tarCache;
	}

	private static float TarDepth(LiquidVolume lv, Vector3 spot)
	{
		float groundHeight = ZoneSystem.instance.GetGroundHeight(spot);
		return lv.GetSurface(new Vector3(spot.x, groundHeight, spot.z)) - groundHeight;
	}

	private static Vector3 ChooseBookSpot(LiquidVolume lv)
	{
		Vector3 position = lv.transform.position;
		position.y = 0f;
		Vector3? vector = null;
		float num = float.MaxValue;
		Vector3? vector2 = null;
		float num2 = float.MaxValue;
		Vector2[] array = new Vector2[8]
		{
			new Vector2(4f, 0f),
			new Vector2(-4f, 0f),
			new Vector2(0f, 4f),
			new Vector2(0f, -4f),
			new Vector2(3f, 3f),
			new Vector2(-3f, -3f),
			new Vector2(3f, -3f),
			new Vector2(-3f, 3f)
		};
		for (int i = -16; i <= 16; i++)
		{
			for (int j = -16; j <= 16; j++)
			{
				Vector3 vector3 = position + new Vector3(i, 0f, j);
				float num3 = TarDepth(lv, vector3);
				if (num3 > 0.05f && num3 < num2)
				{
					num2 = num3;
					vector2 = vector3;
				}
				if (num3 < 0.3f || num3 > 0.7f)
				{
					continue;
				}
				bool flag = false;
				Vector2[] array2 = array;
				for (int k = 0; k < array2.Length; k++)
				{
					Vector2 vector4 = array2[k];
					if (TarDepth(lv, vector3 + new Vector3(vector4.x, 0f, vector4.y)) < 0.05f)
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					float num4 = Mathf.Abs(num3 - 0.45f);
					if (num4 < num)
					{
						num = num4;
						vector = vector3;
					}
				}
			}
		}
		Vector3 vector5 = vector ?? vector2 ?? position;
		vector5.y = ZoneSystem.instance.GetGroundHeight(vector5);
		Plugin.Instance.LoggerGarden("Quest tar pit: the book lies at " + vector5.ToString("F1") + " under " + TarDepth(lv, vector5).ToString("F2") + " m of tar (" + (vector.HasValue ? ("a spot " + 0.45f + " m deep near the shore") : (vector2.HasValue ? "the thinnest covered spot" : "the pit is bare")) + ").");
		return vector5;
	}

	private static void TickTarBook(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector2? vector = QuestProgress.Vec(q, o.SiteKey);
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 pit = new Vector3(vector.Value.x, 0f, vector.Value.y);
		Vector3 position = player.transform.position;
		if (QuestObjectives.Flat(pit, position) > 80f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(pit)))
		{
			return;
		}
		LiquidVolume liquidVolume = TarOf(pit);
		Vector2? vector2 = QuestProgress.Vec(q, "bk" + step);
		Vector3 spot;
		if (vector2.HasValue)
		{
			float.TryParse(QuestProgress.Var(q, "bky" + step), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			spot = new Vector3(vector2.Value.x, result, vector2.Value.y);
		}
		else
		{
			if (!liquidVolume)
			{
				return;
			}
			spot = ChooseBookSpot(liquidVolume);
			QuestProgress.SetVec(q, "bk" + step, new Vector2(spot.x, spot.z));
			QuestProgress.SetVar(q, "bky" + step, spot.y.ToString("R", CultureInfo.InvariantCulture));
		}
		Decor(q, "tarbook" + step, spot, o.Look ?? "tarbook", position, lay: false);
		if (CampGroundPad.TryGround(spot, out var height))
		{
			spot = new Vector3(spot.x, height, spot.z);
			if (things.TryGetValue("D:" + q.Id + "tarbook" + step, out GameObject value) && (bool)value)
			{
				value.transform.position = spot;
			}
			if (things.TryGetValue("I:" + q.Id + "#" + step, out GameObject value2) && (bool)value2)
			{
				value2.transform.position = spot;
			}
		}
		string key = "I:" + q.Id + "#" + step;
		bool num = (bool)liquidVolume && TarDepth(liquidVolume, spot) <= 0.35f;
		bool flag = things.TryGetValue(key, out GameObject value3) && (bool)value3;
		if (!num)
		{
			if (flag)
			{
				things.Remove(key);
				UnityEngine.Object.Destroy(value3);
			}
		}
		else if (!flag)
		{
			GameObject go = new GameObject("IT quest tar book");
			go.transform.position = spot;
			go.layer = LayerMask.NameToLayer("piece_nonsolid");
			BoxCollider boxCollider = go.AddComponent<BoxCollider>();
			boxCollider.size = new Vector3(1.8f, 1.2f, 1.8f);
			boxCollider.center = new Vector3(0f, 0.45f, 0f);
			QuestInteract questInteract = go.AddComponent<QuestInteract>();
			questInteract.Title = Tr.T("Ragnar's book");
			questInteract.Prompt = o.Prompt;
			questInteract.Action = (Player p) => TarBookTaken(q, step, o, pit, spot, go, key);
			things[key] = go;
		}
	}

	private static bool TarBookTaken(QuestDef q, int step, ObjectiveDef o, Vector3 pit, Vector3 spot, GameObject go, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return true;
		}
		LiquidVolume liquidVolume = TarOf(pit);
		if (!liquidVolume || TarDepth(liquidVolume, spot) > 0.35f)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.T("The book is still under the tar."));
			return true;
		}
		if (QuestProgress.Blocked(QuestProgress.StepGives(q, o)))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(o.GiveItem))
		{
			QuestProgress.GiveSome(o.GiveItem, o.GiveCount);
		}
		things.Remove(key);
		UnityEngine.Object.Destroy(go);
		string key2 = "D:" + q.Id + "tarbook" + step;
		if (things.TryGetValue(key2, out GameObject value))
		{
			things.Remove(key2);
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		localPlayer.Message(MessageHud.MessageType.Center, Tr.T("You fish the book out of the tar."));
		QuestProgress.Advance(q);
		return true;
	}

	private static void TickGroup(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (q.Id == "rudy_05_hunted")
		{
			CryptEntrance(q);
		}
		Vector2? vector = QuestProgress.Vec(q, o.SiteKey);
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 vector2 = (string.IsNullOrEmpty(o.Look) ? Ground(vector.Value) : Dry(Ground(vector.Value)));
		Vector3 position = player.transform.position;
		string g = (string.IsNullOrEmpty(o.Group) ? ("kg" + step) : o.Group);
		if (!string.IsNullOrEmpty(o.Look))
		{
			Decor(q, "grp" + step, vector2, o.Look, position);
		}
		if (QuestProgress.Var(q, g + ".n") == null)
		{
			ObjectiveDef objectiveDef = ((o.Spawns.Count > 0) ? o : q.Objectives.FirstOrDefault((ObjectiveDef x) => x.Group == g && x.Spawns.Count > 0));
			if (objectiveDef == null || QuestObjectives.Flat(vector2, position) > ((o.Wake > 0f) ? o.Wake : o.Radius))
			{
				return;
			}
			if (o.SpawnDelay > 0f)
			{
				if (!float.TryParse(QuestProgress.Var(q, g + ".ready"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					result = Time.time + o.SpawnDelay;
					QuestProgress.SetVar(q, g + ".ready", result.ToString("R", CultureInfo.InvariantCulture));
				}
				if (Time.time < result)
				{
					return;
				}
			}
			if (!(q.Id == "rudy_05_hunted") || ((bool)ZNetScene.instance && ZNetScene.instance.IsAreaReady(vector2)))
			{
				if (objectiveDef == o)
				{
					SpawnGroup(q, g, vector2, o.Spawns, o.SpawnMin, o.SpawnMax);
					SpawnExtras(q, g, o, vector2);
				}
				else
				{
					SpawnGroup(q, g, vector2, objectiveDef.Spawns, (objectiveDef.Kind == ObjectiveKind.HideNear) ? 24f : objectiveDef.SpawnMin, (objectiveDef.Kind == ObjectiveKind.HideNear) ? 32f : objectiveDef.SpawnMax);
				}
			}
			return;
		}
		int num = Int(q, g + ".n");
		int num2 = 0;
		if (o.AnyKills.Count > 0)
		{
			TickAnyKills(player, q, step, o, g, num, vector2, position);
			return;
		}
		if (q.Id == "grelka_03_marble_caravan" && g.StartsWith("cvwave", StringComparison.Ordinal) && num > 0 && step > 0 && q.Objectives[step - 1].Ambush)
		{
			bool flag = true;
			for (int num3 = 0; (num3 < num) & flag; num3++)
			{
				string text = g + "." + num3;
				if (!QuestObjectives.Lost(q, text) && (QuestProgress.Var(q, text + ".seen") != null || !QuestObjectives.Gone(q, text)))
				{
					flag = false;
				}
			}
			if (flag)
			{
				foreach (string item in QuestProgress.VarNames(q).ToList())
				{
					if (item.StartsWith(g + ".", StringComparison.Ordinal))
					{
						QuestProgress.SetVar(q, item, null);
					}
				}
				QuestProgress.SetVar(q, "amb" + (step - 1), null);
				QuestProgress.SetStep(q, step - 1);
				player.Message(MessageHud.MessageType.Center, Tr.T("The Dvergr are calling for you again."));
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": every attacker of " + g + " was gone without a kill (a relog?): back to the talk with the dwarf (step " + (step - 1) + ").");
				return;
			}
		}
		for (int num4 = 0; num4 < num; num4++)
		{
			QuestKillRange.Watch(player, q, g + "." + num4);
		}
		int num5 = 0;
		for (int num6 = 0; num6 < num; num6++)
		{
			if (QuestObjectives.Killed(q, g + "." + num6) && !QuestKillRange.Missed(q, g + "." + num6))
			{
				num5++;
			}
		}
		if (num5 > Int(q, g + ".dead"))
		{
			QuestProgress.SetVar(q, g + ".dead", num5.ToString());
		}
		if (num > 0 && num5 >= num)
		{
			DespawnExtras(q, g);
			QuestProgress.Advance(q);
		}
		else
		{
			if (QuestObjectives.Flat(vector2, position) > 150f || player.InInterior())
			{
				return;
			}
			for (int num7 = 0; num7 < num; num7++)
			{
				string text2 = g + "." + num7;
				QuestObjectives.MarkSeen(q, text2);
				QuestObjectives.NoteAlive(q, text2);
				if (QuestProgress.Var(q, text2 + ".seen") == null && QuestObjectives.Gone(q, text2) && !QuestObjectives.AllowRespawn(q, g))
				{
					QuestProgress.SetVar(q, text2 + ".seen", "1");
				}
				else if (QuestProgress.Var(q, text2 + ".seen") == null && QuestObjectives.Gone(q, text2))
				{
					QuestProgress.SetVar(q, g + ".n", null);
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": a creature of group " + g + " vanished right after spawning, spawning the group again.");
					return;
				}
				if (QuestObjectives.Lost(q, text2))
				{
					if (QuestObjectives.Flat(vector2, position) > 80f)
					{
						continue;
					}
					if (QuestObjectives.AllowRespawn(q, g + ".lost", 6) && Replace(player, q, o, g, num7, vector2))
					{
						Plugin.Instance.LoggerGarden("Quest " + q.Id + ": creature " + num7 + " of group " + g + " was gone without a kill (relog or distance), made again.");
						continue;
					}
				}
				if (QuestObjectives.Dead(q, text2) && (!QuestKillRange.Missed(q, text2) || !Replace(player, q, o, g, num7, vector2)))
				{
					num2++;
				}
			}
			QuestProgress.SetVar(q, g + ".dead", num2.ToString());
			if (num2 >= num)
			{
				DespawnExtras(q, g);
				QuestProgress.Advance(q);
			}
		}
	}

	private static void TickAnyKills(Player player, QuestDef q, int step, ObjectiveDef o, string g, int n, Vector3 sp, Vector3 pos)
	{
		if (QuestProgress.Var(q, "kills" + step) == null)
		{
			QuestProgress.SetVar(q, "kills" + step, Int(q, g + ".dead").ToString());
		}
		int num = Mathf.Min(Int(q, "kills" + step), n);
		QuestProgress.SetVar(q, g + ".dead", num.ToString());
		if (num >= n)
		{
			DespawnExtras(q, g);
			QuestProgress.Advance(q);
			return;
		}
		string key = q.Id + "|" + g;
		if (QuestObjectives.Flat(sp, pos) > 80f || player.InInterior())
		{
			anyShortSince.Remove(key);
			return;
		}
		int num2 = 0;
		List<int> list = new List<int>();
		for (int i = 0; i < n; i++)
		{
			string key2 = g + "." + i;
			QuestObjectives.MarkSeen(q, key2);
			QuestObjectives.NoteAlive(q, key2);
			if (QuestObjectives.Gone(q, key2))
			{
				list.Add(i);
			}
			else
			{
				num2++;
			}
		}
		int num3 = Mathf.Min(n - num - num2, list.Count);
		float value;
		if (num3 <= 0)
		{
			anyShortSince.Remove(key);
		}
		else if (!anyShortSince.TryGetValue(key, out value))
		{
			anyShortSince[key] = Time.time;
		}
		else
		{
			if (Time.time - value < 5f || (anyNext.TryGetValue(key, out var value2) && Time.time < value2))
			{
				return;
			}
			anyNext[key] = Time.time + 20f;
			anyShortSince.Remove(key);
			int num4 = 0;
			foreach (int item in list)
			{
				if (num4 >= num3)
				{
					break;
				}
				SpawnDef spawnDef = null;
				int num5 = 0;
				foreach (SpawnDef spawn in o.Spawns)
				{
					if (item < num5 + spawn.Count)
					{
						spawnDef = spawn;
						break;
					}
					num5 += spawn.Count;
				}
				if (spawnDef != null && SpawnOne(q, g + "." + item, sp, spawnDef, o.SpawnMin, o.SpawnMax))
				{
					num4++;
				}
			}
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + num + "/" + n + " killed and only " + num2 + " of the quest's own alive at the site; " + num4 + " made again.");
		}
	}

	private static void TickHide(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector2? vector = QuestProgress.Vec(q, o.SiteKey);
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 vector2 = Ground(vector.Value);
		Decor(q, "bait", vector2, "bait", player.transform.position);
		if (!(QuestObjectives.Flat(vector2, player.transform.position) > o.Radius) && player.IsCrouching())
		{
			float num = Float(q, "hide" + step) + 0.25f;
			QuestProgress.SetVar(q, "hide" + step, num.ToString("R", CultureInfo.InvariantCulture));
			if (!(num < o.Seconds))
			{
				SpawnGroup(q, o.Group, vector2, o.Spawns, 24f, 32f);
				QuestProgress.Advance(q);
			}
		}
	}

	private static GameObject ResolveCreature(string name)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject prefab = instance.GetPrefab(name);
		if ((bool)prefab)
		{
			return prefab;
		}
		if (name == "IT_StoneStag")
		{
			return instance.GetPrefab("Deer");
		}
		if (name == "IT_StoneGreyling")
		{
			return instance.GetPrefab("Greyling");
		}
		return null;
	}

	private static void SpawnExtras(QuestDef q, string g, ObjectiveDef o, Vector3 center)
	{
		if (o.Extras.Count == 0)
		{
			return;
		}
		DespawnExtras(q, g);
		List<GameObject> list = new List<GameObject>();
		extras[q.Id + "/" + g] = list;
		foreach (SpawnDef extra in o.Extras)
		{
			for (int i = 0; i < extra.Count; i++)
			{
				GameObject gameObject = ResolveCreature(extra.Prefab);
				if (!gameObject)
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": creature prefab '" + extra.Prefab + "' not found.");
					continue;
				}
				Player localPlayer = Player.m_localPlayer;
				Vector3 vector = (localPlayer ? localPlayer.transform.position : center);
				bool flag = false;
				Vector3 spot = default;
				int num = 0;
				while (!flag && num < 8)
				{
					flag = GroundSpot(center, o.SpawnMin, o.SpawnMax, 0.7f, out spot, gameObject) && (!localPlayer || QuestObjectives.Flat(spot, vector) >= 10f);
					num++;
				}
				if (!flag)
				{
					spot = AwaySide(center, vector, o.SpawnMax, localPlayer);
				}
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
				Character component = gameObject2.GetComponent<Character>();
				if ((bool)component)
				{
					component.SetLevel(extra.Level);
				}
				BaseAI component2 = gameObject2.GetComponent<BaseAI>();
				if ((bool)component2)
				{
					component2.Alert();
				}
				list.Add(gameObject2);
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + list.Count + " attackers came with group " + g + " (they do not count).");
	}

	private static void DespawnExtras(QuestDef q, string g)
	{
		if (!extras.TryGetValue(q.Id + "/" + g, out List<GameObject> value))
		{
			return;
		}
		extras.Remove(q.Id + "/" + g);
		foreach (GameObject item in value)
		{
			if ((bool)item)
			{
				ZNetView component = item.GetComponent<ZNetView>();
				if ((bool)component && component.IsValid() && (bool)ZNetScene.instance)
				{
					ZNetScene.instance.Destroy(item);
				}
				else
				{
					UnityEngine.Object.Destroy(item);
				}
			}
		}
	}

	private static void SpawnGroup(QuestDef q, string g, Vector3 center, List<SpawnDef> spawns, float minR, float maxR)
	{
		int num = 0;
		foreach (SpawnDef spawn in spawns)
		{
			for (int i = 0; i < spawn.Count; i++)
			{
				if (SpawnOne(q, g + "." + num, center, spawn, minR, maxR))
				{
					num++;
				}
			}
		}
		QuestProgress.SetVar(q, g + ".n", num.ToString());
		QuestProgress.SetVar(q, g + ".dead", "0");
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": group " + g + " spawned (" + num + " creatures) around " + center.ToString("F0") + ".");
	}

	private static bool SpawnOne(QuestDef q, string key, Vector3 center, SpawnDef s, float minR, float maxR)
	{
		GameObject gameObject = ResolveCreature(s.Prefab);
		if (!gameObject)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": creature prefab '" + s.Prefab + "' not found.");
			return false;
		}
		bool flag = q.Id == "grelka_03_marble_caravan" && key.StartsWith("cvwave");
		Player player = Player.m_localPlayer;
		Vector3 goal = (player ? player.transform.position : center);
		Vector3 spot;
		if (flag)
		{
			if (!AttackSpot(q, center, gameObject, minR, maxR, out spot))
			{
				bool flag2 = ApproachSpot(center, minR, maxR, out spot);
				if (!flag2 && !GroundSpot(center, minR, maxR, 0.7f, out spot, gameObject))
				{
					spot = center + Vector3.up * 0.5f + Vector3.forward * minR;
				}
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no walkable spot (by the game's pathfinding) for " + key + " (" + s.Prefab + "); " + (flag2 ? "a spot with a clear line" : "any ground") + " " + Vector3.Distance(spot, center).ToString("F0") + " m out is used.");
			}
			if (!Far(spot))
			{
				spot = AwaySide(center, goal, maxR, player);
			}
		}
		else if (q.Id == "troldad_03_clan_remains")
		{
			bool flag3 = WalkInSpot(goal, center, gameObject, minR, maxR, out spot, 10f);
			int num = 0;
			while (!flag3 && num < 8)
			{
				flag3 = ApproachSpot(center, minR, maxR, out spot) && Far(spot);
				num++;
			}
			int num2 = 0;
			while (!flag3 && num2 < 8)
			{
				flag3 = GroundSpot(center, minR, maxR, 0.7f, out spot, gameObject) && Far(spot);
				num2++;
			}
			if (!flag3)
			{
				Vector3 vector = center - goal;
				vector.y = 0f;
				vector = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
				spot = center + vector * maxR;
				spot.y = ZoneSystem.instance.GetGroundHeight(spot) + 0.3f;
			}
		}
		else
		{
			bool flag4 = false;
			spot = default;
			int num3 = 0;
			while (!flag4 && num3 < 8)
			{
				flag4 = GroundSpot(center, minR, maxR, 0.7f, out spot, gameObject) && Far(spot);
				num3++;
			}
			if (!flag4)
			{
				spot = AwaySide(center, goal, maxR, player);
			}
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
		Character component = gameObject2.GetComponent<Character>();
		if ((bool)component)
		{
			component.SetLevel(s.Level);
		}
		BaseAI component2 = gameObject2.GetComponent<BaseAI>();
		if ((bool)component2)
		{
			component2.Alert();
		}
		if ((bool)component2 && q.Id == "rudy_03_bait")
		{
			component2.SetHuntPlayer(hunt: true);
		}
		if ((bool)component2 && q.Id == "hrothgar_01_eyes_in_the_walls" && (bool)player)
		{
			component2.SetHuntPlayer(hunt: true);
			MonsterAI monsterAI = component2 as MonsterAI;
			bool flag5 = monsterAI != null && MonsterTarget != null;
			if (flag5)
			{
				MonsterTarget.Invoke(monsterAI, new object[1] { player });
			}
			ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": " + s.Prefab + " came " + QuestObjectives.Flat(spot, player.transform.position).ToString("F0") + " m from the player: alerted " + (component2.IsAlerted() ? "yes" : "no") + ", hunts the player yes, the player is its target " + (flag5 ? "yes" : "no (the game's SetTarget was not found)") + ".");
		}
		if (flag)
		{
			MonsterAI component3 = gameObject2.GetComponent<MonsterAI>();
			if (component3 != null && things.TryGetValue("D:" + q.Id + "@cv", out GameObject value) && (bool)value)
			{
				component3.SetFollowTarget(value);
			}
			CampLeash campLeash = gameObject2.AddComponent<CampLeash>();
			campLeash.Camp = center;
			campLeash.QuestId = q.Id;
		}
		QuestDungeon.Remember(q, key, gameObject2);
		return true;
		bool Far(Vector3 there)
		{
			if ((bool)player)
			{
				return QuestObjectives.Flat(there, goal) >= 10f;
			}
			return true;
		}
	}

	private static bool WalkInSpot(Vector3 goal, Vector3 center, GameObject prefab, float minR, float maxR, out Vector3 spot, float keep = 0f)
	{
		spot = default;
		if (Pathfinding.instance == null || Flies(prefab))
		{
			return false;
		}
		walkUsed.RemoveAll((KeyValuePair<float, Vector3> u) => Time.time - u.Key > 10f);
		Pathfinding.AgentType agent = AgentOf(prefab);
		List<Vector3> scratch = new List<Vector3>();
		int num = 0;
		foreach (Vector3 c in AttackCandidates(center, minR, maxR))
		{
			if (num++ > 40)
			{
				break;
			}
			if (!walkUsed.Any((KeyValuePair<float, Vector3> u) => (u.Value - c).sqrMagnitude < 9f) && (!(keep > 0f) || !(QuestObjectives.Flat(c, goal) < keep)) && WalkableFrom(c, goal, agent, scratch, out var on))
			{
				walkUsed.Add(new KeyValuePair<float, Vector3>(Time.time, on));
				spot = on + Vector3.up * 0.1f;
				return true;
			}
		}
		return false;
	}

	internal static void ResetAttackPool()
	{
		attackPool.Clear();
		attackUsed.Clear();
	}

	private static Pathfinding.AgentType AgentOf(GameObject creature)
	{
		BaseAI baseAI = (creature ? creature.GetComponent<BaseAI>() : null);
		if (!(baseAI != null))
		{
			return Pathfinding.AgentType.Humanoid;
		}
		return baseAI.m_pathAgentType;
	}

	private static bool Flies(GameObject creature)
	{
		Character character = (creature ? creature.GetComponent<Character>() : null);
		if (character != null)
		{
			return character.m_flying;
		}
		return false;
	}

	private static Vector3 AttackGoal(string questId, Vector3 camp)
	{
		if (!things.TryGetValue("D:" + questId + "@cv", out GameObject value) || !value)
		{
			return camp;
		}
		return value.transform.position;
	}

	private static bool WalkableFrom(Vector3 spot, Vector3 goal, Pathfinding.AgentType agent, List<Vector3> scratch, out Vector3 on)
	{
		on = spot;
		Pathfinding instance = Pathfinding.instance;
		if (instance == null)
		{
			return false;
		}
		if (!instance.GetPath(spot, goal, scratch, agent, requireFullPath: true, cleanup: false) || scratch.Count == 0)
		{
			return false;
		}
		Vector3 vector = scratch[0];
		if (Vector2.Distance(new Vector2(vector.x, vector.z), new Vector2(spot.x, spot.z)) > 1.5f || Mathf.Abs(vector.y - spot.y) > 1.5f)
		{
			return false;
		}
		on = vector;
		return true;
	}

	private static List<Vector3> AttackCandidates(Vector3 camp, float minR, float maxR)
	{
		List<Vector3> list = new List<Vector3>();
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return list;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		float num = UnityEngine.Random.value * 360f;
		for (float num2 = minR; num2 <= maxR + 0.01f; num2 += 4f)
		{
			for (int i = 0; i < 24; i++)
			{
				Vector3 vector = camp + Quaternion.Euler(0f, num + (float)i * 15f, 0f) * Vector3.forward * num2;
				if (instance.GetGroundHeight(vector, out var height) && !(height < Sea + 0.5f))
				{
					vector.y = height;
					if (!(Mathf.Abs(instance.GetGroundHeight(vector + Vector3.right * 1.5f) - height) > 1.2f) && !(Mathf.Abs(instance.GetGroundHeight(vector + Vector3.forward * 1.5f) - height) > 1.2f) && !Physics.CheckCapsule(vector + Vector3.up * 1.1f, vector + Vector3.up * 2.2f, 0.7f, mask))
					{
						list.Add(vector);
					}
				}
			}
		}
		for (int num3 = list.Count - 1; num3 > 0; num3--)
		{
			int index = UnityEngine.Random.Range(0, num3 + 1);
			Vector3 value = list[num3];
			list[num3] = list[index];
			list[index] = value;
		}
		return list;
	}

	private static void FillAttackPool(string questId, Vector3 camp, float minR, float maxR, Pathfinding.AgentType agent, int want)
	{
		if (Pathfinding.instance == null)
		{
			return;
		}
		if (!attackPool.TryGetValue(agent, out List<Vector3> value))
		{
			value = new List<Vector3>();
			attackPool[agent] = value;
		}
		if (value.Count >= want)
		{
			return;
		}
		Vector3 goal = AttackGoal(questId, camp);
		List<Vector3> scratch = new List<Vector3>();
		int num = 0;
		foreach (Vector3 item in AttackCandidates(camp, minR, maxR))
		{
			if (value.Count >= want || num++ > 80)
			{
				break;
			}
			if (WalkableFrom(item, goal, agent, scratch, out var on))
			{
				value.Add(on);
			}
		}
	}

	private static void PrimeAttackArea(string questId, Vector3 camp, float minR, float maxR, List<GameObject> prefabs)
	{
		if (Pathfinding.instance == null)
		{
			return;
		}
		Vector3 to = AttackGoal(questId, camp);
		List<Vector3> path = new List<Vector3>();
		foreach (Pathfinding.AgentType item in prefabs.Where((GameObject p) => !Flies(p)).Select(AgentOf).Distinct()
			.ToList())
		{
			int num = 0;
			foreach (Vector3 item2 in AttackCandidates(camp, minR, maxR))
			{
				if (num++ >= 40)
				{
					break;
				}
				Pathfinding.instance.GetPath(item2, to, path, item, requireFullPath: true, cleanup: false);
			}
		}
	}

	private static bool AttackSpot(QuestDef q, Vector3 camp, GameObject prefab, float minR, float maxR, out Vector3 spot)
	{
		spot = default;
		if (Flies(prefab))
		{
			foreach (Vector3 c in AttackCandidates(camp, minR, maxR))
			{
				if (!attackUsed.Any((Vector3 u) => (u - c).sqrMagnitude < 16f))
				{
					attackUsed.Add(c);
					spot = c + Vector3.up * 4f;
					return true;
				}
			}
			return false;
		}
		Pathfinding.AgentType agentType = AgentOf(prefab);
		if (!attackPool.TryGetValue(agentType, out List<Vector3> value) || value.Count == 0)
		{
			FillAttackPool(q.Id, camp, minR, maxR, agentType, 10);
			if (!attackPool.TryGetValue(agentType, out value) || value.Count == 0)
			{
				FillAttackPool(q.Id, camp, 25f, 70f, agentType, 10);
			}
			attackPool.TryGetValue(agentType, out value);
		}
		if (value == null)
		{
			return false;
		}
		for (int num = 0; num < value.Count; num++)
		{
			Vector3 p = value[num];
			if (!attackUsed.Any((Vector3 u) => (u - p).sqrMagnitude < 9f))
			{
				value.RemoveAt(num);
				attackUsed.Add(p);
				spot = p + Vector3.up * 0.1f;
				return true;
			}
		}
		return false;
	}

	internal static bool RescueSpot(string questId, GameObject creature, Vector3 camp, out Vector3 spot)
	{
		spot = default;
		if (Pathfinding.instance == null || creature == null)
		{
			return false;
		}
		Pathfinding.AgentType agent = AgentOf(creature);
		Vector3 goal = AttackGoal(questId, camp);
		List<Vector3> scratch = new List<Vector3>();
		int num = 0;
		foreach (Vector3 item in AttackCandidates(camp, 26f, 40f))
		{
			if (num++ > 60)
			{
				break;
			}
			if (WalkableFrom(item, goal, agent, scratch, out var on))
			{
				spot = on + Vector3.up * 0.1f;
				Plugin.Instance.LoggerGarden("Quest " + questId + ": " + creature.name + " was stuck or far from the camp, put on a walkable spot " + Vector3.Distance(spot, camp).ToString("F0") + " m from it.");
				return true;
			}
		}
		return false;
	}

	internal static bool ApproachSpot(Vector3 camp, float minR, float maxR, out Vector3 spot)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small");
		int layerMask = mask | LayerMask.GetMask("terrain");
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return false;
		}
		for (int i = 0; i < 90; i++)
		{
			Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
			if (!Physics.Raycast(camp + vector * UnityEngine.Random.Range(minR, maxR) + Vector3.up * 60f, Vector3.down, out var hitInfo, 120f, layerMask))
			{
				continue;
			}
			Vector3 point = hitInfo.point;
			if (hitInfo.normal.y < 0.75f || point.y < Sea + 0.3f || Mathf.Abs(point.y - instance.GetGroundHeight(point)) > 1f || Physics.CheckCapsule(point + Vector3.up * 1.1f, point + Vector3.up * 2.3f, 0.7f, mask) || Physics.Linecast(point + Vector3.up * 1.2f, new Vector3(camp.x, point.y + 1.2f, camp.z), mask))
			{
				continue;
			}
			bool flag = true;
			float num = point.y;
			int num2 = Mathf.CeilToInt(Vector3.Distance(point, camp) / 4f);
			for (int j = 1; (j <= num2) & flag; j++)
			{
				Vector3 p = Vector3.Lerp(point, camp, (float)j / (float)num2);
				float groundHeight = instance.GetGroundHeight(p);
				if (Mathf.Abs(groundHeight - num) > 1.5f || groundHeight < Sea + 0.2f)
				{
					flag = false;
				}
				num = groundHeight;
			}
			if (flag)
			{
				spot = point + Vector3.up * 0.3f;
				return true;
			}
		}
		return false;
	}

	private static bool Replace(Player player, QuestDef q, ObjectiveDef o, string g, int k, Vector3 sp)
	{
		List<SpawnDef> list = ((o.Spawns.Count > 0) ? o.Spawns : q.Objectives.FirstOrDefault((ObjectiveDef x) => x.Group == g && x.Spawns.Count > 0)?.Spawns);
		SpawnDef spawnDef = null;
		int num = 0;
		if (list != null)
		{
			foreach (SpawnDef item in list)
			{
				if (k < num + item.Count)
				{
					spawnDef = item;
					break;
				}
				num += item.Count;
			}
		}
		if (spawnDef == null)
		{
			return false;
		}
		if (QuestObjectives.Flat(sp, player.transform.position) > 80f)
		{
			return true;
		}
		if (!SpawnOne(q, g + "." + k, sp, spawnDef, o.SpawnMin, o.SpawnMax))
		{
			return false;
		}
		QuestKillRange.Tell(player);
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": creature " + k + " of group " + g + " died more than 100 m from the player or to another monster, spawning it again.");
		return true;
	}

	private static Vector3 AwaySide(Vector3 center, Vector3 goal, float maxR, Player player)
	{
		Vector3 vector = center - goal;
		vector.y = 0f;
		vector = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
		Vector3 vector2 = center + vector * maxR;
		vector2.y = Mathf.Max(ZoneSystem.instance.GetGroundHeight(vector2), Sea) + 0.3f;
		if ((bool)player && QuestObjectives.Flat(vector2, goal) < 10f)
		{
			vector2 = goal + vector * 10f + Vector3.up * 0.5f;
		}
		return vector2;
	}

	private static bool GroundSpot(Vector3 center, float minR, float maxR, float radius, out Vector3 spot, GameObject creature = null)
	{
		spot = default;
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "terrain", "piece");
		Character character = (creature ? creature.GetComponent<Character>() : null);
		float num = (((bool)character && !character.m_flying) ? Mathf.Max(0f, character.m_swimDepth - 0.4f) : float.MaxValue);
		for (int i = 0; i < 60; i++)
		{
			Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
			if (Physics.Raycast(center + vector * UnityEngine.Random.Range(minR, maxR) + Vector3.up * 40f, Vector3.down, out var hitInfo, 80f, mask) && !(Mathf.Abs(hitInfo.point.y - ZoneSystem.instance.GetGroundHeight(hitInfo.point)) > 1.5f) && !(Sea - hitInfo.point.y > num) && (!creature || !EffectArea.IsPointInsideArea(hitInfo.point, EffectArea.Type.PlayerBase)) && !Physics.CheckCapsule(hitInfo.point + Vector3.up * (radius + 0.4f), hitInfo.point + Vector3.up * 2.4f, radius, mask))
			{
				spot = hitInfo.point + Vector3.up * 0.3f;
				return true;
			}
		}
		return false;
	}

	private static List<Vector3> NoteSpots(Player player, QuestDef q, int step, int count)
	{
		CultureInfo inv = CultureInfo.InvariantCulture;
		string text = QuestProgress.Var(q, "nspots" + step);
		if (text != null)
		{
			List<Vector3> list = new List<Vector3>();
			string[] array = text.Split('|');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(';');
				if (array2.Length == 3 && float.TryParse(array2[0], NumberStyles.Float, inv, out var result) && float.TryParse(array2[1], NumberStyles.Float, inv, out var result2) && float.TryParse(array2[2], NumberStyles.Float, inv, out var result3))
				{
					list.Add(new Vector3(result, result2, result3));
				}
			}
			if (list.Count == count)
			{
				return list;
			}
		}
		if (!QuestObjectives.InTargetDungeon(player, q, 45f) || !QuestDungeon.Settled(player))
		{
			return null;
		}
		if (notesWait < 0f)
		{
			notesWait = Time.time;
		}
		if (Time.time < notesNext)
		{
			return null;
		}
		notesNext = Time.time + 1.5f;
		List<Vector3> list2 = new List<Vector3>();
		foreach (Vector3 s in from v in QuestDungeon.RoomSpots(player)
			orderby UnityEngine.Random.value
			select v)
		{
			if (list2.Count >= count)
			{
				break;
			}
			if (!list2.Any((Vector3 v) => (v - s).magnitude < 12f))
			{
				list2.Add(s);
			}
		}
		if (list2.Count < count && Time.time - notesWait < 40f)
		{
			return null;
		}
		if (list2.Count < count)
		{
			foreach (Vector3 s2 in QuestDungeon.LevelSpots(player, count * 2))
			{
				if (list2.Count >= count)
				{
					break;
				}
				if (!list2.Any((Vector3 v) => (v - s2).magnitude < 8f))
				{
					list2.Add(s2);
				}
			}
		}
		if (list2.Count < count)
		{
			return null;
		}
		notesWait = -1f;
		QuestProgress.SetVar(q, "nspots" + step, string.Join("|", list2.Select((Vector3 v) => v.x.ToString("R", inv) + ";" + v.y.ToString("R", inv) + ";" + v.z.ToString("R", inv))));
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + count + " letters placed in the dungeon.");
		return list2;
	}

	private static void EnsureMulti(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (!player.InInterior())
		{
			return;
		}
		List<Vector3> list = NoteSpots(player, q, step, o.Count);
		if (list == null)
		{
			return;
		}
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "nf" + step + "." + i) != null)
			{
				continue;
			}
			string key = "I:" + q.Id + "#" + step + "." + i;
			if (things.TryGetValue(key, out GameObject value) && (bool)value)
			{
				continue;
			}
			Vector3 vector = list[i];
			if (!(QuestObjectives.Flat(vector, player.transform.position) > 40f) && !(Mathf.Abs(vector.y - player.transform.position.y) > 10f))
			{
				GameObject go = Laid(q, o.Look ?? "note", vector);
				go.layer = LayerMask.NameToLayer("piece_nonsolid");
				BoxCollider boxCollider = go.AddComponent<BoxCollider>();
				boxCollider.size = new Vector3(1.4f, 1f, 1.4f);
				boxCollider.center = new Vector3(0f, 0.4f, 0f);
				int kk = i;
				QuestInteract questInteract = go.AddComponent<QuestInteract>();
				questInteract.Title = o.ReadTitle ?? QuestVisuals.TitleOf(o.Look);
				questInteract.Prompt = o.Prompt;
				questInteract.Action = (Player p) => NotePicked(q, step, o, kk, go, key);
				things[key] = go;
			}
		}
	}

	private static bool NotePicked(QuestDef q, int step, ObjectiveDef o, int k, GameObject go, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || QuestProgress.Var(q, "nf" + step + "." + k) != null)
		{
			return true;
		}
		QuestProgress.SetVar(q, "nf" + step + "." + k, "1");
		int num = Int(q, "nfound" + step) + 1;
		QuestProgress.SetVar(q, "nfound" + step, num.ToString());
		things.Remove(key);
		UnityEngine.Object.Destroy(go);
		ShowText(o.ReadTitle, (o.Pages != null && k < o.Pages.Length) ? Tr.T(o.Pages[k]) : "");
		if (num >= o.Count)
		{
			QuestProgress.Advance(q);
		}
		return true;
	}

	private static void ShowText(string title, string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			if (InventoryGui.instance != null && InventoryGui.IsVisible())
			{
				InventoryGui.instance.Hide();
			}
			if (!QuestReader.Show(title ?? Tr.T("Inscription"), text) && TextViewer.instance != null)
			{
				TextViewer.instance.ShowText(TextViewer.Style.Rune, title ?? Tr.T("Inscription"), text, autoHide: false);
			}
		}
	}

	private static bool TableTop(Vector3 home, float reach, string piece, out Vector3 top)
	{
		top = default;
		float num = float.MaxValue;
		Collider collider = null;
		Collider[] array = Physics.OverlapSphere(home, reach);
		foreach (Collider collider2 in array)
		{
			if (collider2.isTrigger)
			{
				continue;
			}
			bool flag = false;
			Transform transform = collider2.transform;
			while ((bool)transform && !flag)
			{
				flag = transform.name.IndexOf(piece, StringComparison.OrdinalIgnoreCase) >= 0;
				transform = transform.parent;
			}
			if (flag)
			{
				float sqrMagnitude = (collider2.bounds.center - home).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					collider = collider2;
				}
			}
		}
		if (!collider)
		{
			return false;
		}
		Transform transform2 = collider.transform;
		while ((bool)transform2.parent && transform2.name.IndexOf(piece, StringComparison.OrdinalIgnoreCase) < 0)
		{
			transform2 = transform2.parent;
		}
		Collider[] array2 = (from c in transform2.GetComponentsInChildren<Collider>()
			where !c.isTrigger
			select c).ToArray();
		if (array2.Length == 0)
		{
			array2 = new Collider[1] { collider };
		}
		Bounds bounds = array2[0].bounds;
		array = array2;
		foreach (Collider collider3 in array)
		{
			bounds.Encapsulate(collider3.bounds);
		}
		top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
		float num2 = float.MinValue;
		array = array2;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Raycast(new Ray(new Vector3(bounds.center.x, bounds.max.y + 2f, bounds.center.z), Vector3.down), out var hitInfo, bounds.size.y + 3f) && hitInfo.point.y > num2)
			{
				num2 = hitInfo.point.y;
				top = hitInfo.point;
			}
		}
		return true;
	}

	private static bool OpenSpot(Vector2 tower, Vector3 old, float near, float far, Vector3? ring, float inside, out Vector3 spot, out float steep)
	{
		spot = default;
		steep = float.MaxValue;
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		int num = LayerMask.NameToLayer("terrain");
		int layerMask = mask | (1 << num);
		float num2 = Mathf.Atan2(old.z - tower.y, old.x - tower.x);
		for (float num3 = near; num3 <= far; num3++)
		{
			for (int i = 0; i < 24; i++)
			{
				float f = num2 + (float)i * MathF.PI / 12f;
				Vector3 vector = new Vector3(tower.x + Mathf.Cos(f) * num3, 0f, tower.y + Mathf.Sin(f) * num3);
				if (ring.HasValue && QuestObjectives.Flat(vector, ring.Value) > inside)
				{
					continue;
				}
				vector.y = ZoneSystem.instance.GetGroundHeight(vector);
				bool flag = false;
				RaycastHit raycastHit = default;
				RaycastHit[] array = Physics.RaycastAll(vector + Vector3.up * 80f, Vector3.down, 160f, layerMask, QueryTriggerInteraction.Ignore);
				for (int j = 0; j < array.Length; j++)
				{
					RaycastHit raycastHit2 = array[j];
					if (!flag || raycastHit2.point.y > raycastHit.point.y)
					{
						raycastHit = raycastHit2;
						flag = true;
					}
				}
				if (flag && raycastHit.collider.gameObject.layer == num && !(raycastHit.point.y < ZoneSystem.instance.m_waterLevel + 0.3f) && !Physics.CheckSphere(raycastHit.point + Vector3.up * 1.05f, 1f, mask, QueryTriggerInteraction.Ignore))
				{
					float num4 = Vector3.Angle(raycastHit.normal, Vector3.up);
					if (num4 < steep)
					{
						steep = num4;
						spot = raycastHit.point;
					}
					if (num4 <= 25f)
					{
						return true;
					}
				}
			}
		}
		return steep < float.MaxValue;
	}

	private static void EnsureInteract(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (o.Count > 1 && o.InDungeon)
		{
			EnsureMulti(player, q, step, o);
			return;
		}
		Vector3 vector2;
		if (o.InDungeon)
		{
			if (!player.InInterior())
			{
				return;
			}
			Vector3? vector = InteriorSite(player, q, create: true);
			if (!vector.HasValue)
			{
				return;
			}
			vector2 = vector.Value;
			if (Mathf.Abs(player.transform.position.y - vector2.y) > 12f)
			{
				return;
			}
		}
		else
		{
			Vector2? vector3 = QuestProgress.Vec(q, o.SiteKey);
			if (!vector3.HasValue && !string.IsNullOrEmpty(o.TargetTrader) && ItBridge.TryTraderPosition(o.TargetTrader, out var position))
			{
				Vector2 vector4 = new Vector2(position.x + 3.5f, position.z + 2.5f);
				QuestProgress.SetVec(q, o.SiteKey, vector4);
				vector3 = vector4;
			}
			if (!vector3.HasValue)
			{
				return;
			}
			Vector3? vector5 = SiteSpot(q, o.SiteKey);
			if (!vector5.HasValue)
			{
				return;
			}
			vector2 = vector5.Value;
			ObjectiveDef objectiveDef = ((step > 0) ? q.Objectives[step - 1] : null);
			if (o.NoModel && objectiveDef != null && !objectiveDef.InDungeon && !string.IsNullOrEmpty(objectiveDef.Look) && QuestProgress.Var(q, "native") == null)
			{
				if (objectiveDef.Kind == ObjectiveKind.NearSite)
				{
					Decor(q, "ns" + (step - 1), vector2, objectiveDef.Look, player.transform.position);
				}
				else if (objectiveDef.Kind == ObjectiveKind.KillGroup)
				{
					Decor(q, "grp" + (step - 1), vector2, objectiveDef.Look, player.transform.position);
				}
			}
			if (q.Id == "encek_04_name_on_stone" && o.NoModel && objectiveDef != null && objectiveDef.InDungeon && objectiveDef.Kind == ObjectiveKind.NearSite && QuestProgress.Var(q, "native") == null)
			{
				Decor(q, "ns" + (step - 1), vector2, objectiveDef.Look, player.transform.position);
			}
		}
		string key = "I:" + q.Id + "#" + step;
		if ((things.TryGetValue(key, out GameObject value) && (bool)value) || QuestObjectives.Flat(vector2, player.transform.position) > ((o.Kind == ObjectiveKind.PlaceBait) ? 160f : 70f) || (!o.InDungeon && (bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector2)))
		{
			return;
		}
		if (q.Id == "hrothgar_01_eyes_in_the_walls" && o.Kind == ObjectiveKind.Inspect && (bool)ZoneSystem.instance && QuestProgress.Var(q, "rockset") == null)
		{
			Vector3 vector6 = FindDry(vector2, ZoneSystem.instance, solids: true, 30f, new Vector2(vector2.x, vector2.z), 12f, out var found);
			if (QuestObjectives.Flat(vector6, vector2) > 1f)
			{
				Vector2 v = new Vector2(vector6.x, vector6.z);
				QuestProgress.SetVec(q, o.SiteKey, v);
				QuestProgress.SetVec(q, "t", v);
				QuestProgress.SetVec(q, "c2", v);
				ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": what was left moved " + QuestObjectives.Flat(vector6, vector2).ToString("F0") + " m to " + (found ? "free ground" : ("the best ground there is (none free and gentle within " + 12f.ToString("F0") + " m)")) + "; its circle went with it.");
				vector2 = vector6;
			}
			QuestProgress.SetVar(q, "rockset", "1");
		}
		if (q.Id == "ylva_03_the_words_for_calm" && o.Kind == ObjectiveKind.Inspect && (bool)ZoneSystem.instance && QuestProgress.Var(q, "openset") == null)
		{
			if (!houseSeen.TryGetValue("open:" + q.Id, out var value2))
			{
				houseSeen["open:" + q.Id] = Time.time;
				return;
			}
			if (Time.time - value2 < 5f)
			{
				return;
			}
			Vector2? vector7 = QuestProgress.Vec(q, "t");
			if (vector7.HasValue)
			{
				Vector3? ring = QuestProgress.CircleCenter(q, 0);
				float inside = QuestObjectives.CircleRadius(q, 0) - 1f;
				if (OpenSpot(vector7.Value, vector2, 8f, 20f, ring, inside, out var spot, out var steep) || OpenSpot(vector7.Value, vector2, 21f, 35f, ring, inside, out spot, out steep))
				{
					QuestProgress.SetVec(q, o.SiteKey, new Vector2(spot.x, spot.z));
					vector2 = spot;
					ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": the parchment lies on open ground at " + spot.x.ToString("F0") + ", " + spot.z.ToString("F0") + ", " + Vector2.Distance(new Vector2(spot.x, spot.z), vector7.Value).ToString("F0") + " m from the tower's middle, slope " + steep.ToString("F0") + " degrees.");
				}
				else
				{
					ImmersiveTrader.Plugin.Log.Check("Quest " + q.Id + ": no open ground found round the tower, the parchment stays where it was.");
				}
			}
			QuestProgress.SetVar(q, "openset", "1");
		}
		string text = o.Look ?? "bait spot";
		if (o.Look == "moonshine" && !string.IsNullOrEmpty(o.TargetTrader) && ItBridge.TryTraderPosition(o.TargetTrader, out var position2))
		{
			if (!houseSeen.TryGetValue(key, out var value3))
			{
				houseSeen[key] = Time.time;
				return;
			}
			if (Time.time - value3 < 5f)
			{
				return;
			}
			Vector3 spot2;
			if (TableTop(position2, 35f, "piece_cartographytable", out var top) || TableTop(position2, 35f, "piece_table", out top))
			{
				vector2 = top;
				text = Tr.T("moonshine bottle");
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the bottle stands on a table of the house at " + top.ToString("F1") + ", " + QuestObjectives.Flat(top, position2).ToString("F0") + " m from " + o.TargetTrader + ".");
			}
			else if (FloorSpot(position2, 8f, out spot2))
			{
				vector2 = spot2;
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no table in the house, the quest's own table stands on its floor at " + spot2.ToString("F1") + ".");
			}
			else
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no table and no floor found in the house, the quest's own table stands beside " + o.TargetTrader + " at " + vector2.ToString("F1") + ".");
			}
		}
		bool stands = false;
		if (o.NoModel && QuestProgress.Var(q, "native") == null)
		{
			vector2 = StandAt(q.Id + " spot", vector2, out stands);
		}
		GameObject go = (o.NoModel ? new GameObject("IT quest spot") : Laid(q, text, vector2));
		if (q.Id == "hrothgar_02_paper_cuts_deeper" && text == "library")
		{
			QuestDungeon.AgainstWall(go, q);
		}
		if (q.Id == "ylva_03_the_words_for_calm" && !o.NoModel)
		{
			Transform transform = go.transform.Find("scroll");
			if ((bool)transform && Physics.Raycast(go.transform.position + Vector3.up, Vector3.down, out var hitInfo, 3f, LayerMask.GetMask("terrain")))
			{
				transform.rotation = Quaternion.FromToRotation(Vector3.up, hitInfo.normal) * transform.rotation;
			}
			go.transform.position += Vector3.up * QuestSnow.Over(go.transform.position.x, go.transform.position.z);
		}
		if (o.NoModel)
		{
			go.transform.position = vector2;
			go.AddComponent<QuestScenery>().Look = (o.InDungeon ? "inscription" : (((step > 0) ? q.Objectives[step - 1].Look : null) ?? ""));
			if (stands)
			{
				go.AddComponent<QuestLaid>();
			}
		}
		go.layer = LayerMask.NameToLayer("piece_nonsolid");
		BoxCollider boxCollider = go.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(2.2f, 1.4f, 2.2f);
		boxCollider.center = new Vector3(0f, 0.7f, 0f);
		if (q.Id == "rudy_02_broken_trail" && o.Kind == ObjectiveKind.Inspect)
		{
			QuestVisuals.Build("mark", new Vector3(vector2.x, QuestGroundRing.Surface(vector2.x, vector2.z), vector2.z)).transform.SetParent(go.transform, worldPositionStays: true);
		}
		if (text == "moonshine bottle")
		{
			boxCollider.size = new Vector3(1.2f, 1f, 1.2f);
			boxCollider.center = new Vector3(0f, 0.4f, 0f);
		}
		if (o.Kind == ObjectiveKind.Inspect && o.Seconds > 0f)
		{
			QuestInvestigate close = go.AddComponent<QuestInvestigate>();
			close.Centre = Vector3.zero;
			close.Quest = q;
			close.Duration = o.Seconds;
			close.Locks = o.LockMove;
			close.Label = o.Prompt;
			bool takes = !string.IsNullOrEmpty(o.GiveItem);
			Func<Transform> lying = () => (step <= 0 || !things.TryGetValue("D:" + q.Id + "grp" + (step - 1), out GameObject value4) || !value4) ? null : value4.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault((Transform t) => t.name == "necklace");
			if (takes)
			{
				Transform transform2 = lying();
				if ((bool)transform2)
				{
					close.Centre = go.transform.InverseTransformPoint(transform2.position);
					boxCollider.center = new Vector3(close.Centre.x, boxCollider.center.y, close.Centre.z);
				}
				close.Ready = () => !QuestProgress.Blocked(QuestProgress.StepGives(q, o), Needed(o));
			}
			Action looked = null;
			looked = () =>
			{
				GameObject go2 = go;
				Interacted(q, step, o, Player.m_localPlayer, go2);
				if (takes)
				{
					if (QuestProgress.GetState(q) == QuestState.Active && QuestProgress.Step(q) == step)
					{
						if ((bool)close)
						{
							close.Done = looked;
						}
						return;
					}
					Transform transform3 = lying();
					if ((bool)transform3)
					{
						UnityEngine.Object.Destroy(transform3.gameObject);
					}
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": " + o.GiveItem + " was looked at for " + o.Seconds.ToString("F0") + " s and is in the backpack" + (transform3 ? "; its model and its light are gone from the scene." : "; no model of it was found in the scene."));
				}
				if (step > 0 && things.TryGetValue("D:" + q.Id + "grp" + (step - 1), out GameObject value4) && (bool)value4)
				{
					QuestBlood.Remove(value4);
				}
			};
			close.Done = looked;
		}
		else
		{
			QuestInteract questInteract = go.AddComponent<QuestInteract>();
			questInteract.Title = (o.NoModel ? (o.ReadTitle ?? Tr.T("Inscription")) : QuestVisuals.TitleOf(o.Look));
			questInteract.Prompt = o.Prompt;
			questInteract.Action = (Player p) => Interacted(q, step, o, p, go);
		}
		things[key] = go;
	}

	private static RewardDef[] Needed(ObjectiveDef o)
	{
		if (!string.IsNullOrEmpty(o.NeedItem))
		{
			return new RewardDef[1]
			{
				new RewardDef(o.NeedItem, 1)
			};
		}
		return new RewardDef[0];
	}

	private static bool Interacted(QuestDef q, int step, ObjectiveDef o, Player player, GameObject go)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			return true;
		}
		if (o.NeedCrouch)
		{
			double num = (ZNet.instance ? ZNet.instance.GetTimeSeconds() : 0.0);
			double.TryParse(QuestProgress.Var(q, "retry" + step), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			if (num < result)
			{
				player.Message(MessageHud.MessageType.Center, Tr.T("He is still watching the table. Come back tomorrow."));
				return true;
			}
			if (!player.IsCrouching())
			{
				float num2 = (EnvMan.instance ? ((float)EnvMan.instance.m_dayLengthSec) : 1800f);
				QuestProgress.SetVar(q, "retry" + step, (num + (double)num2).ToString("R", CultureInfo.InvariantCulture));
				ShowText(o.ReadTitle, o.FailText);
				return true;
			}
		}
		if (!string.IsNullOrEmpty(o.NeedItem) && QuestObjectives.ItemCount(o.NeedItem) < 1)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("You have nothing to leave here."));
			return true;
		}
		if (QuestProgress.Blocked(QuestProgress.StepGives(q, o), Needed(o)))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(o.NeedItem))
		{
			QuestObjectives.Take(o.NeedItem, 1);
		}
		if (!string.IsNullOrEmpty(o.GiveItem))
		{
			QuestProgress.GiveSome(o.GiveItem, o.GiveCount);
		}
		if (!string.IsNullOrEmpty(o.ReadText))
		{
			ShowText(o.ReadTitle, o.ReadText);
			Vector2? vector = QuestProgress.Vec(q, "boss");
			if (vector.HasValue && Minimap.instance != null)
			{
				Minimap.instance.AddPin(new Vector3(vector.Value.x, 0f, vector.Value.y), Minimap.PinType.Boss, Tr.T("Bonemass"), save: true, isChecked: false, 0L);
			}
		}
		if (o.Persist)
		{
			Persist(o.Look, go.transform.position);
		}
		Vector3 position = go.transform.position;
		things.Remove("I:" + q.Id + "#" + step);
		if (o.KeepObject)
		{
			QuestInteract component = go.GetComponent<QuestInteract>();
			if ((bool)component)
			{
				UnityEngine.Object.Destroy(component);
			}
			BoxCollider component2 = go.GetComponent<BoxCollider>();
			if ((bool)component2)
			{
				UnityEngine.Object.Destroy(component2);
			}
			things["D:" + q.Id + "keep" + step] = go;
		}
		else
		{
			UnityEngine.Object.Destroy(go);
		}
		if (o.Kind == ObjectiveKind.PlaceBait)
		{
			Decor(q, "bait", position, (o.Look == "nest") ? "egg" : "bait", player.transform.position);
		}
		QuestProgress.Advance(q);
		return true;
	}

	private static void Still(GameObject go)
	{
		NpcTalk[] componentsInChildren = go.GetComponentsInChildren<NpcTalk>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		BaseAI component = go.GetComponent<BaseAI>();
		if ((bool)component)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		Character component2 = go.GetComponent<Character>();
		if ((bool)component2)
		{
			component2.m_onDamaged = null;
		}
	}

	private static Vector3 DwarfSpot(string key, Vector3 centre, Vector3 towards)
	{
		if (dwarfSpots.TryGetValue(key, out var value))
		{
			return value;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		ZoneSystem instance = ZoneSystem.instance;
		bool flag = key.EndsWith("@cv");
		bool flag2 = key.EndsWith("@t1") || key.EndsWith("@t2") || key.EndsWith("@t3");
		float num;
		if (flag)
		{
			num = 6.5f;
		}
		else
		{
			num = (flag2 ? 8f : 3f);
		}
		float num2 = num + ((flag | flag2) ? 14f : 12f);
		float num3 = Mathf.Abs(key.GetHashCode() % 360);
		for (int i = 0; i < 3; i++)
		{
			Vector3? vector = null;
			float num4 = float.MaxValue;
			float num5 = 0f;
			for (float num6 = num; num6 <= num2 + 0.01f; num6 += 1.5f)
			{
				int num7 = Mathf.Max(8, Mathf.RoundToInt(num6 * 2.4f));
				for (int j = 0; j < num7; j++)
				{
					float f = (num3 + 360f * (float)j / (float)num7) * (MathF.PI / 180f);
					if (!Physics.Raycast(centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num6 + Vector3.up * 60f, Vector3.down, out var hitInfo, 120f, mask))
					{
						continue;
					}
					Vector3 point = hitInfo.point;
					if (hitInfo.normal.y < ((i < 2) ? 0.85f : 0.6f) || (i == 0 && instance != null && Mathf.Abs(point.y - instance.GetGroundHeight(point)) > 0.6f) || (i == 1 && instance != null && Mathf.Abs(point.y - instance.GetGroundHeight(point)) > 2.5f) || Physics.CheckCapsule(point + Vector3.up * 0.9f, point + Vector3.up * 1.7f, 0.55f, mask))
					{
						continue;
					}
					if (i < 2)
					{
						if (Physics.Raycast(point + Vector3.up * 1.8f, Vector3.up, (i == 0) ? 14f : 5f, mask))
						{
							continue;
						}
						int num8 = 0;
						for (int k = 0; k < 8; k++)
						{
							Vector3 direction = Quaternion.Euler(0f, (float)k * 45f, 0f) * Vector3.forward;
							if (Physics.Raycast(point + Vector3.up * 1.2f, direction, 2.5f, mask))
							{
								num8++;
							}
						}
						if (num8 > ((i == 0) ? 2 : 4))
						{
							continue;
						}
					}
					float num9 = (flag2 ? Vector3.Distance(point, towards) : num6);
					if (num9 < num4)
					{
						num4 = num9;
						vector = point;
						num5 = num6;
					}
				}
			}
			if (vector.HasValue)
			{
				Vector3 vector2 = vector.Value + Vector3.up * 0.1f;
				dwarfSpots[key] = vector2;
				Plugin.Instance.LoggerGarden("Dwarf spot " + key + ": " + num5.ToString("F0") + " m from the middle (rule " + i + i switch
				{
					1 => ", relaxed",
					0 => ", strict",
					_ => ", any free ground",
				} + ").");
				return vector2;
			}
		}
		Plugin.Instance.LoggerGarden("Dwarf spot " + key + ": no free ground within " + num2.ToString("F0") + " m of " + centre.ToString("F0") + "; he stands in the middle.");
		return centre;
	}

	private static void TickAskDwarf(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		string text = "D:" + q.Id + "@" + o.SiteKey;
		string text2 = "I:" + q.Id + "#" + step;
		if ((o.Ambush && QuestProgress.Var(q, "amb" + step) == sessionId) || (things.TryGetValue(text2, out GameObject value) && (bool)value))
		{
			return;
		}
		if (things.TryGetValue(text, out GameObject value2) && (bool)value2)
		{
			ArmDwarf(q, step, o, value2, text2);
			return;
		}
		Vector3? vector = SiteSpot(q, o.SiteKey);
		if (!vector.HasValue)
		{
			if (dwarfLogged.Add("nosite:" + text))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf of step " + step + " has no place ('" + o.SiteKey + "' is not set).");
			}
			return;
		}
		Vector3 value3 = vector.Value;
		Vector3 position = player.transform.position;
		if (QuestObjectives.Flat(value3, position) > 110f)
		{
			return;
		}
		if ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(value3))
		{
			if (dwarfLogged.Add("wait:" + text))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf of step " + step + " waits for the camp to load at " + value3.ToString("F0") + ".");
			}
			return;
		}
		GameObject gameObject = QuestDwarfFlag.Find(text, value3);
		if (gameObject != null)
		{
			ArmDwarf(q, step, o, gameObject, text2);
			return;
		}
		GameObject gameObject2 = SpawnQuestDwarf(q, o, text, value3, position, step);
		if (gameObject2 != null)
		{
			ArmDwarf(q, step, o, gameObject2, text2);
		}
	}

	private static GameObject SpawnQuestDwarf(QuestDef q, ObjectiveDef o, string key, Vector3 sp, Vector3 pos, int step)
	{
		GameObject gameObject = ResolveCreature(string.IsNullOrEmpty(o.Creature) ? "Dverger" : o.Creature);
		if (!gameObject)
		{
			if (dwarfLogged.Add("noprefab:" + key))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": creature prefab '" + (string.IsNullOrEmpty(o.Creature) ? "Dverger" : o.Creature) + "' not found, no dwarf.");
			}
			return null;
		}
		Vector3 vector = DwarfSpot(key, sp, pos);
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf of step " + step + " stands at " + vector.ToString("F1") + " (" + Vector3.Distance(vector, sp).ToString("F0") + " m from the middle of the camp), " + QuestObjectives.Flat(vector, pos).ToString("F0") + " m from the player.");
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
		gameObject2.name = "IT quest dwarf " + q.Id + "@" + o.SiteKey;
		QuestCreatureForeign.Report(gameObject, gameObject2, string.IsNullOrEmpty(o.Creature) ? "Dverger" : o.Creature);
		Still(gameObject2);
		QuestDwarfOwn.Strip(gameObject2);
		if (o.SiteKey == "cv")
		{
			try
			{
				Character component = gameObject2.GetComponent<Character>();
				if ((bool)component)
				{
					component.SetLevel(2);
					component.SetMaxHealth(100000f);
					component.SetHealth(100000f);
				}
			}
			catch (Exception ex)
			{
				Plugin.Instance.LoggerGarden("Quest dwarf health: " + ex.Message);
			}
		}
		ZNetView component2 = gameObject2.GetComponent<ZNetView>();
		ZDO zDO = (component2 ? component2.GetZDO() : null);
		if (zDO != null)
		{
			zDO.Persistent = false;
		}
		QuestGuards.Mark(gameObject2);
		zDO?.Set("it_dwarf", key);
		things[key] = gameObject2;
		return gameObject2;
	}

	private static void ArmDwarf(QuestDef q, int step, ObjectiveDef o, GameObject go, string tkey)
	{
		QuestDwarfOwn.Strip(go);
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf of step " + step + " can be asked now.");
		GameObject talk = new GameObject("IT quest dwarf talk");
		talk.transform.SetParent(go.transform, worldPositionStays: false);
		talk.layer = go.layer;
		CapsuleCollider componentInChildren = go.GetComponentInChildren<CapsuleCollider>();
		CapsuleCollider capsuleCollider = talk.AddComponent<CapsuleCollider>();
		if ((bool)componentInChildren)
		{
			capsuleCollider.center = componentInChildren.center;
			capsuleCollider.radius = componentInChildren.radius + 0.3f;
			capsuleCollider.height = Mathf.Max(componentInChildren.height + 0.3f, capsuleCollider.radius * 2f);
			capsuleCollider.direction = componentInChildren.direction;
		}
		else
		{
			capsuleCollider.center = new Vector3(0f, 0.9f, 0f);
			capsuleCollider.radius = 0.6f;
			capsuleCollider.height = 2f;
		}
		QuestInteract questInteract = talk.AddComponent<QuestInteract>();
		questInteract.Title = Tr.T("Dvergr");
		questInteract.Prompt = o.Prompt ?? Tr.T("Talk");
		questInteract.Action = (Player p) => DwarfAsked(q, step, o, p, talk, tkey);
		things[tkey] = talk;
	}

	private static void Say(GameObject talker, string text)
	{
		if (!(talker == null) && !string.IsNullOrEmpty(text) && !(Chat.instance == null))
		{
			Chat.instance.SetNpcText(talker, Vector3.up * 2.3f, 40f, 4.5f, "", text, large: false);
		}
	}

	internal static void FogLevel(float density)
	{
		EnvMan instance = EnvMan.instance;
		if (instance == null)
		{
			return;
		}
		if (fogBase == null)
		{
			EnvSetup currentEnvironment = instance.GetCurrentEnvironment();
			if (currentEnvironment == null)
			{
				return;
			}
			fogBase = currentEnvironment.Clone();
		}
		string text = "IT_CF" + Mathf.RoundToInt(density * 1000f) + "_" + fogBase.m_name;
		EnvSetup envSetup = null;
		foreach (EnvSetup environment in instance.m_environments)
		{
			if (environment != null && environment.m_name == text)
			{
				envSetup = environment;
				break;
			}
		}
		if (envSetup == null)
		{
			envSetup = fogBase.Clone();
			envSetup.m_name = text;
			envSetup.m_fogDensityDay = Mathf.Max(envSetup.m_fogDensityDay, density);
			envSetup.m_fogDensityNight = Mathf.Max(envSetup.m_fogDensityNight, density);
			envSetup.m_fogDensityMorning = Mathf.Max(envSetup.m_fogDensityMorning, density);
			envSetup.m_fogDensityEvening = Mathf.Max(envSetup.m_fogDensityEvening, density);
			instance.AppendEnvironment(envSetup);
		}
		instance.SetForceEnvironment(text);
	}

	internal static void FogOff()
	{
		fogBase = null;
		if (EnvMan.instance != null)
		{
			EnvMan.instance.SetForceEnvironment("");
		}
	}

	private static IEnumerator AmbushRun(QuestDef q, int step, ObjectiveDef o, GameObject dwarf)
	{
		Vector3? vector = SiteSpot(q, o.SiteKey);
		Vector3 camp;
		if (vector.HasValue)
		{
			camp = vector.Value;
		}
		else
		{
			camp = (dwarf ? dwarf.transform.position : Vector3.zero);
		}
		List<GameObject> kinds = (from s in o.Spawns
			select ResolveCreature(s.Prefab) into p
			where p != null
			select p).ToList();
		CaravanSceneHost sceneHost = ((things.TryGetValue("D:" + q.Id + "cvscene", out GameObject value) && (bool)value) ? value.GetComponent<CaravanSceneHost>() : CaravanSceneHost.Near(camp, 15f));
		Action<float, bool> fx = (float fog, bool flicker) =>
		{
			if (sceneHost != null)
			{
				sceneHost.SetEffects(fog, flicker);
			}
			else
			{
				CaravanTorch.Flicker(flicker);
				if (fog > 0f)
				{
					FogLevel(fog);
				}
				else
				{
					FogOff();
				}
			}
		};
		Say(dwarf, o.Dialogue);
		PrimeAttackArea(q.Id, camp, o.SpawnMin, o.SpawnMax, kinds);
		yield return new WaitForSeconds(1.5f);
		fx(0f, arg2: true);
		int ramp = 0;
		float[] array = new float[4] { 0.03f, 0.06f, 0.09f, 0.12f };
		foreach (float arg in array)
		{
			fx(arg, arg2: true);
			int num2 = ramp + 1;
			ramp = num2;
			if (num2 == 3)
			{
				PrimeAttackArea(q.Id, camp, o.SpawnMin, o.SpawnMax, kinds);
			}
			yield return new WaitForSeconds(1.5f);
		}
		if (QuestProgress.GetState(q) == QuestState.Active && QuestProgress.Step(q) == step)
		{
			Vector3? vector2 = SiteSpot(q, o.SiteKey);
			Vector3 centre;
			if (vector2.HasValue)
			{
				centre = vector2.Value;
			}
			else
			{
				centre = (dwarf ? dwarf.transform.position : camp);
			}
			ResetAttackPool();
			for (float waited = 0f; waited < 3f; waited += 0.5f)
			{
				bool flag = true;
				foreach (var item in from s in o.Spawns
					select new
					{
						prefab = ResolveCreature(s.Prefab),
						Count = s.Count
					} into x
					where x.prefab != null && !Flies(x.prefab)
					group x by AgentOf(x.prefab))
				{
					int num3 = item.Sum(x => x.Count);
					FillAttackPool(q.Id, centre, o.SpawnMin, o.SpawnMax, item.Key, num3 + 3);
					if (!attackPool.TryGetValue(item.Key, out List<Vector3> value2) || value2.Count < num3)
					{
						flag = false;
					}
				}
				if (flag)
				{
					break;
				}
				yield return new WaitForSeconds(0.5f);
			}
			SpawnGroup(q, o.Group, centre, o.Spawns, o.SpawnMin, o.SpawnMax);
			foreach (KeyValuePair<string, GameObject> item2 in things.ToList())
			{
				if (item2.Key.StartsWith("D:" + q.Id + "cvguard", StringComparison.Ordinal) && (bool)item2.Value)
				{
					MonsterAI component = item2.Value.GetComponent<MonsterAI>();
					if (!(component == null))
					{
						component.m_viewRange = Mathf.Max(component.m_viewRange, 70f);
						component.m_hearRange = Mathf.Max(component.m_hearRange, 70f);
						component.Alert();
					}
				}
			}
			QuestProgress.Advance(q);
		}
		Say(dwarf, o.Shout);
		yield return new WaitForSeconds(3f);
		fx(0.12f, arg2: false);
		array = new float[2] { 0.07f, 0.03f };
		foreach (float arg2 in array)
		{
			fx(arg2, arg2: false);
			yield return new WaitForSeconds(1.5f);
		}
		fx(0f, arg2: false);
	}

	internal static string BackToCaravan()
	{
		QuestDef questDef = QuestCatalog.Get("grelka_03_marble_caravan");
		if (questDef == null)
		{
			return "Grelka's quest 'The Missing Caravan' was not found.";
		}
		if (QuestProgress.GetState(questDef) != QuestState.Active)
		{
			return "'The Missing Caravan' is not active. Take it from Grelka first (it quest reset grelka_03).";
		}
		Vector2? vector = QuestProgress.Vec(questDef, "cv");
		if (!vector.HasValue)
		{
			return "The caravan's place is not known yet: go through the three guard towers first.";
		}
		int num = questDef.Objectives.FindIndex((ObjectiveDef x) => x.Kind == ObjectiveKind.Marker);
		if (num < 0)
		{
			return "The search step of the caravan was not found.";
		}
		int num2 = 0;
		foreach (string item in things.Keys.ToList())
		{
			if (!item.StartsWith("D:" + questDef.Id + "cv", StringComparison.Ordinal) && !item.StartsWith("D:" + questDef.Id + "@cv", StringComparison.Ordinal) && !item.StartsWith("I:" + questDef.Id + "#", StringComparison.Ordinal))
			{
				continue;
			}
			GameObject gameObject = things[item];
			things.Remove(item);
			if ((bool)gameObject)
			{
				if (ZNetScene.instance != null)
				{
					ZNetScene.instance.Destroy(gameObject);
				}
				else
				{
					UnityEngine.Object.Destroy(gameObject);
				}
				num2++;
			}
		}
		FogOff();
		CaravanTorch.Flicker(on: false);
		int num3 = QuestObjectives.DespawnAll(questDef);
		foreach (string item2 in QuestProgress.VarNames(questDef).ToList())
		{
			if (item2.StartsWith("cvwave", StringComparison.Ordinal) || item2.StartsWith("amb", StringComparison.Ordinal))
			{
				QuestProgress.SetVar(questDef, item2, null);
			}
		}
		if (!QuestProgress.Vec(questDef, "c" + num).HasValue)
		{
			QuestProgress.SetVec(questDef, "c" + num, QuestFind.Offset(vector.Value, questDef.Objectives[num].Radius));
		}
		QuestProgress.SetStep(questDef, num);
		Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": back to step " + num + " (the search for the caravan): " + num2 + " scene object(s) and " + num3 + " creature(s) removed.");
		return "Q3 is back at \"" + questDef.Objectives[num].Text + "\" (step " + (num + 1) + "/" + questDef.Objectives.Count + "); the towers are kept. " + num2 + " scene object(s) and " + num3 + " creature(s) removed. Go to the circle.";
	}

	private static bool DwarfAsked(QuestDef q, int step, ObjectiveDef o, Player player, GameObject talk, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf was asked for step " + step + ", the quest is " + QuestProgress.GetState(q).ToString() + " at step " + QuestProgress.Step(q) + "; the old prompt is removed.");
			things.Remove(key);
			UnityEngine.Object.Destroy(talk);
			return true;
		}
		if (!string.IsNullOrEmpty(o.NeedItem) && QuestObjectives.ItemCount(o.NeedItem) < 1)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": step " + step + " needs " + o.NeedItem + ", the player has none.");
			player.Message(MessageHud.MessageType.Center, Tr.T("You have nothing to give."));
			return true;
		}
		if (QuestProgress.Blocked(QuestProgress.StepGives(q, o), Needed(o)))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(o.NeedItem))
		{
			QuestObjectives.Take(o.NeedItem, 1);
		}
		if (!string.IsNullOrEmpty(o.GiveItem))
		{
			QuestProgress.GiveSome(o.GiveItem, o.GiveCount);
		}
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the dwarf of step " + step + " answered" + (string.IsNullOrEmpty(o.GiveItem) ? "" : (", given " + Mathf.Max(1, o.GiveCount) + " x " + o.GiveItem)) + ".");
		if (o.Ambush)
		{
			GameObject gameObject = (talk.transform.parent ? talk.transform.parent.gameObject : talk);
			QuestProgress.SetVar(q, "amb" + step, sessionId);
			things.Remove(key);
			talk.SetActive(value: false);
			UnityEngine.Object.Destroy(talk);
			CoRunner coRunner = gameObject.AddComponent<CoRunner>();
			CaravanSceneHost hostOf = ((things.TryGetValue("D:" + q.Id + "cvscene", out GameObject value) && (bool)value) ? value.GetComponent<CaravanSceneHost>() : null);
			coRunner.Cleanup = () =>
			{
				if (hostOf != null)
				{
					hostOf.SetEffects(0f, flicker: false);
				}
				FogOff();
				CaravanTorch.Flicker(on: false);
			};
			coRunner.Go(AmbushRun(q, step, o, gameObject));
			return true;
		}
		if (!string.IsNullOrEmpty(o.Dialogue))
		{
			player.Message(MessageHud.MessageType.Center, o.Dialogue);
		}
		things.Remove(key);
		UnityEngine.Object.Destroy(talk);
		if (q.Id == "grelka_03_marble_caravan" && o.SiteKey == "t3" && !QuestProgress.Vec(q, "cv").HasValue)
		{
			Vector2? vector = QuestProgress.Vec(q, "t3");
			if (vector.HasValue)
			{
				float f = UnityEngine.Random.value * MathF.PI * 2f;
				float num = UnityEngine.Random.Range(90f, 160f);
				Vector2 vector2 = vector.Value + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * num;
				QuestProgress.SetVec(q, "cv", vector2);
				if (step + 1 < q.Objectives.Count)
				{
					QuestProgress.SetVec(q, "c" + (step + 1), QuestFind.Offset(vector2, q.Objectives[step + 1].Radius));
				}
			}
		}
		QuestProgress.Advance(q);
		return true;
	}

	private static List<Vector3[]> PlacedPairs(QuestDef q, int step)
	{
		List<Vector3[]> list = new List<Vector3[]>();
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		string text = QuestProgress.Var(q, "rplaced" + step);
		if (string.IsNullOrEmpty(text))
		{
			return list;
		}
		string[] array = text.Split('|');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(';');
			float[] array3 = new float[array2.Length];
			bool flag = array2.Length == 3 || array2.Length == 6;
			int num = 0;
			while (flag && num < array2.Length)
			{
				flag = float.TryParse(array2[num], NumberStyles.Float, invariantCulture, out array3[num]);
				num++;
			}
			if (flag)
			{
				Vector3 vector = new Vector3(array3[0], array3[1], array3[2]);
				list.Add(new Vector3[2]
				{
					vector,
					(array2.Length == 6) ? new Vector3(array3[3], array3[4], array3[5]) : vector
				});
			}
		}
		return list;
	}

	private static List<Vector3> PlacedRoots(QuestDef q, int step)
	{
		return (from a in PlacedPairs(q, step)
			select a[0]).ToList();
	}

	private static Vector3 ExtractorSpot(ResourceRoot root, Vector3 from)
	{
		Collider collider = null;
		Vector3 vector = root.transform.position;
		float num = float.MaxValue;
		Collider[] componentsInChildren = root.GetComponentsInChildren<Collider>();
		foreach (Collider collider2 in componentsInChildren)
		{
			if ((bool)collider2 && !collider2.isTrigger && collider2.enabled)
			{
				Vector3 vector2 = collider2.ClosestPoint(from);
				float sqrMagnitude = (vector2 - from).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					collider = collider2;
					vector = vector2;
				}
			}
		}
		if (collider != null && collider.Raycast(new Ray(vector + Vector3.up * 4f, Vector3.down), out var hitInfo, 8f))
		{
			return hitInfo.point;
		}
		return vector;
	}

	internal static void RestoreExtractors(Player player)
	{
		QuestDef questDef = QuestCatalog.Get("grelka_02_sap_collectors");
		if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active)
		{
			return;
		}
		int num = QuestProgress.Step(questDef);
		for (int i = 0; i < questDef.Objectives.Count && i <= num; i++)
		{
			if (questDef.Objectives[i].Kind == ObjectiveKind.PlaceAtRoots)
			{
				List<Vector3[]> list = PlacedPairs(questDef, i);
				for (int j = 0; j < list.Count; j++)
				{
					Decor(questDef, "rootc" + j, list[j][1], "sapcollector", player.transform.position, lay: false);
				}
			}
		}
	}

	private static void TickPlaceAtRoots(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		if (Time.time < nextRootScan)
		{
			return;
		}
		nextRootScan = Time.time + 1.5f;
		if (Int(q, "rfound" + step) >= o.Count)
		{
			return;
		}
		try
		{
			List<Vector3> source = PlacedRoots(q, step);
			Vector3 position = player.transform.position;
			foreach (ResourceRoot item in Alive<ResourceRoot>.All())
			{
				if ((bool)item && !item.GetComponent<RootSpot>())
				{
					Vector3 p = item.transform.position;
					if (!(QuestObjectives.Flat(p, position) > 45f) && !(Mathf.Abs(p.y - position.y) > 12f) && !source.Any((Vector3 x) => (x - p).magnitude < 15f))
					{
						RootSpot rootSpot = item.gameObject.AddComponent<RootSpot>();
						rootSpot.Q = q;
						rootSpot.Step = step;
						rootSpot.O = o;
						QuestMarkers.ForRoot(item.gameObject);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the roots could not be marked: " + ex);
		}
	}

	internal static bool RootPlaced(QuestDef q, int step, ObjectiveDef o, RootSpot spot)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step)
		{
			return true;
		}
		Vector3 at = spot.transform.position;
		if (PlacedRoots(q, step).Any((Vector3 x) => (x - at).magnitude < 15f))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(o.NeedItem))
		{
			if (QuestObjectives.ItemCount(o.NeedItem) < 1)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("You have no extractor to set up here."));
				return true;
			}
			QuestObjectives.Take(o.NeedItem, 1);
		}
		CultureInfo inv = CultureInfo.InvariantCulture;
		ResourceRoot component = spot.GetComponent<ResourceRoot>();
		Vector3 vector = (Player.m_localPlayer ? Player.m_localPlayer.transform.position : at);
		Vector3 vector2 = (component ? ExtractorSpot(component, vector) : at);
		List<Vector3[]> list = PlacedPairs(q, step);
		list.Add(new Vector3[2] { at, vector2 });
		Func<Vector3, string> f = (Vector3 v) => v.x.ToString("R", inv) + ";" + v.y.ToString("R", inv) + ";" + v.z.ToString("R", inv);
		QuestProgress.SetVar(q, "rplaced" + step, string.Join("|", list.Select((Vector3[] a) => f(a[0]) + ";" + f(a[1]))));
		int num = Int(q, "rfound" + step);
		QuestProgress.SetVar(q, "rfound" + step, (num + 1).ToString());
		QuestMarkers.ReleaseRoot(spot.gameObject);
		UnityEngine.Object.Destroy(spot);
		Decor(q, "rootc" + num, vector2, "sapcollector", vector, lay: false);
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": extractor " + (num + 1) + " set up at " + vector2.ToString("F1") + " (" + Vector3.Distance(vector2, at).ToString("F1") + " m from the root's origin).");
		if (num + 1 >= o.Count)
		{
			QuestProgress.Advance(q);
		}
		return true;
	}

	private static bool TorchSpot(Vector3 centre, int k, List<Vector3> used, out Vector3 spot)
	{
		spot = default;
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
		for (float num = 4.5f; num <= 8.5f; num += 0.75f)
		{
			for (int i = 0; i < 11; i++)
			{
				float f = ((float)k * 90f + (float)(((i % 2 == 0) ? 1 : (-1)) * ((i + 1) / 2)) * 6f) * (MathF.PI / 180f);
				Vector3 p = centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
				if (instance.GetGroundHeight(p, out var height) && !(height < Sea + 0.3f))
				{
					p.y = height;
					if (!(Mathf.Abs(instance.GetGroundHeight(p + Vector3.right * 0.7f) - height) > 0.3f) && !(Mathf.Abs(instance.GetGroundHeight(p + Vector3.forward * 0.7f) - height) > 0.3f) && !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 2f, 0.45f, mask, QueryTriggerInteraction.Ignore) && (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 3.5f, mask, QueryTriggerInteraction.Ignore) || !(hitInfo.point.y > height + 0.2f)) && !used.Any((Vector3 u) => (u - p).sqrMagnitude < 16f))
					{
						spot = p;
						return true;
					}
				}
			}
		}
		return false;
	}

	private static void SpawnCaravanGuards(QuestDef q, Vector3 center)
	{
		string[] array = new string[5] { "Dverger", "Dverger", "DvergerMageFire", "DvergerMageIce", "DvergerMageSupport" };
		for (int i = 0; i < array.Length; i++)
		{
			GameObject gameObject = ResolveCreature(array[i]);
			if ((bool)gameObject)
			{
				if (!GroundSpot(center, 3.5f, 8f, 0.5f, out var spot))
				{
					spot = center + Vector3.up * 0.3f + new Vector3((float)i * 1.2f - 2.4f, 0f, 3f);
				}
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
				gameObject2.name = "IT quest guard " + i;
				Character component = gameObject2.GetComponent<Character>();
				if ((bool)component)
				{
					component.SetLevel(2);
				}
				CharacterDrop[] componentsInChildren = gameObject2.GetComponentsInChildren<CharacterDrop>(includeInactive: true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					UnityEngine.Object.DestroyImmediate(componentsInChildren[j]);
				}
				ZNetView component2 = gameObject2.GetComponent<ZNetView>();
				ZDO zDO = (component2 ? component2.GetZDO() : null);
				if (zDO != null)
				{
					zDO.Persistent = false;
				}
				QuestGuards.Mark(gameObject2);
				things["D:" + q.Id + "cvguard" + i] = gameObject2;
			}
		}
	}

	internal static Vector3 CaravanSpot(string questId, Vector3 centre)
	{
		if (caravanSpots.TryGetValue(questId, out var value))
		{
			return value;
		}
		if (ZNetScene.instance == null || ZoneSystem.instance == null || !ZNetScene.instance.IsAreaReady(centre))
		{
			return centre;
		}
		int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		Vector3[] array = new Vector3[2]
		{
			new Vector3(3.4f, 1.1f, 3.4f),
			new Vector3(2.6f, 1f, 2.6f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 halfExtents = array[i];
			for (float num = 0f; num <= 40.01f; num += 2f)
			{
				int num2 = ((num < 0.5f) ? 1 : Mathf.Max(8, Mathf.RoundToInt(num * 1.6f)));
				for (int j = 0; j < num2; j++)
				{
					float f = MathF.PI * 2f * (float)j / (float)num2;
					if (!Physics.Raycast(centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num + Vector3.up * 60f, Vector3.down, out var hitInfo, 120f, mask))
					{
						continue;
					}
					Vector3 point = hitInfo.point;
					if (hitInfo.normal.y < 0.92f || Mathf.Abs(point.y - ZoneSystem.instance.GetGroundHeight(point)) > 0.5f || Physics.Raycast(point + Vector3.up * 2f, Vector3.up, 12f, mask))
					{
						continue;
					}
					float[] array2 = new float[2] { 0f, 90f };
					foreach (float num3 in array2)
					{
						Quaternion quaternion = Quaternion.Euler(0f, num3, 0f);
						if (Physics.CheckBox(point + Vector3.up * (halfExtents.y + 0.45f), halfExtents, quaternion, mask))
						{
							continue;
						}
						bool flag = true;
						Vector3[] array3 = new Vector3[4]
						{
							new Vector3(halfExtents.x, 0f, halfExtents.z),
							new Vector3(0f - halfExtents.x, 0f, halfExtents.z),
							new Vector3(halfExtents.x, 0f, 0f - halfExtents.z),
							new Vector3(0f - halfExtents.x, 0f, 0f - halfExtents.z)
						};
						foreach (Vector3 vector in array3)
						{
							if (!Physics.Raycast(point + quaternion * vector + Vector3.up * 3f, Vector3.down, out var hitInfo2, 8f, mask) || Mathf.Abs(hitInfo2.point.y - point.y) > 0.35f)
							{
								flag = false;
								break;
							}
						}
						if (flag)
						{
							caravanSpots[questId] = point;
							caravanYaw[questId] = num3;
							Plugin.Instance.LoggerGarden("Quest " + questId + ": the caravan stands on open ground " + num.ToString("F0") + " m from the site, at " + point.ToString("F1") + ".");
							return point;
						}
					}
				}
			}
		}
		Plugin.Instance.LoggerGarden("Quest " + questId + ": no open ground for the caravan within 40 m of the site; it stays at the site.");
		caravanSpots[questId] = centre;
		caravanYaw[questId] = 0f;
		return centre;
	}

	private static void TickRevealCaravan(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector3? vector = SiteSpot(q, o.SiteKey);
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 position = player.transform.position;
		if (!(QuestObjectives.Flat(vector.Value, position) > 130f) && (!ZNetScene.instance || ZNetScene.instance.IsAreaReady(vector.Value)))
		{
			if (!things.TryGetValue("D:" + q.Id + "cvscene", out GameObject value) || !value)
			{
				BuildCaravanScene(q, vector.Value);
			}
			if (QuestObjectives.Flat(vector.Value, position) <= o.Observe)
			{
				QuestProgress.Advance(q);
			}
		}
	}

	private static void BuildCaravanScene(QuestDef q, Vector3 spot)
	{
		if (CaravanSceneHost.Near(spot, 15f) != null)
		{
			if (caravanSharedTold.Add(q.Id))
			{
				Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the caravan of another player stands here already and is shared.");
			}
			return;
		}
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < 4; i++)
		{
			if (TorchSpot(spot, i, list, out var spot2))
			{
				list.Add(spot2);
			}
		}
		float num = (caravanYaw.TryGetValue(q.Id, out var value) ? value : 0f);
		GameObject gameObject = CaravanSceneHost.Create(spot, num, list);
		if (gameObject == null)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the shared caravan object is missing, the caravan is built for the quester only.");
			GameObject gameObject2 = QuestVisuals.Build("caravanwagon", spot);
			gameObject2.transform.rotation = Quaternion.Euler(0f, num, 0f);
			gameObject = gameObject2;
			for (int j = 0; j < list.Count; j++)
			{
				things["D:" + q.Id + "cvtorch" + j] = QuestVisuals.Build("misttorch", list[j]);
			}
		}
		things["D:" + q.Id + "cvscene"] = gameObject;
		SpawnCaravanGuards(q, spot);
	}

	internal static void RestoreCaravan(Player player)
	{
		QuestDef questDef = QuestCatalog.Get("grelka_03_marble_caravan");
		if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active)
		{
			return;
		}
		int num = questDef.Objectives.FindIndex((ObjectiveDef x) => x.Kind == ObjectiveKind.RevealCaravan);
		int num2 = QuestProgress.Step(questDef);
		if (num < 0 || num2 <= num || num2 >= questDef.Objectives.Count - 1)
		{
			return;
		}
		Vector3? vector = SiteSpot(questDef, "cv");
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 position = player.transform.position;
		if (QuestObjectives.Flat(vector.Value, position) > 130f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector.Value)))
		{
			return;
		}
		if ((!things.TryGetValue("D:" + questDef.Id + "cvscene", out GameObject value) || !value) && CaravanSceneHost.Near(vector.Value, 15f) == null)
		{
			BuildCaravanScene(questDef, vector.Value);
			Plugin.Instance.LoggerGarden("Quest " + questDef.Id + ": the caravan with its guards and torches was gone (a relog?) and is made again at step " + num2 + ".");
		}
		string key = "D:" + questDef.Id + "@cv";
		if ((!things.TryGetValue(key, out GameObject value2) || !value2) && QuestDwarfFlag.Find(key, vector.Value) == null)
		{
			ObjectiveDef objectiveDef = questDef.Objectives.FirstOrDefault((ObjectiveDef x) => x.Kind == ObjectiveKind.AskDwarf && x.SiteKey == "cv");
			if (objectiveDef != null)
			{
				SpawnQuestDwarf(questDef, objectiveDef, key, vector.Value, position, num2);
			}
		}
	}

	private static bool RoofSpot(Vector3 centre, float reach, out Vector3 spot)
	{
		spot = default;
		float num = float.MinValue;
		bool result = false;
		for (int i = 0; i < 10; i++)
		{
			float f = (float)i * MathF.PI * 2f / 10f;
			float num2 = ((i == 0) ? 0f : (reach * 0.5f + UnityEngine.Random.Range(0f, reach * 0.5f)));
			Vector3 vector = centre + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
			if (Physics.Raycast(new Vector3(vector.x, centre.y + 60f, vector.z), Vector3.down, out var hitInfo, 140f) && hitInfo.normal.y > 0.7f && hitInfo.point.y > centre.y + 1.5f && hitInfo.point.y > num)
			{
				num = hitInfo.point.y;
				spot = hitInfo.point;
				result = true;
			}
		}
		return result;
	}

	private static bool RuinSpot(Vector3 centre, float reach, out Vector3 spot)
	{
		spot = default;
		float num = float.MaxValue;
		bool result = false;
		int mask = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
		float num2 = ((ZoneSystem.instance != null) ? ZoneSystem.instance.GetGroundHeight(centre) : centre.y);
		for (float num3 = 0f - reach; num3 <= reach; num3 += 1.5f)
		{
			for (float num4 = 0f - reach; num4 <= reach; num4 += 1.5f)
			{
				float num5 = num3 * num3 + num4 * num4;
				if (num5 > reach * reach)
				{
					continue;
				}
				RaycastHit[] array = Physics.RaycastAll(new Vector3(centre.x + num3, num2 + 30f, centre.z + num4), Vector3.down, 60f, mask, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < array.Length; i++)
				{
					RaycastHit raycastHit = array[i];
					if (raycastHit.normal.y < 0.8f || (!raycastHit.collider.GetComponentInParent<WearNTear>() && !raycastHit.collider.GetComponentInParent<Piece>()))
					{
						continue;
					}
					float num6 = raycastHit.point.y - num2;
					if (!(num6 < 0.2f) && !(num6 > 4f) && !Physics.CheckCapsule(raycastHit.point + Vector3.up * 0.45f, raycastHit.point + Vector3.up * 1.5f, 0.4f, mask, QueryTriggerInteraction.Ignore))
					{
						float num7 = Mathf.Sqrt(num5) - num6 * 0.4f;
						if (num7 < num)
						{
							num = num7;
							spot = raycastHit.point;
							result = true;
						}
					}
				}
			}
		}
		return result;
	}

	private static void TickLightBeacons(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector3 position = player.transform.position;
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "fwdone" + i) != null)
			{
				continue;
			}
			Vector2? vector = QuestProgress.Vec(q, "fw" + i);
			if (!vector.HasValue)
			{
				continue;
			}
			Vector3 vector2 = Ground(vector.Value);
			if (QuestObjectives.Flat(vector2, position) > 90f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector2)))
			{
				continue;
			}
			string key = "I:" + q.Id + "#" + step + "." + i;
			if (things.TryGetValue(key, out GameObject value) && (bool)value)
			{
				continue;
			}
			if (!Vec3(QuestProgress.Var(q, "fws" + i), out var v))
			{
				string key2 = q.Id + "/fw" + i;
				if (!RuinSpot(vector2, 10f, out v))
				{
					if (!ruinWait.TryGetValue(key2, out var value2))
					{
						ruinWait[key2] = Time.time;
						continue;
					}
					if (Time.time - value2 < 10f)
					{
						continue;
					}
					v = Dry(vector2);
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": no part of ruin " + i + " found after 10 s, the signal fire stands on the ground in its middle at " + v.ToString("F1") + ".");
				}
				else
				{
					Plugin.Instance.LoggerGarden("Quest " + q.Id + ": the signal fire of ruin " + i + " stands on a part of the ruin at " + v.ToString("F1") + ", " + (v.y - vector2.y).ToString("F1") + " m above its ground, " + QuestObjectives.Flat(v, vector2).ToString("F1") + " m from its middle.");
				}
				QuestProgress.SetVar(q, "fws" + i, v.x.ToString("R", CultureInfo.InvariantCulture) + ";" + v.y.ToString("R", CultureInfo.InvariantCulture) + ";" + v.z.ToString("R", CultureInfo.InvariantCulture));
			}
			GameObject go = Laid(q, "beacon", v);
			go.layer = LayerMask.NameToLayer("piece_nonsolid");
			BoxCollider boxCollider = go.AddComponent<BoxCollider>();
			boxCollider.size = new Vector3(1.6f, 1.6f, 1.6f);
			boxCollider.center = new Vector3(0f, 0.6f, 0f);
			int kk = i;
			QuestInteract questInteract = go.AddComponent<QuestInteract>();
			questInteract.Title = Tr.T("Old signal fire");
			questInteract.Prompt = o.Prompt ?? Tr.T("Light the signal fire");
			questInteract.Action = (Player p) => BeaconLit(q, step, o, kk, go, key);
			things[key] = go;
		}
	}

	private static bool BeaconLit(QuestDef q, int step, ObjectiveDef o, int k, GameObject go, string key)
	{
		if (QuestProgress.GetState(q) != QuestState.Active || QuestProgress.Step(q) != step || QuestProgress.Var(q, "fwdone" + k) != null)
		{
			return true;
		}
		Vector3 position = go.transform.position;
		int num = 0;
		for (int i = 0; i < o.Count; i++)
		{
			if (QuestProgress.Var(q, "fwdone" + i) != null)
			{
				num++;
			}
		}
		if (num + 1 >= o.Count && QuestProgress.Blocked(QuestProgress.StepGives(q, o)))
		{
			return true;
		}
		QuestProgress.SetVar(q, "fwdone" + k, "1");
		things.Remove(key);
		UnityEngine.Object.Destroy(go);
		Decor(q, "fwlit" + k, position, "beaconlit", Player.m_localPlayer ? Player.m_localPlayer.transform.position : position);
		int num2 = 0;
		for (int j = 0; j < o.Count; j++)
		{
			if (QuestProgress.Var(q, "fwdone" + j) != null)
			{
				num2++;
			}
		}
		if (num2 >= o.Count)
		{
			QuestProgress.Advance(q);
		}
		return true;
	}

	private static void FulingCamp(Player player, QuestDef q)
	{
		Vector2? vector = QuestProgress.Vec(q, "site");
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 vector2 = Dry(Ground(vector.Value));
		string key = "D:" + q.Id + "camp";
		int value2;
		if (!things.TryGetValue(key, out GameObject value) || !value)
		{
			if (QuestObjectives.Flat(vector2, player.transform.position) > 110f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(vector2)))
			{
				return;
			}
			value = FulingTentProp.Spawn(vector2, 0f);
			if (!value)
			{
				return;
			}
			things[key] = value;
			campSnapped[key] = Time.time;
			campChecks[key] = 0;
		}
		else if (campChecks.TryGetValue(key, out value2) && value2 < 4 && Time.time - campSnapped[key] > 8f)
		{
			campSnapped[key] = Time.time;
			campChecks[key] = value2 + 1;
			FulingTentProp.Snap(value, vector2);
		}
		Transform transform = value.transform.Find("bonfire");
		if ((bool)transform && transform.gameObject.activeSelf && QuestProgress.Var(q, "firedead") != null)
		{
			transform.gameObject.SetActive(value: false);
		}
	}

	private static void TickDestroy(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector2? vector = QuestProgress.Vec(q, o.SiteKey);
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 at = Ground(Dry(Ground(vector.Value)) + new Vector3(0f, 0f, 6.5f));
		string key = "I:" + q.Id + "#" + step;
		if ((things.TryGetValue(key, out GameObject value) && (bool)value) || QuestObjectives.Flat(at, player.transform.position) > 70f)
		{
			return;
		}
		GameObject go = new GameObject("IT quest signal fire");
		go.transform.position = at;
		go.layer = LayerMask.NameToLayer("piece");
		BoxCollider boxCollider = go.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(2.6f, 2.2f, 2.6f);
		boxCollider.center = new Vector3(0f, 1.1f, 0f);
		QuestBreakable questBreakable = go.AddComponent<QuestBreakable>();
		questBreakable.Title = Tr.T("Signal fire");
		questBreakable.Health = 90f;
		questBreakable.Broken = () =>
		{
			if (QuestProgress.GetState(q) == QuestState.Active && QuestProgress.Step(q) == step)
			{
				QuestProgress.SetVar(q, "firedead", "1");
				string[] array = new string[3] { "vfx_FireAddFuel", "sfx_wood_destroyed", "vfx_SawDust" };
				foreach (string name in array)
				{
					GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(name) : null);
					if ((bool)gameObject)
					{
						UnityEngine.Object.Instantiate(gameObject, at + Vector3.up * 0.5f, Quaternion.identity);
					}
				}
				things.Remove(key);
				UnityEngine.Object.Destroy(go);
				player.Message(MessageHud.MessageType.Center, Tr.T("The signal fire is out."));
				QuestProgress.Advance(q);
			}
		};
		things[key] = go;
	}

	private static void TickSea(Player player, QuestDef q, int step, ObjectiveDef o)
	{
		Vector3 position = player.transform.position;
		bool flag = ItBridge.TryTraderPosition(q.TraderId, out var position2);
		if (flag && QuestObjectives.Flat(position2, position) <= o.Radius)
		{
			for (int i = 0; i < SeaWaves.Length; i++)
			{
				QuestObjectives.Despawn(q, "sg.c" + i);
			}
			QuestProgress.Advance(q);
			return;
		}
		int num = Int(q, "sg.w");
		float num2 = Float(q, "sg.d");
		bool flag2 = ItBridge.TryTraderPosition(o.TargetTrader, out var position3);
		float num3 = ((flag & flag2) ? Mathf.Clamp(QuestObjectives.Flat(position2, position3) / 900f, 0.32f, 1f) : 1f);
		bool flag3 = true;
		if (num > 0)
		{
			string text = "sg.c" + (num - 1);
			if (QuestProgress.Var(q, text) != null)
			{
				Vector3? vector = QuestObjectives.PositionOf(q, text);
				if (vector.HasValue && QuestObjectives.Flat(vector.Value, position) > 200f)
				{
					QuestObjectives.Despawn(q, text);
					vector = null;
				}
				if (vector.HasValue)
				{
					flag3 = false;
				}
				else
				{
					QuestProgress.SetVar(q, text, null);
					QuestProgress.SetVar(q, "sg.next", (num2 + 250f * num3).ToString("R", CultureInfo.InvariantCulture));
				}
			}
		}
		if (QuestObjectives.ItemCount(o.Item) < 1 || !QuestObjectives.OnBoat(player) || WorldGenerator.instance == null)
		{
			QuestProgress.SetVar(q, "sg.last", null);
			return;
		}
		Vector2 vector2 = new Vector2(position.x, position.z);
		Vector2? vector3 = QuestProgress.Vec(q, "sg.last");
		QuestProgress.SetVec(q, "sg.last", vector2);
		bool flag4 = WorldGenerator.instance.GetHeight(position.x, position.z) < Sea - 6f;
		bool flag5 = (!flag || QuestObjectives.Flat(position2, position) > 120f) && (!flag2 || QuestObjectives.Flat(position3, position) > 120f);
		if (!flag4 || !flag5 || !vector3.HasValue)
		{
			return;
		}
		num2 += Mathf.Min(Vector2.Distance(vector3.Value, vector2), 20f);
		QuestProgress.SetVar(q, "sg.d", num2.ToString("R", CultureInfo.InvariantCulture));
		if (num >= SeaWaves.Length || !flag3)
		{
			return;
		}
		float num4 = Float(q, "sg.next");
		if (num4 <= 0f)
		{
			num4 = 150f * num3;
		}
		if (num2 < num4)
		{
			return;
		}
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(SeaWaves[num]) : null);
		if (!gameObject)
		{
			Plugin.Instance.LoggerGarden("Quest " + q.Id + ": sea creature '" + SeaWaves[num] + "' not found, wave skipped.");
			QuestProgress.SetVar(q, "sg.w", (num + 1).ToString());
			return;
		}
		Ship ship = player.GetControlledShip() ?? player.GetStandingOnShip();
		Vector3 vector4 = (ship ? ship.transform.forward : player.transform.forward);
		vector4.y = 0f;
		vector4.Normalize();
		Vector3 vector5 = position + vector4 * 50f;
		for (int j = 0; j < 24; j++)
		{
			Vector3 vector6 = position + Quaternion.Euler(0f, UnityEngine.Random.Range(-110f, 110f), 0f) * vector4 * UnityEngine.Random.Range(42f, 60f);
			if (WorldGenerator.instance.GetHeight(vector6.x, vector6.z) < Sea - 5f)
			{
				vector5 = vector6;
				break;
			}
		}
		vector5.y = Floating.GetLiquidLevel(vector5) - 1.2f;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, vector5, Quaternion.LookRotation(-vector4));
		BaseAI component = gameObject2.GetComponent<BaseAI>();
		if ((bool)component)
		{
			component.Alert();
		}
		QuestDungeon.Remember(q, "sg.c" + num, gameObject2);
		QuestProgress.SetVar(q, "sg.w", (num + 1).ToString());
		player.Message(MessageHud.MessageType.Center, num switch
		{
			1 => Tr.T("The smell carries. Something else has woken."),
			0 => Tr.T("The herbs stir in their bag. Something answers from below."),
			_ => Tr.T("The water goes cold. The worst of them has found you."),
		});
		Plugin.Instance.LoggerGarden("Quest " + q.Id + ": sea wave " + (num + 1) + " (" + SeaWaves[num] + ") after " + num2.ToString("F0") + " m.");
	}

	private static void Decor(QuestDef q, string key, Vector3 pos, string look, Vector3 player, bool lay = true)
	{
		if (string.IsNullOrEmpty(look))
		{
			return;
		}
		string text = "D:" + q.Id + key;
		if ((things.TryGetValue(text, out GameObject value) && (bool)value) || QuestObjectives.Flat(pos, player) > 90f || ((bool)ZNetScene.instance && !ZNetScene.instance.IsAreaReady(pos)))
		{
			return;
		}
		decorBuilt.TryGetValue(text, out var value2);
		if (value2 >= 4)
		{
			if (value2 == 4)
			{
				decorBuilt[text] = 5;
				Plugin.Instance.LoggerGarden("Quest scenery " + text + " was removed " + value2 + " times already, not building it again.");
			}
		}
		else
		{
			decorBuilt[text] = value2 + 1;
			things[text] = (lay ? Laid(q, look, pos) : QuestVisuals.Build(look, pos));
		}
	}

	private static void Persist(string look, Vector3 pos)
	{
		Dictionary<string, string> dictionary = Player.m_localPlayer?.m_customData;
		if (dictionary != null)
		{
			dictionary["it.placed." + QuestProgress.Tag + "." + look] = pos.x.ToString("R", CultureInfo.InvariantCulture) + ";" + pos.y.ToString("R", CultureInfo.InvariantCulture) + ";" + pos.z.ToString("R", CultureInfo.InvariantCulture);
		}
	}

	private static KeyValuePair<string, int> Named(string key)
	{
		if (sceneryNames.TryGetValue(key, out KeyValuePair<string, int> value))
		{
			return value;
		}
		string parts = key.Substring(2);
		int num = parts.IndexOf('#');
		string key2 = ((num >= 0) ? parts.Substring(0, num) : (QuestCatalog.All.Select((QuestDef x) => x.Id).FirstOrDefault((string i) => parts.StartsWith(i)) ?? parts));
		KeyValuePair<string, int> keyValuePair = new KeyValuePair<string, int>(key2, int.TryParse(parts.Substring(num + 1), out var result) ? result : int.MinValue);
		sceneryNames[key] = keyValuePair;
		return keyValuePair;
	}

	internal static void Maintain(Player player)
	{
		BarrelWaves(player);
		if (player != decorFor)
		{
			decorFor = player;
			decorBuilt.Clear();
		}
		foreach (string item in things.Keys.ToList())
		{
			GameObject gameObject = things[item];
			if (!gameObject)
			{
				things.Remove(item);
			}
			else
			{
				if (item.StartsWith("P:"))
				{
					continue;
				}
				KeyValuePair<string, int> keyValuePair = Named(item);
				QuestDef questDef = QuestCatalog.Get(keyValuePair.Key);
				bool flag = questDef != null && QuestProgress.GetState(questDef) == QuestState.Active;
				int value = keyValuePair.Value;
				if (flag && item.StartsWith("I:") && value != int.MinValue && value != QuestProgress.Step(questDef) && (value != QuestProgress.Step(questDef) + 1 || value >= questDef.Objectives.Count || questDef.Objectives[value - 1].Kind != ObjectiveKind.Marker))
				{
					flag = false;
				}
				if (!flag)
				{
					if (ZNetScene.instance != null)
					{
						ZNetScene.instance.Destroy(gameObject);
					}
					else
					{
						UnityEngine.Object.Destroy(gameObject);
					}
					things.Remove(item);
					decorBuilt.Remove(item);
				}
			}
		}
		try
		{
			RestoreExtractors(player);
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest extractors: " + ex.Message);
		}
		try
		{
			RestoreCaravan(player);
		}
		catch (Exception ex2)
		{
			Plugin.Instance.LoggerGarden("Quest caravan: " + ex2);
		}
		QuestDef questDef2 = QuestCatalog.Get("rudy_03_bait");
		if (questDef2 != null && QuestProgress.GetState(questDef2) == QuestState.Active && QuestProgress.Step(questDef2) >= 2)
		{
			Vector2? vector = QuestProgress.Vec(questDef2, "site");
			string key = "D:" + questDef2.Id + "keep1";
			if (vector.HasValue && (!things.TryGetValue(key, out GameObject value2) || !value2))
			{
				Vector3 vector2 = Dry(Ground(vector.Value));
				if (QuestObjectives.Flat(vector2, player.transform.position) <= 90f)
				{
					things[key] = Laid(questDef2, "bait spot", vector2);
					Decor(questDef2, "bait", vector2, "bait", player.transform.position);
				}
			}
		}
		Dictionary<string, string> customData = player.m_customData;
		if (customData == null)
		{
			return;
		}
		string[] array = new string[1] { "figurine" };
		foreach (string text in array)
		{
			if (!customData.TryGetValue("it.placed." + QuestProgress.Tag + "." + text, out var value3))
			{
				continue;
			}
			string key2 = "P:" + text;
			if (things.TryGetValue(key2, out GameObject value4) && (bool)value4)
			{
				continue;
			}
			string[] array2 = value3.Split(';');
			if (array2.Length == 3 && float.TryParse(array2[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				Vector3 vector3 = new Vector3(result, result2, result3);
				if (!(QuestObjectives.Flat(vector3, player.transform.position) > 90f))
				{
					things[key2] = QuestVisuals.Build(text, vector3);
				}
			}
		}
	}
}
