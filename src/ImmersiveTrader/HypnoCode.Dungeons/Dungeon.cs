using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Dungeon : MonoBehaviour
{
	private const float Pitch = 9f;

	internal const float Lift = 5000f;

	private const int LayoutVersion = 2;

	private ZNetView view;

	private string built = "";

	private GameObject generated;

	private EnvZone envZone;

	private float born;

	private static readonly FieldInfo triggeredZone = AccessTools.Field(typeof(EnvZone), "s_triggered");

	internal static readonly Vector3 HollowCentre = new Vector3(-0.47f, 1.3f, -3.1f);

	internal static readonly Vector3 HollowHalf = new Vector3(0.85f, 1.4f, 0.9f);

	private void Awake()
	{
		view = GetComponentInParent<ZNetView>();
		born = Time.time;
	}

	private void Update()
	{
		if (view == null || !view.IsValid())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		string text = zDO.GetString("tdg_layout");
		if (text.Length == 0)
		{
			if (built.Length > 0)
			{
				Clear();
				built = "";
			}
			if (view.IsOwner() && Time.time - born > 0.5f)
			{
				Generate(zDO);
			}
			return;
		}
		if (text != built)
		{
			try
			{
				Rebuild(text);
				built = text;
			}
			catch (Exception ex)
			{
				built = text;
				Host.Log.LogError("IT dung dungeon build: " + ex);
			}
		}
		if (view.IsOwner() && zDO.GetInt("tdg_v") < 2)
		{
			DestroyContent();
			zDO.Set("tdg_v", 2);
		}
		if (!view.IsOwner() || zDO.GetInt("tdg_content") != 0 || !(generated != null))
		{
			return;
		}
		zDO.Set("tdg_content", 1);
		try
		{
			SpawnContent(zDO);
		}
		catch (Exception ex2)
		{
			Host.Log.LogError("IT dung dungeon content: " + ex2);
		}
	}

	private void Generate(ZDO zdo)
	{
		int num = zdo.GetInt("tdg_rooms");
		if (num <= 0)
		{
			num = new System.Random().Next(Host.MinRooms.Value, Math.Max(Host.MinRooms.Value, Host.MaxRooms.Value) + 1);
		}
		int seed = new System.Random().Next(1, int.MaxValue);
		List<Cell> list = Layouts.Generate(seed, num);
		zdo.Set("tdf_treasure_from", 1f);
		zdo.Set("tdf_treasure_to", 1f);
		zdo.Set("tdf_treasure_t0", 0L);
		foreach (Cell item in list)
		{
			if (!(item.Kind != "flood"))
			{
				string text = "tdf_f" + item.X + "_" + item.Z + "_";
				zdo.Set(text + "from", 0f);
				zdo.Set(text + "to", 0f);
				zdo.Set(text + "t0", 0L);
			}
		}
		zdo.Set("tdg_content", 0);
		zdo.Set("tdg_ids", "");
		zdo.Set("tdg_v", 2);
		zdo.Set("tdg_layout", Layouts.Serialize(seed, list));
		Host.Log.LogInfo("IT dung dungeon: seed " + seed + ", " + list.Count + " rooms.");
	}

	internal void Regenerate()
	{
		if (!(view == null) && view.IsValid())
		{
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			DestroyContent();
			view.GetZDO().Set("tdg_layout", "");
		}
	}

	internal void DestroyContent()
	{
		if (view == null || !view.IsValid() || ZDOMan.instance == null)
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		string text = zDO.GetString("tdg_ids");
		int num = 0;
		string[] array = text.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(':');
			if (array2.Length != 2 || !long.TryParse(array2[0], out var result) || !uint.TryParse(array2[1], out var result2))
			{
				continue;
			}
			ZDO zDO2 = ZDOMan.instance.GetZDO(new ZDOID(result, result2));
			if (zDO2 != null)
			{
				ZDOID connectionZDOID = zDO2.GetConnectionZDOID(ZDOExtraData.ConnectionType.Spawned);
				ZDO zDO3 = (connectionZDOID.IsNone() ? null : ZDOMan.instance.GetZDO(connectionZDOID));
				if (zDO3 != null)
				{
					zDO3.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(zDO3);
					num++;
				}
				zDO2.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zDO2);
				num++;
			}
		}
		zDO.Set("tdg_ids", "");
		zDO.Set("tdg_content", 0);
		if (num > 0)
		{
			Host.Log.LogInfo("IT dung dungeon: removed " + num + " chest/spawner/creature object(s).");
		}
	}

	private void Clear()
	{
		ReleaseEnvironment();
		if (generated != null)
		{
			UnityEngine.Object.Destroy(generated);
		}
		generated = null;
	}

	private void OnDestroy()
	{
		ReleaseEnvironment();
	}

	private void ReleaseEnvironment()
	{
		if ((object)envZone == null)
		{
			return;
		}
		try
		{
			if (triggeredZone != null && triggeredZone.GetValue(null) == envZone)
			{
				triggeredZone.SetValue(null, null);
				if (EnvMan.instance != null)
				{
					EnvMan.instance.SetForceEnvironment("");
				}
				Host.Log.LogInfo("IT dung dungeon: lifted its environment (removed with the player inside).");
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung dungeon environment: " + ex.Message);
		}
		envZone = null;
	}

	private void Rebuild(string layout)
	{
		Clear();
		List<Cell> list = Layouts.Parse(layout);
		if (list.Count == 0)
		{
			Host.Log.LogError("IT dung dungeon: the layout could not be read.");
			return;
		}
		generated = new GameObject("Generated");
		generated.transform.SetParent(base.transform, worldPositionStays: false);
		GameObject gameObject = new GameObject("Interior");
		gameObject.transform.SetParent(generated.transform, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.up * 5000f;
		Transform transform = gameObject.transform;
		Dictionary<int, Cell> dictionary = new Dictionary<int, Cell>();
		foreach (Cell item in list)
		{
			dictionary[Layouts.Key(item.X, item.Z)] = item;
		}
		HashSet<long> hashSet = new HashSet<long>();
		FloodVolume floodVolume = null;
		Cell cell = null;
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		foreach (Cell item2 in list)
		{
			Vector3 vector = new Vector3((float)item2.X * 9f, 0f, (float)item2.Z * 9f);
			num = Math.Min(num, item2.X);
			num2 = Math.Max(num2, item2.X);
			num3 = Math.Min(num3, item2.Z);
			num4 = Math.Max(num4, item2.Z);
			for (int i = -3; i <= 3; i += 2)
			{
				for (int j = -3; j <= 3; j += 2)
				{
					Scenery.Piece("stone_floor_2x2", transform, vector + new Vector3(i, -0.5f, j), Quaternion.identity);
				}
			}
			if (Host.Ceiling.Value)
			{
				float[] array = new float[2] { -2f, 2f };
				foreach (float x in array)
				{
					for (int l = -3; l <= 3; l += 2)
					{
						Scenery.Piece("stone_wall_4x2", transform, vector + new Vector3(x, 4.5f, l), Quaternion.Euler(90f, 0f, 0f));
					}
				}
			}
			for (int m = -1; m <= 1; m += 2)
			{
				for (int n = -1; n <= 1; n += 2)
				{
					hashSet.Add(((long)(2 * item2.X + m) << 32) | (uint)(2 * item2.Z + n + 1000));
				}
			}
			Edge(transform, vector + new Vector3(0f, 0f, 4.5f), alongX: true, (item2.Doors & 1) != 0);
			Edge(transform, vector + new Vector3(4.5f, 0f, 0f), alongX: false, (item2.Doors & 2) != 0);
			if (!dictionary.TryGetValue(Layouts.Key(item2.X, item2.Z - 1), out var value))
			{
				Edge(transform, vector + new Vector3(0f, 0f, -4.5f), alongX: true, door: false);
			}
			if (!dictionary.TryGetValue(Layouts.Key(item2.X - 1, item2.Z), out value))
			{
				Edge(transform, vector + new Vector3(-4.5f, 0f, 0f), alongX: false, door: false);
			}
			GameObject gameObject2 = new GameObject("Room_" + item2.X + "_" + item2.Z + "_" + item2.Kind);
			gameObject2.transform.SetParent(transform, worldPositionStays: false);
			gameObject2.transform.localPosition = vector;
			Light light = new GameObject("Light").AddComponent<Light>();
			light.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			light.transform.localPosition = new Vector3(0f, 3.2f, 0f);
			light.type = LightType.Point;
			light.range = 13f;
			light.intensity = 1.1f;
			light.color = new Color(1f, 0.75f, 0.5f);
			light.shadows = LightShadows.None;
			if (item2.Kind == "treasure")
			{
				floodVolume = MakeFlood(gameObject2.transform, "treasure");
			}
			else if (item2.Kind == "flood")
			{
				FloodVolume flood = MakeFlood(gameObject2.transform, "f" + item2.X + "_" + item2.Z);
				WallFall.Make(gameObject2.transform, 3f, flood, drain: true);
				FloodPlate.Make(gameObject2.transform, new Vector3(-2.5f, 0f, -2.5f), flood, 0.85f, 0f, latch: true, 0.3f);
			}
			else if (item2.Kind == "lever")
			{
				cell = item2;
			}
		}
		foreach (long item3 in hashSet)
		{
			int num5 = (int)(item3 >> 32);
			int num6 = (int)(item3 & 0xFFFFFFFFu) - 1000;
			Vector3 vector2 = new Vector3((float)num5 * 9f / 2f, 0f, (float)num6 * 9f / 2f);
			for (int num7 = 0; num7 < 6; num7++)
			{
				Scenery.Piece("stone_wall_1x1", transform, vector2 + new Vector3(0f, -1.5f + (float)num7, 0f), Quaternion.identity);
			}
		}
		if (cell != null && floodVolume != null)
		{
			Transform parent = transform.Find("Room_" + cell.X + "_" + cell.Z + "_lever");
			Vector3[] array2 = new Vector3[4]
			{
				new Vector3(0f, 1.3f, 3.85f),
				new Vector3(3.85f, 1.3f, 0f),
				new Vector3(0f, 1.3f, -3.85f),
				new Vector3(-3.85f, 1.3f, 0f)
			};
			float[] array3 = new float[4] { 180f, -90f, 0f, 90f };
			int[] array4 = new int[4] { 1, 2, 4, 8 };
			bool flag = false;
			for (int num8 = 0; num8 < 4; num8++)
			{
				if (flag)
				{
					break;
				}
				if ((cell.Doors & array4[num8]) == 0)
				{
					FloodLever.Make(parent, array2[num8], Quaternion.Euler(0f, array3[num8], 0f), floodVolume, Host.N("the treasure room"));
					flag = true;
				}
			}
			if (!flag)
			{
				FloodLever.Make(parent, new Vector3(3f, 1.3f, 3.85f), Quaternion.Euler(0f, 180f, 0f), floodVolume, Host.N("the treasure room"));
			}
		}
		GameObject gameObject3 = new GameObject("Environment");
		gameObject3.transform.SetParent(transform, worldPositionStays: false);
		BoxCollider boxCollider = gameObject3.AddComponent<BoxCollider>();
		boxCollider.isTrigger = true;
		float x2 = (float)(num + num2) * 9f / 2f;
		float z = (float)(num3 + num4) * 9f / 2f;
		gameObject3.transform.localPosition = new Vector3(x2, 1f, z);
		boxCollider.size = new Vector3((float)(num2 - num) * 9f + 9f, 8f, (float)(num4 - num3) * 9f + 9f);
		EnvZone envZone = gameObject3.AddComponent<EnvZone>();
		envZone.m_environment = "SunkenCrypt";
		envZone.m_force = true;
		this.envZone = envZone;
		Transform transform2 = new GameObject("ArriveInside").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 0.1f, -2.5f);
		Transform transform3 = new GameObject("ArriveOutside").transform;
		transform3.SetParent(generated.transform, worldPositionStays: false);
		transform3.localPosition = new Vector3(0f, 0.3f, -2.5f);
		transform3.localRotation = Quaternion.Euler(0f, 180f, 0f);
		Entrance(generated.transform);
		DungeonDoor.MakeZone(generated.transform, HollowCentre, HollowHalf, Host.T("Enter the dungeon"), transform2);
		DungeonDoor.Make(transform, new Vector3(0f, 1f, -3.93f), Host.T("Leave the dungeon"), transform3);
		Host.Log.LogInfo("IT dung dungeon built: " + list.Count + " rooms, " + 5000f.ToString("0") + " m above the entrance.");
	}

	private static void Entrance(Transform parent)
	{
		Models.Make("tree", "tree", parent, new Vector3(0f, -0.3f, 0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.5555556f, "static_solid");
	}

	private static FloodVolume MakeFlood(Transform parent, string id)
	{
		GameObject gameObject = new GameObject("Flood_" + id);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		FloodVolume floodVolume = gameObject.AddComponent<FloodVolume>();
		floodVolume.Id = id;
		floodVolume.Width = 8f;
		floodVolume.Length = 8f;
		floodVolume.Height = 4f;
		floodVolume.Origin = Vector3.zero;
		return floodVolume;
	}

	private static void Edge(Transform root, Vector3 centre, bool alongX, bool door)
	{
		Quaternion localRotation = (alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f));
		Vector3 vector = (alongX ? Vector3.right : Vector3.forward);
		float[] array = new float[3] { -1f, 1f, 3f };
		for (int i = 0; i < array.Length; i++)
		{
			float num = array[i];
			if (door && i == 1)
			{
				float[] array2 = new float[2] { -3f, 3f };
				foreach (float num2 in array2)
				{
					Scenery.Piece("stone_wall_2x1", root, centre + vector * num2 + Vector3.up * (num - 0.5f), localRotation);
					Scenery.Piece("stone_wall_2x1", root, centre + vector * num2 + Vector3.up * (num + 0.5f), localRotation);
				}
			}
			else
			{
				Scenery.Piece("stone_wall_4x2", root, centre + vector * -2f + Vector3.up * num, localRotation);
				Scenery.Piece("stone_wall_4x2", root, centre + vector * 2f + Vector3.up * num, localRotation);
			}
		}
	}

	private void SpawnContent(ZDO zdo)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || generated == null)
		{
			return;
		}
		List<string> list = new List<string>();
		System.Random random = new System.Random(zdo.GetString("tdg_layout").GetHashCode());
		GameObject prefab = instance.GetPrefab(Host.ChestPrefab.Value);
		GameObject prefab2 = instance.GetPrefab(Host.SpawnerPrefab.Value);
		if (prefab == null)
		{
			Host.Log.LogWarning("IT dung dungeon: chest prefab " + Host.ChestPrefab.Value + " not found.");
		}
		if (prefab2 == null)
		{
			Host.Log.LogWarning("IT dung dungeon: spawner prefab " + Host.SpawnerPrefab.Value + " not found.");
		}
		foreach (Cell item in Layouts.Parse(zdo.GetString("tdg_layout")))
		{
			Vector3 vector = new Vector3((float)item.X * 9f, 5000f, (float)item.Z * 9f);
			if (item.Kind == "treasure" && prefab != null)
			{
				Add(list, UnityEngine.Object.Instantiate(prefab, transform.TransformPoint(vector + new Vector3(0f, 0.05f, 3f)), transform.rotation * Quaternion.Euler(0f, 180f, 0f)));
			}
			if ((item.Kind == "hall" || item.Kind == "lever" || item.Kind == "treasure") && prefab2 != null && random.NextDouble() < (double)Host.SpawnerChance.Value)
			{
				Add(list, UnityEngine.Object.Instantiate(prefab2, transform.TransformPoint(vector + new Vector3((item.Kind == "treasure") ? (-2.5f) : 0f, 0.1f, (item.Kind == "treasure") ? (-2f) : 0f)), transform.rotation));
			}
		}
		zdo.Set("tdg_ids", string.Join(",", list.ToArray()));
		Host.Log.LogInfo("IT dung dungeon: " + list.Count + " chest/spawner object(s) made.");
	}

	private static void Add(List<string> ids, GameObject made)
	{
		ZNetView zNetView = ((made != null) ? made.GetComponent<ZNetView>() : null);
		if (!(zNetView == null) && zNetView.IsValid())
		{
			ZDOID uid = zNetView.GetZDO().m_uid;
			ids.Add(uid.UserID + ":" + uid.ID);
		}
	}

	internal static Dungeon Nearest(Vector3 from, float within)
	{
		Dungeon result = null;
		float num = within;
		Dungeon[] array = UnityEngine.Object.FindObjectsOfType<Dungeon>();
		foreach (Dungeon dungeon in array)
		{
			Vector3 position = dungeon.transform.position;
			float num2 = Mathf.Min(Vector3.Distance(position, from), Vector3.Distance(position + Vector3.up * 5000f, from));
			if (num2 < num)
			{
				num = num2;
				result = dungeon;
			}
		}
		return result;
	}
}
