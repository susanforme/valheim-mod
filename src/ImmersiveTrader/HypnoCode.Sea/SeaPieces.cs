using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaPieces
{
	internal sealed class TerrainGrid
	{
		internal float Half;

		internal float Step;

		internal int N;

		internal float[] H;

		internal bool TryGet(float x, float z, out float value)
		{
			value = 0f;
			if (x < 0f - Half || x > Half || z < 0f - Half || z > Half)
			{
				return false;
			}
			float num = (x + Half) / Step;
			float num2 = (z + Half) / Step;
			int num3 = Mathf.Min((int)num, N - 2);
			int num4 = Mathf.Min((int)num2, N - 2);
			float t = num - (float)num3;
			float t2 = num2 - (float)num4;
			float a = H[num4 * N + num3];
			float b = H[num4 * N + num3 + 1];
			float a2 = H[(num4 + 1) * N + num3];
			float b2 = H[(num4 + 1) * N + num3 + 1];
			value = Mathf.Lerp(Mathf.Lerp(a, b, t), Mathf.Lerp(a2, b2, t), t2);
			return true;
		}
	}

	private static readonly int TagKey = "itdung_sea_isl".GetStableHashCode();

	internal static bool IsTagged(ZNetView view)
	{
		ZDO zDO = ((view != null) ? view.GetZDO() : null);
		if (zDO != null)
		{
			return zDO.GetInt(TagKey) != 0;
		}
		return false;
	}

	internal static void Tag(GameObject go, int site)
	{
		ZNetView component = go.GetComponent<ZNetView>();
		ZDO zDO = ((component != null) ? component.GetZDO() : null);
		if (zDO != null)
		{
			zDO.Set(TagKey, site + 1);
			if (go.GetComponent<Piece>() != null && zDO.GetLong(ZDOVars.s_creator, 0L) == 0L)
			{
				zDO.Set(ZDOVars.s_creator, 1L);
			}
			if (go.GetComponent<WearNTear>() != null)
			{
				zDO.Set(ZDOVars.s_preSnow, value: true);
			}
		}
	}

	internal static GameObject Spawn(string prefabName, Vector3 pos, Quaternion rot, int site, bool damaged, Vector3 scale = default(Vector3))
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefabName) : null);
		if (gameObject == null || gameObject.GetComponent<ZNetView>() == null)
		{
			return null;
		}
		bool randomInitialDamage = WearNTear.m_randomInitialDamage;
		WearNTear.m_randomInitialDamage = damaged;
		GameObject gameObject2;
		try
		{
			gameObject2 = UnityEngine.Object.Instantiate(gameObject, pos, rot);
		}
		finally
		{
			WearNTear.m_randomInitialDamage = randomInitialDamage;
		}
		if (scale != Vector3.zero && scale != Vector3.one)
		{
			ZNetView component = gameObject2.GetComponent<ZNetView>();
			if (component != null)
			{
				component.SetLocalScale(scale);
			}
		}
		Tag(gameObject2, site);
		return gameObject2;
	}

	internal static void SetHealth(GameObject go, float fraction)
	{
		WearNTear wearNTear = ((go != null) ? go.GetComponent<WearNTear>() : null);
		ZNetView zNetView = ((go != null) ? go.GetComponent<ZNetView>() : null);
		if (!(wearNTear == null) && !(zNetView == null) && zNetView.GetZDO() != null)
		{
			float num = Mathf.Max(1f, wearNTear.m_health * Mathf.Clamp01(fraction));
			zNetView.GetZDO().Set(ZDOVars.s_health, num);
			zNetView.InvokeRPC(ZNetView.Everybody, "RPC_HealthChanged", num);
		}
	}

	private static bool Wanted(ZNetView view)
	{
		GameObject gameObject = view.gameObject;
		string prefabName = Utils.GetPrefabName(gameObject);
		if (prefabName.StartsWith("Spawner_", StringComparison.Ordinal) || prefabName.StartsWith("Music", StringComparison.Ordinal) || prefabName.StartsWith("DG_", StringComparison.Ordinal))
		{
			return false;
		}
		if (prefabName.IndexOf("Beehive", StringComparison.OrdinalIgnoreCase) >= 0 || prefabName.IndexOf("TreasureChest", StringComparison.OrdinalIgnoreCase) >= 0 || prefabName.IndexOf("Greydwarf", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return false;
		}
		if (gameObject.GetComponent<TerrainModifier>() != null || gameObject.GetComponent<MusicLocation>() != null || gameObject.GetComponent<SpawnArea>() != null || gameObject.GetComponent<CreatureSpawner>() != null)
		{
			return false;
		}
		if (!(gameObject.GetComponent<Piece>() != null) && !(gameObject.GetComponent<WearNTear>() != null) && !(gameObject.GetComponent<Pickable>() != null) && !(gameObject.GetComponent<Destructible>() != null) && !(gameObject.GetComponent<Door>() != null))
		{
			return prefabName.StartsWith("SwampTree", StringComparison.Ordinal);
		}
		return true;
	}

	internal static int SpawnLocation(string name, Vector3 pos, Quaternion rot, int site, bool damaged, bool everything = false)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return 0;
		}
		ZoneSystem.ZoneLocation zoneLocation = null;
		foreach (ZoneSystem.ZoneLocation location in instance.m_locations)
		{
			if (string.Equals(location.m_name, name, StringComparison.OrdinalIgnoreCase))
			{
				zoneLocation = location;
				break;
			}
		}
		if (zoneLocation == null || zoneLocation.m_prefab == null)
		{
			SeaLog.Warn("the game has no location " + name);
			return 0;
		}
		zoneLocation.m_prefab.Load();
		GameObject asset = zoneLocation.m_prefab.Asset;
		if (asset == null)
		{
			return 0;
		}
		ZNetView[] array = (everything ? asset.GetComponentsInChildren<ZNetView>(includeInactive: true) : Utils.GetEnabledComponentsInChildren<ZNetView>(asset));
		RandomSpawn[] array2 = (everything ? new RandomSpawn[0] : Utils.GetEnabledComponentsInChildren<RandomSpawn>(asset));
		Location component = asset.GetComponent<Location>();
		Vector3 position = asset.transform.position;
		Quaternion rotation = asset.transform.rotation;
		int num = 0;
		asset.transform.position = Vector3.zero;
		asset.transform.rotation = Quaternion.identity;
		try
		{
			RandomSpawn[] array3 = array2;
			for (int i = 0; i < array3.Length; i++)
			{
				array3[i].Prepare();
			}
			array3 = array2;
			foreach (RandomSpawn randomSpawn in array3)
			{
				randomSpawn.Randomize(pos + rot * randomSpawn.gameObject.transform.position, component);
			}
			bool randomInitialDamage = WearNTear.m_randomInitialDamage;
			WearNTear.m_randomInitialDamage = damaged;
			ZNetView[] array4;
			try
			{
				array4 = array;
				foreach (ZNetView zNetView in array4)
				{
					if ((everything || zNetView.gameObject.activeSelf) && Wanted(zNetView))
					{
						GameObject gameObject = UnityEngine.Object.Instantiate(zNetView.gameObject, pos + rot * zNetView.transform.position, rot * zNetView.transform.rotation);
						if (!gameObject.activeSelf)
						{
							gameObject.SetActive(value: true);
						}
						Tag(gameObject, site);
						num++;
					}
				}
			}
			finally
			{
				WearNTear.m_randomInitialDamage = randomInitialDamage;
			}
			array3 = array2;
			for (int i = 0; i < array3.Length; i++)
			{
				array3[i].Reset();
			}
			array4 = array;
			for (int i = 0; i < array4.Length; i++)
			{
				array4[i].gameObject.SetActive(value: true);
			}
			return num;
		}
		finally
		{
			asset.transform.position = position;
			asset.transform.rotation = rotation;
		}
	}

	internal static List<ZDO> Gather(Vector3 centre, float radius)
	{
		List<ZDO> list = new List<ZDO>();
		ZDOMan instance = ZDOMan.instance;
		if (instance == null)
		{
			return list;
		}
		HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
		Vector2s zone = ZoneSystem.GetZone(centre);
		int num = Mathf.CeilToInt(radius / 64f) + 1;
		for (int i = zone.x - num; i <= zone.x + num; i += 2)
		{
			for (int j = zone.y - num; j <= zone.y + num; j += 2)
			{
				List<ZDO> list2 = new List<ZDO>();
				instance.FindSectorObjects(new Vector2s(i, j), SimulationDistance.OriginalDistance, list2);
				foreach (ZDO item in list2)
				{
					if (hashSet.Add(item.m_uid))
					{
						Vector3 position = item.GetPosition();
						float num2 = position.x - centre.x;
						float num3 = position.z - centre.z;
						if (num2 * num2 + num3 * num3 <= radius * radius)
						{
							list.Add(item);
						}
					}
				}
			}
		}
		return list;
	}

	internal static bool IsPiece(ZDO z)
	{
		return z.GetLong(ZDOVars.s_creator, 0L) != 0;
	}

	internal static bool IsOurs(ZDO z)
	{
		return z.GetInt(TagKey) != 0;
	}

	internal static int Clear(ZDO island, string kind, float radius)
	{
		List<ZDO> list = Gather(island.GetPosition(), radius);
		List<ZDO> list2 = new List<ZDO>();
		bool flag = false;
		foreach (ZDO item in list)
		{
			if (IsOurs(item))
			{
				list2.Add(item);
			}
			else if (IsPiece(item))
			{
				list2.Add(item);
				flag = true;
			}
		}
		if (flag)
		{
			try
			{
				WriteFile(island, kind, list2, FileFor(kind) + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
			}
			catch (Exception ex)
			{
				SeaLog.Warn("the backup of the island's pieces failed: " + ex.Message);
			}
		}
		foreach (ZDO item2 in list2)
		{
			SeaIslandDirector.Remove(item2);
		}
		return list2.Count;
	}

	internal static string FileFor(string kind)
	{
		return Path.Combine(Paths.ConfigPath, "TestDung-island-" + kind + ".sea");
	}

	private static string F(float v)
	{
		return v.ToString("0.###", CultureInfo.InvariantCulture);
	}

	private static int WriteFile(ZDO island, string kind, List<ZDO> zdos, string path)
	{
		ZNetScene instance = ZNetScene.instance;
		Quaternion quaternion = Quaternion.Inverse(island.GetRotation());
		Vector3 position = island.GetPosition();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("# TestDung island ").Append(kind).Append(": prefab;x;y;z;qx;qy;qz;qw;health;sx;sy;sz  (island's own space, y over the water)\n");
		int num = 0;
		foreach (ZDO zdo in zdos)
		{
			if (!IsPiece(zdo))
			{
				continue;
			}
			GameObject prefab = instance.GetPrefab(zdo.GetPrefab());
			if (!(prefab == null))
			{
				Vector3 vector = quaternion * (zdo.GetPosition() - position);
				Quaternion quaternion2 = quaternion * zdo.GetRotation();
				float v = 1f;
				WearNTear component = prefab.GetComponent<WearNTear>();
				if (component != null)
				{
					v = Mathf.Clamp01(zdo.GetFloat(ZDOVars.s_health, component.m_health) / component.m_health);
				}
				Vector3 vec = zdo.GetVec3(ZDOVars.s_scaleHash, Vector3.one);
				stringBuilder.Append(prefab.name).Append(';').Append(F(vector.x))
					.Append(';')
					.Append(F(vector.y))
					.Append(';')
					.Append(F(vector.z))
					.Append(';')
					.Append(F(quaternion2.x))
					.Append(';')
					.Append(F(quaternion2.y))
					.Append(';')
					.Append(F(quaternion2.z))
					.Append(';')
					.Append(F(quaternion2.w))
					.Append(';')
					.Append(F(v))
					.Append(';')
					.Append(F(vec.x))
					.Append(';')
					.Append(F(vec.y))
					.Append(';')
					.Append(F(vec.z))
					.Append('\n');
				num++;
			}
		}
		File.WriteAllText(path, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return num;
	}

	internal static string ThingsFile(string kind)
	{
		return FileFor(kind) + ".things";
	}

	internal static string TerrainFile(string kind)
	{
		return FileFor(kind) + ".terrain";
	}

	internal static HashSet<string> PlantNames()
	{
		HashSet<string> hashSet = new HashSet<string>();
		ZoneSystem instance = ZoneSystem.instance;
		if (instance != null)
		{
			foreach (ZoneSystem.ZoneVegetation item in instance.m_vegetation)
			{
				if (item.m_prefab != null)
				{
					hashSet.Add(item.m_prefab.name);
				}
			}
		}
		return hashSet;
	}

	internal static int RemovePlants(Vector3 centre, float radius)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return 0;
		}
		HashSet<string> hashSet = PlantNames();
		int num = 0;
		foreach (ZDO item in Gather(centre, radius))
		{
			if (!IsOurs(item))
			{
				GameObject prefab = instance.GetPrefab(item.GetPrefab());
				if (prefab != null && hashSet.Contains(prefab.name))
				{
					SeaIslandDirector.Remove(item);
					num++;
				}
			}
		}
		return num;
	}

	private static int WriteThings(SeaIsland island, float radius)
	{
		ZDO record = island.Record;
		ZNetScene instance = ZNetScene.instance;
		HashSet<string> hashSet = PlantNames();
		Quaternion quaternion = Quaternion.Inverse(record.GetRotation());
		Vector3 position = record.GetPosition();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("# TestDung island ").Append(island.Kind).Append(" plants and stones: prefab;x;y;z;qx;qy;qz;qw;sx;sy;sz\n");
		int num = 0;
		foreach (ZDO item in Gather(position, radius))
		{
			if (!IsPiece(item))
			{
				GameObject prefab = instance.GetPrefab(item.GetPrefab());
				if (!(prefab == null) && hashSet.Contains(prefab.name))
				{
					Vector3 vector = quaternion * (item.GetPosition() - position);
					Quaternion quaternion2 = quaternion * item.GetRotation();
					Vector3 vec = item.GetVec3(ZDOVars.s_scaleHash, Vector3.one);
					stringBuilder.Append(prefab.name).Append(';').Append(F(vector.x))
						.Append(';')
						.Append(F(vector.y))
						.Append(';')
						.Append(F(vector.z))
						.Append(';')
						.Append(F(quaternion2.x))
						.Append(';')
						.Append(F(quaternion2.y))
						.Append(';')
						.Append(F(quaternion2.z))
						.Append(';')
						.Append(F(quaternion2.w))
						.Append(';')
						.Append(F(vec.x))
						.Append(';')
						.Append(F(vec.y))
						.Append(';')
						.Append(F(vec.z))
						.Append('\n');
					num++;
				}
			}
		}
		File.WriteAllText(ThingsFile(island.Kind), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return num;
	}

	internal static List<StampPiece> LoadThings(string kind)
	{
		List<StampPiece> list = new List<StampPiece>();
		int num = 0;
		string text = ThingsFile(kind);
		if (!File.Exists(text))
		{
			return list;
		}
		try
		{
			string[] array = File.ReadAllLines(text);
			foreach (string text2 in array)
			{
				if (text2.Length == 0 || text2[0] == '#')
				{
					continue;
				}
				string[] array2 = text2.Split(';');
				if (array2.Length >= 11)
				{
					if (array2[0].IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						num++;
						continue;
					}
					list.Add(new StampPiece
					{
						Prefab = array2[0],
						Position = new Vector3(Num(array2[1]), Num(array2[2]), Num(array2[3])),
						Rotation = new Quaternion(Num(array2[4]), Num(array2[5]), Num(array2[6]), Num(array2[7])),
						Scale = new Vector3(Num(array2[8]), Num(array2[9]), Num(array2[10]))
					});
				}
			}
			SeaLog.Info("island " + kind + ": " + list.Count + " plant(s) read from " + text + ((num > 0) ? (" (" + num + " boulder(s) left out)") : ""));
		}
		catch (Exception ex)
		{
			SeaLog.Warn("the plants of island " + kind + " could not be read: " + ex.Message);
		}
		return list;
	}

	private static int WriteTerrain(SeaIsland island, float half)
	{
		int num = Mathf.CeilToInt(half * 2f / 2f) + 1;
		Land ground = island.Ground;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(F(half)).Append(';').Append(F(2f))
			.Append(';')
			.Append(num)
			.Append('\n');
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float x = 0f - half + (float)j * 2f;
				float z = 0f - half + (float)i * 2f;
				float num3;
				if (Heightmap.GetHeight(island.transform.TransformPoint(new Vector3(x, 0f, z)), out var height))
				{
					num3 = height - island.transform.position.y;
				}
				else
				{
					num2++;
					num3 = ground?.Height(x, z) ?? 0f;
				}
				if (j > 0)
				{
					stringBuilder.Append(';');
				}
				stringBuilder.Append(num3.ToString("0.##", CultureInfo.InvariantCulture));
			}
			stringBuilder.Append('\n');
		}
		File.WriteAllText(TerrainFile(island.Kind), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (num2 > 0)
		{
			SeaLog.Warn("terrain save: " + num2 + " point(s) were in zones that are not loaded; the island's formula was used there. Stand on the island so that all its zones are loaded.");
		}
		return num * num;
	}

	internal static TerrainGrid LoadTerrain(string kind)
	{
		string path = TerrainFile(kind);
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			string[] array = File.ReadAllLines(path);
			string[] array2 = array[0].Split(';');
			TerrainGrid terrainGrid = new TerrainGrid
			{
				Half = Num(array2[0]),
				Step = Num(array2[1]),
				N = int.Parse(array2[2], CultureInfo.InvariantCulture)
			};
			terrainGrid.H = new float[terrainGrid.N * terrainGrid.N];
			for (int i = 0; i < terrainGrid.N; i++)
			{
				string[] array3 = array[1 + i].Split(';');
				for (int j = 0; j < terrainGrid.N; j++)
				{
					terrainGrid.H[i * terrainGrid.N + j] = Num(array3[j]);
				}
			}
			return terrainGrid;
		}
		catch (Exception ex)
		{
			SeaLog.Warn("the ground of island " + kind + " could not be read: " + ex.Message);
			return null;
		}
	}

	internal static float SnapshotHalf(string kind)
	{
		if (!(kind == "fort_torment"))
		{
			if (!(kind == "belmont"))
			{
				return 62f;
			}
			return 75f;
		}
		return 140f;
	}

	internal static string Save(SeaIsland island, float radius)
	{
		ZDO record = island.Record;
		if (record == null)
		{
			return "The island has no record.";
		}
		List<ZDO> list = new List<ZDO>();
		foreach (ZDO item in Gather(record.GetPosition(), radius))
		{
			if (IsPiece(item))
			{
				list.Add(item);
			}
		}
		int num = WriteFile(record, island.Kind, list, FileFor(island.Kind));
		int num2 = WriteThings(island, radius);
		int num3 = WriteTerrain(island, SnapshotHalf(island.Kind));
		return island.Kind + ": " + num + " piece(s), " + num2 + " plant(s) and stone(s) and " + num3 + " ground point(s) written to " + FileFor(island.Kind) + " (+ .things, .terrain). The island is made from these files when it is next made afresh (plan version change); the game's own plants are then not planted again.";
	}

	internal static List<StampPiece> LoadFile(string kind)
	{
		List<StampPiece> list = new List<StampPiece>();
		string text = FileFor(kind);
		if (!File.Exists(text))
		{
			return list;
		}
		try
		{
			string[] array = File.ReadAllLines(text);
			foreach (string text2 in array)
			{
				if (text2.Length != 0 && text2[0] != '#')
				{
					string[] array2 = text2.Split(';');
					if (array2.Length >= 8)
					{
						StampPiece item = new StampPiece
						{
							Prefab = array2[0],
							Position = new Vector3(Num(array2[1]), Num(array2[2]), Num(array2[3])),
							Rotation = new Quaternion(Num(array2[4]), Num(array2[5]), Num(array2[6]), Num(array2[7])),
							Scale = ((array2.Length > 11) ? new Vector3(Num(array2[9]), Num(array2[10]), Num(array2[11])) : Vector3.one),
							Health = ((array2.Length > 8) ? Num(array2[8]) : (-1f))
						};
						list.Add(item);
					}
				}
			}
			SeaLog.Info("island " + kind + ": " + list.Count + " piece(s) read from " + text);
		}
		catch (Exception ex)
		{
			SeaLog.Warn("the file of island " + kind + " could not be read: " + ex.Message);
		}
		return list;
	}

	private static float Num(string s)
	{
		return float.Parse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
	}
}
