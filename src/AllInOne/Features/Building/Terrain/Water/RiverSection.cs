using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class RiverSection : MonoBehaviour
{
	[HarmonyPatch(typeof(Game), "Start")]
	private static class Game_Start_Patch
	{
		private static void Prefix()
		{
			Loaded.Clear();
			BuiltBy.Clear();
			BuiltOrder.Clear();
		}
	}

	internal const string PrefabName = "mm_river_section";

	private static readonly int IdHash = SaveKeys.HoeRiverId.GetStableHashCode();

	private static readonly int DataHash = SaveKeys.HoeRiverData.GetStableHashCode();

	private static readonly int UndoHash = SaveKeys.HoeRiverUndo.GetStableHashCode();

	private const int DataVersion = 3;

	private const int UndoVersion = 1;

	private const float ZoneSize = 64f;

	private const float RunMargin = 2f;

	private static GameObject prefab;

	private ZNetView nview;

	private RiverWater water;

	private List<RiverWater.Run> course;

	private float courseDepth;

	private readonly List<GameObject> fallVisuals = new List<GameObject>();

	private const int RemoveNone = 0;

	private const int RemoveRestore = 1;

	private const int RemoveOnly = 2;

	private static readonly int RemovedHash = SaveKeys.HoeRiverRemoved.GetStableHashCode();

	private const float RemoveCheckInterval = 1f;

	private static readonly List<RiverSection> Loaded = new List<RiverSection>();

	private static readonly Dictionary<object, long> BuiltBy = new Dictionary<object, long>();

	private static readonly Queue<object> BuiltOrder = new Queue<object>();

	private const int BuiltKept = 64;

	private const float FishInterval = 45f;

	private const float FishSpacing = 20f;

	private const int MaxFish = 4;

	private const float MinFishDepth = 1.5f;

	internal static readonly int FishHash = SaveKeys.HoeRiverFish.GetStableHashCode();

	private Vector3 ZoneMiddle => ZoneCentre(ZoneKey(base.transform.position));

	private Rect ZoneRect
	{
		get
		{
			Vector3 zoneMiddle = ZoneMiddle;
			return new Rect(zoneMiddle.x - 32f, zoneMiddle.z - 32f, 64f, 64f);
		}
	}

	internal static void Setup()
	{
		if (!(prefab != null))
		{
			GameObject gameObject = PrefabManager.Instance.CreateEmptyPrefab("mm_river_section");
			if (!(gameObject == null))
			{
				UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<MeshRenderer>());
				UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<MeshFilter>());
				UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Collider>());
				gameObject.AddComponent<RiverSection>();
				PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
				prefab = gameObject;
			}
		}
	}

	internal static long ZoneKey(Vector3 point)
	{
		return ZoneKey(Zone(point.x), Zone(point.z));
	}

	private static long ZoneKey(int x, int z)
	{
		return ((long)x << 32) | (uint)z;
	}

	private static int Zone(float value)
	{
		return Mathf.FloorToInt((value + 32f) / 64f);
	}

	private static Vector3 ZoneCentre(long key)
	{
		return new Vector3((float)(int)(key >> 32) * 64f, 0f, (float)(int)key * 64f);
	}

	internal static byte[] CaptureGround(Heightmap heightmap, TerrainComp comp, RampHeightmapEdit edit)
	{
		float[] array = Terrain_Comp.LevelDelta(comp);
		float[] array2 = Terrain_Comp.SmoothDelta(comp);
		bool[] array3 = Terrain_Comp.ModifiedHeight(comp);
		bool[] array4 = Terrain_Comp.ModifiedPaint(comp);
		Color[] array5 = Terrain_Comp.PaintMask(comp);
		int num = Terrain_Comp.Width(comp) + 1;
		ZPackage zPackage = new ZPackage();
		int num2 = 0;
		foreach (RampVertex vertex in edit.Vertices)
		{
			int num3 = vertex.Y * num + vertex.X;
			if (num3 >= 0 && num3 < array.Length)
			{
				zPackage.Write(num3);
				zPackage.Write(array[num3]);
				zPackage.Write(array2[num3]);
				zPackage.Write(array3[num3]);
				num2++;
			}
		}
		ZPackage zPackage2 = new ZPackage();
		int num4 = 0;
		foreach (RampPaintPixel item in edit.Paint)
		{
			int num5 = item.Y * num + item.X;
			if (num5 >= 0 && num5 < array5.Length)
			{
				Color color = (array4[num5] ? array5[num5] : heightmap.GetPaintMask(item.X, item.Y));
				zPackage2.Write(num5);
				zPackage2.Write(color.r);
				zPackage2.Write(color.g);
				zPackage2.Write(color.b);
				zPackage2.Write(color.a);
				zPackage2.Write(array4[num5]);
				num4++;
			}
		}
		ZPackage zPackage3 = new ZPackage();
		zPackage3.Write(heightmap.transform.position);
		zPackage3.Write(num2);
		zPackage3.Write(zPackage);
		zPackage3.Write(num4);
		zPackage3.Write(zPackage2);
		ZPackage zPackage4 = new ZPackage();
		zPackage4.Write(1);
		zPackage4.Write(1);
		zPackage4.Write(zPackage3);
		return zPackage4.GetArray();
	}

	internal static long Spawn(RiverShape shape, Dictionary<long, byte[]> groundByZone)
	{
		long num = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
		if (prefab == null)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] The river section prefab is missing; the river's water won't be saved.");
			return num;
		}
		float num2 = shape.StripHalfWidth + 2f;
		Dictionary<long, List<RiverWater.Run>> dictionary = new Dictionary<long, List<RiverWater.Run>>();
		foreach (RiverWater.Run item in shape.WaterSurface())
		{
			Dictionary<long, List<int>> dictionary2 = new Dictionary<long, List<int>>();
			for (int i = 0; i < item.Points.Count; i++)
			{
				Vector3 vector = item.Points[i];
				for (int j = Zone(vector.x - num2); j <= Zone(vector.x + num2); j++)
				{
					for (int k = Zone(vector.z - num2); k <= Zone(vector.z + num2); k++)
					{
						long key = ZoneKey(j, k);
						if (!dictionary2.TryGetValue(key, out var value))
						{
							value = (dictionary2[key] = new List<int>());
						}
						value.Add(i);
					}
				}
			}
			foreach (KeyValuePair<long, List<int>> item2 in dictionary2)
			{
				if (!dictionary.TryGetValue(item2.Key, out var value2))
				{
					value2 = new List<RiverWater.Run>();
					dictionary[item2.Key] = value2;
				}
				value2.AddRange(Runs(item, item2.Value));
			}
		}
		Dictionary<long, List<RiverShape.Fall>> dictionary3 = new Dictionary<long, List<RiverShape.Fall>>();
		foreach (RiverShape.Fall fall in shape.Falls)
		{
			long key2 = ZoneKey((fall.Lip + fall.Foot) * 0.5f);
			if (!dictionary3.TryGetValue(key2, out var value3))
			{
				value3 = (dictionary3[key2] = new List<RiverShape.Fall>());
			}
			value3.Add(fall);
		}
		HashSet<long> hashSet = new HashSet<long>(dictionary.Keys);
		hashSet.UnionWith(groundByZone.Keys);
		hashSet.UnionWith(dictionary3.Keys);
		foreach (long item3 in hashSet)
		{
			List<RiverWater.Run> value4;
			List<RiverWater.Run> list3 = (dictionary.TryGetValue(item3, out value4) ? value4 : new List<RiverWater.Run>());
			List<RiverShape.Fall> value5;
			List<RiverShape.Fall> list4 = (dictionary3.TryGetValue(item3, out value5) ? value5 : new List<RiverShape.Fall>());
			Vector3 position = ZoneCentre(item3);
			position.y = ((list3.Count > 0) ? list3[0].Points[0].y : ((list4.Count > 0) ? list4[0].Foot.y : shape.Centre.y));
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
			ZNetView component = gameObject.GetComponent<ZNetView>();
			ZDO zDO = ((component != null && component.IsValid()) ? component.GetZDO() : null);
			if (zDO == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				continue;
			}
			zDO.Set(IdHash, num);
			zDO.Set(ZDOVars.s_creator, Player.m_localPlayer.GetPlayerID());
			zDO.Set(DataHash, Pack(list3, list4, shape.StripHalfWidth, shape.Depth, shape.Level));
			if (groundByZone.TryGetValue(item3, out var value6))
			{
				zDO.Set(UndoHash, value6);
			}
		}
		return num;
	}

	private static List<RiverWater.Run> Runs(RiverWater.Run whole, List<int> indices)
	{
		List<Vector3> points = whole.Points;
		List<RiverWater.Run> list = new List<RiverWater.Run>();
		int num = points.Count - 1;
		int num2 = 0;
		while (num2 < indices.Count)
		{
			int num3 = indices[num2];
			int num4 = num3;
			while (num2 + 1 < indices.Count && indices[num2 + 1] <= num4 + 1)
			{
				num2++;
				num4 = indices[num2];
			}
			num2++;
			num3 = Mathf.Max(0, num3 - 1);
			num4 = Mathf.Min(num, num4 + 1);
			if (list.Count > 0 && num3 <= list[list.Count - 1].End)
			{
				num3 = list[list.Count - 1].Start;
				list.RemoveAt(list.Count - 1);
			}
			RiverWater.Run run = new RiverWater.Run
			{
				Source = (num3 == 0 && whole.Source),
				Mouth = (num4 == num && whole.Mouth),
				CutEnd = (num4 == num && whole.CutEnd),
				EndForward = ((num4 == num) ? whole.EndForward : Vector3.zero),
				Start = num3,
				End = num4
			};
			for (int i = num3; i <= num4; i++)
			{
				run.Points.Add(points[i]);
			}
			list.Add(run);
		}
		return list;
	}

	private static byte[] Pack(List<RiverWater.Run> runs, List<RiverShape.Fall> falls, float halfWidth, float depth, bool still)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(3);
		zPackage.Write(halfWidth);
		zPackage.Write(depth);
		zPackage.Write(still);
		zPackage.Write(runs.Count);
		foreach (RiverWater.Run run in runs)
		{
			zPackage.Write(run.Source);
			zPackage.Write(run.Mouth);
			zPackage.Write(run.CutEnd);
			zPackage.Write(run.EndForward);
			zPackage.Write(run.Points.Count);
			foreach (Vector3 point in run.Points)
			{
				zPackage.Write(point);
			}
		}
		zPackage.Write(falls.Count);
		foreach (RiverShape.Fall fall in falls)
		{
			zPackage.Write(fall.Lip);
			zPackage.Write(fall.Foot);
			zPackage.Write(fall.HalfWidth);
			zPackage.Write(fall.Profile.Length);
			float[] profile = fall.Profile;
			foreach (float data in profile)
			{
				zPackage.Write(data);
			}
		}
		return zPackage.GetArray();
	}

	private static bool Unpack(byte[] bytes, List<RiverWater.Run> runs, List<RiverShape.Fall> falls, out float halfWidth, out float depth, out bool still)
	{
		halfWidth = (depth = 0f);
		still = false;
		if (bytes == null || bytes.Length == 0)
		{
			return false;
		}
		ZPackage zPackage = new ZPackage(bytes);
		int num = zPackage.ReadInt();
		if (num < 1 || num > 3)
		{
			return false;
		}
		halfWidth = zPackage.ReadSingle();
		depth = zPackage.ReadSingle();
		if (num >= 3)
		{
			still = zPackage.ReadBool();
		}
		int num2 = zPackage.ReadInt();
		for (int i = 0; i < num2; i++)
		{
			RiverWater.Run run = new RiverWater.Run
			{
				Source = zPackage.ReadBool(),
				Mouth = zPackage.ReadBool()
			};
			if (num >= 2)
			{
				run.CutEnd = zPackage.ReadBool();
				run.EndForward = zPackage.ReadVector3();
			}
			int num3 = zPackage.ReadInt();
			for (int j = 0; j < num3; j++)
			{
				run.Points.Add(zPackage.ReadVector3());
			}
			runs.Add(run);
		}
		if (num >= 2)
		{
			int num4 = zPackage.ReadInt();
			for (int k = 0; k < num4; k++)
			{
				RiverShape.Fall fall = new RiverShape.Fall
				{
					Lip = zPackage.ReadVector3(),
					Foot = zPackage.ReadVector3(),
					HalfWidth = zPackage.ReadSingle()
				};
				fall.Profile = new float[zPackage.ReadInt()];
				for (int l = 0; l < fall.Profile.Length; l++)
				{
					fall.Profile[l] = zPackage.ReadSingle();
				}
				falls.Add(fall);
			}
		}
		return true;
	}

	private void Awake()
	{
		nview = GetComponent<ZNetView>();
	}

	private void Start()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		Loaded.Add(this);
		InvokeRepeating("CheckRemoved", 0f, 1f);
		if (nview.GetZDO().GetInt(RemovedHash) != 0)
		{
			return;
		}
		List<RiverWater.Run> list = new List<RiverWater.Run>();
		List<RiverShape.Fall> list2 = new List<RiverShape.Fall>();
		try
		{
			if (!Unpack(nview.GetZDO().GetByteArray(DataHash), list, list2, out var halfWidth, out var depth, out var still))
			{
				return;
			}
			if (list.Count > 0)
			{
				water = RiverWater.Create(base.transform, list, halfWidth, depth, ZoneRect, still);
				course = list;
				courseDepth = depth;
				InvokeRepeating("TendFish", UnityEngine.Random.Range(5f, 20f), 45f);
			}
			if (LandscapeTools.IsHeadless()) return;
			foreach (RiverShape.Fall item in list2)
			{
				fallVisuals.Add(RiverFall.Create(base.transform, item, halfWidth).gameObject);
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not make a river section's water at " + base.transform.position.ToString() + ": " + ex.Message);
		}
	}

	private void OnDestroy()
	{
		Loaded.Remove(this);
	}

	internal static bool TryGetRiver(Collider collider, out long riverId)
	{
		RiverSection riverSection = ((collider != null) ? collider.GetComponentInParent<RiverSection>() : null);
		riverId = ((riverSection != null && riverSection.nview != null && riverSection.nview.IsValid()) ? riverSection.nview.GetZDO().GetLong(IdHash, 0L) : 0);
		if (riverSection != null)
		{
			return riverId != 0;
		}
		return false;
	}

	internal static long UndoId(object source) => source != null && BuiltBy.TryGetValue(source, out var id) ? id : 0L;

	internal static void OnUndone(object source)
	{
		if (source != null) BuiltBy.Remove(source);
	}

	internal static void RememberUndo(object undoSource, long riverId)
	{
		BuiltBy[undoSource] = riverId;
		BuiltOrder.Enqueue(undoSource);
		while (BuiltOrder.Count > 64)
		{
			BuiltBy.Remove(BuiltOrder.Dequeue());
		}
	}

	// Only the server marks a river. Its loaded section owners perform the terrain restoration once.
	internal static bool TryRemove(long player, Vector3 origin, long riverId, int mode)
	{
		if (!ZNet.instance || !ZNet.instance.IsServer() || riverId == 0 || mode is not (1 or 2)) return false;
		var sections = new List<ZDO>();
		int index = 0;
		while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(PrefabName, sections, ref index)) { }
		sections.RemoveAll(item => item.GetLong(IdHash, 0L) != riverId || item.GetInt(RemovedHash) != 0);
		bool nearby = false;
		foreach (var item in sections)
		{
			if (mode == RemoveOnly && item.GetLong(ZDOVars.s_creator) != player) return false;
			byte[] data = item.GetByteArray(DataHash);
			if (data == null || data.Length < 12) return false;
			var header = new ZPackage(data);
			int version = header.ReadInt();
			if (version < 1 || version > DataVersion || (version >= 3 && data.Length < 13)) return false;
			header.ReadSingle();
			header.ReadSingle();
			bool moat = version >= 3 && header.ReadBool();
			if (moat ? !LandscapeSettings.enableMoat.Value : !LandscapeSettings.enableRiver.Value) return false;
			var centre = item.GetPosition();
			if (!WorldAccess.CanChange(centre, player, 46f)) return false;
			nearby |= RoadShape.Flat(origin, centre) <= 100f;
		}
		if (!nearby) return false;
		foreach (var item in sections)
		{
			item.SetOwner(ZDOMan.GetSessionID());
			item.Set(RemovedHash, mode);
			ZDOMan.instance.ForceSendZDO(item.m_uid);
		}
		return true;
	}

	private void CheckRemoved()
	{
		if (nview == null || !nview.IsValid())
		{
			return;
		}
		ZDO zDO = nview.GetZDO();
		int num = zDO.GetInt(RemovedHash);
		if (num == 0)
		{
			return;
		}
		if (water != null)
		{
			UnityEngine.Object.Destroy(water.gameObject);
			water = null;
		}
		foreach (GameObject fallVisual in fallVisuals)
		{
			if (fallVisual != null)
			{
				UnityEngine.Object.Destroy(fallVisual);
			}
		}
		fallVisuals.Clear();
		if (!nview.IsOwner())
		{
			return;
		}
		byte[] array = ((num == 1) ? zDO.GetByteArray(UndoHash) : null);
		if (array != null)
		{
			if (!GroundLoaded())
			{
				return;
			}
			Vector3 zoneMiddle = ZoneMiddle;
			if (PondWater.RestoreGround(array, "a removed river", guardPonds: true))
			{
				if (ClutterSystem.instance != null)
				{
					ClutterSystem.instance.ResetGrass(zoneMiddle, 48f);
				}
				TerrainUndo.Forget(zoneMiddle, 32f);
			}
		}
		ClutterPatch.RemoveRiverPlants(zDO.GetLong(IdHash, 0L), ZoneRect);
		CancelInvoke("CheckRemoved");
		CancelInvoke("TendFish");
		nview.Destroy();
	}

	private void TendFish()
	{
		if (!LandscapeTools.Enabled || !LandscapeSettings.riverFish.Value || water == null || course == null || courseDepth < 1.5f || ZNetScene.instance == null || nview == null || !nview.IsValid() || !nview.IsOwner() || nview.GetZDO().GetInt(RemovedHash) != 0)
		{
			return;
		}
		Rect zoneRect = ZoneRect;
		List<Vector3> list = new List<Vector3>();
		foreach (RiverWater.Run item in course)
		{
			foreach (Vector3 point in item.Points)
			{
				if (zoneRect.Contains(new Vector2(point.x, point.z)))
				{
					list.Add(point);
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		int num = Mathf.Clamp(Mathf.RoundToInt((float)list.Count / 20f), 1, 4);
		int num2 = 0;
		foreach (IMonoUpdater instance in Fish.Instances)
		{
			Fish fish = instance as Fish;
			if (!(fish == null))
			{
				Vector3 position = fish.transform.position;
				if (zoneRect.Contains(new Vector2(position.x, position.z)) && RiverWater.TryGetRiverAt(position, out var _, out var _))
				{
					num2++;
				}
			}
		}
		if (num2 >= num)
		{
			return;
		}
		Vector3 vector = list[UnityEngine.Random.Range(0, list.Count)];
		GameObject gameObject = ZNetScene.instance.GetPrefab(FishFor(vector)) ?? ZNetScene.instance.GetPrefab("Fish1");
		if (!(gameObject == null))
		{
			Vector3 position2 = vector + Vector3.down * Mathf.Min(1f, courseDepth * 0.5f);
			ZNetView component = UnityEngine.Object.Instantiate(gameObject, position2, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f)).GetComponent<ZNetView>();
			if (component != null && component.IsValid())
			{
				component.GetZDO().Set(FishHash, value: true);
			}
		}
	}

	private static string FishFor(Vector3 point)
	{
		return ((WorldGenerator.instance == null) ? Heightmap.Biome.Meadows : WorldGenerator.instance.GetBiome(point)) switch
		{
			Heightmap.Biome.BlackForest => "Fish2",
			Heightmap.Biome.Swamp => "Fish5",
			Heightmap.Biome.Mountain => "Fish4_cave",
			Heightmap.Biome.Plains => "Fish7",
			Heightmap.Biome.Mistlands => "Fish9",
			Heightmap.Biome.DeepNorth => "Fish10",
			Heightmap.Biome.AshLands => "Fish11",
			Heightmap.Biome.Ocean => "Fish3",
			_ => "Fish1",
		};
	}

	private bool GroundLoaded()
	{
		Heightmap heightmap = Heightmap.FindHeightmap(ZoneMiddle);
		if (heightmap == null || heightmap.IsDistantLod)
		{
			return false;
		}
		TerrainComp andCreateTerrainCompiler = heightmap.GetAndCreateTerrainCompiler();
		ZNetView zNetView = ((andCreateTerrainCompiler != null && Terrain_Comp.Initialized(andCreateTerrainCompiler)) ? Terrain_Comp.NView(andCreateTerrainCompiler) : null);
		if (zNetView != null)
		{
			return zNetView.IsValid();
		}
		return false;
	}
}
