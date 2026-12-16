using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

public sealed class LevWatch : MonoBehaviour
{
	private const float Unvisited = 900f;

	private static readonly MethodInfo CreateObject = AccessTools.Method(typeof(ZNetScene), "CreateObject");

	private static readonly MethodInfo CheckForChanges = AccessTools.Method(typeof(Container), "CheckForChanges");

	private float next;

	private readonly HashSet<ZDOID> reached = new HashSet<ZDOID>();

	private readonly Dictionary<int, LevCastleShape> shapes = new Dictionary<int, LevCastleShape>();

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 2f;
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer() || ZDOMan.instance == null || ZNetScene.instance == null || ZoneSystem.instance == null)
		{
			return;
		}
		try
		{
			Look(instance, WorldRecords.Of("it_lev_castle"));
		}
		catch (Exception ex)
		{
			Host.Log.LogError("lev castle: the watch failed: " + ex);
			next = Time.time + 10f;
		}
	}

	private void Look(ZNet net, List<ZDO> found)
	{
		List<ZDO> allCharacterZDOS = net.GetAllCharacterZDOS();
		if (allCharacterZDOS.Count == 0)
		{
			return;
		}
		HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
		SimulationDistance syncedSimulationDistance = net.GetSyncedSimulationDistance();
		foreach (ZDO item in found)
		{
			if (!hashSet.Add(item.m_uid) || item.GetInt(LevCastle.K("edit")) == 1)
			{
				continue;
			}
			LevCastleShape levCastleShape = ShapeOf(item);
			bool flag = false;
			bool flag2 = false;
			foreach (ZDO item2 in allCharacterZDOS)
			{
				Vector3 position = item2.GetPosition();
				if (InRange(position, item.GetPosition(), syncedSimulationDistance))
				{
					flag = true;
				}
				Vector3 local = Local(item, position);
				LevLayout levLayout = LevLayout.Of(item);
				if (position.y > item.GetPosition().y - 1f && Mathf.Abs(local.x) < 130f && Mathf.Abs(local.z) < 130f && (levCastleShape.Inland(local.x, local.z) >= 0f || (levLayout.TwoIslands && levLayout.InBuilding(local))))
				{
					flag2 = true;
				}
			}
			bool flag3 = !flag2 && item.GetInt(LevCastle.K("visited")) == 0 && LevCastle.Elapsed(item.GetLong(LevCastle.K("born"), 0L)) >= 900f;
			if (flag)
			{
				reached.Add(item.m_uid);
			}
			if (((!flag && reached.Contains(item.m_uid)) || flag3) && !HoldsGrave(item, levCastleShape))
			{
				Remove(item, levCastleShape, flag3 ? "nobody set foot on it for a quarter of an hour" : "no player has it in range any more");
			}
		}
	}

	internal static void Drop(ZDO island, string why)
	{
		LevLayout layout = LevLayout.Of(island);
		int num = island.GetInt(LevCastle.K("biome"));
		Remove(island, new LevCastleShape(island.GetInt(LevCastle.K("seed"), 1), layout, num == 3, num == 2), why);
	}

	private LevCastleShape ShapeOf(ZDO island)
	{
		int num = island.GetInt(LevCastle.K("seed"), 1);
		LevLayout levLayout = LevLayout.Of(island);
		int num2 = island.GetInt(LevCastle.K("biome"));
		bool mountain = num2 == 3;
		bool swamp = num2 == 2;
		int key = (num * 31 + levLayout.Id) * 31 + num2;
		if (!shapes.TryGetValue(key, out var value))
		{
			value = (shapes[key] = new LevCastleShape(num, levLayout, mountain, swamp));
		}
		return value;
	}

	private static Vector3 Local(ZDO island, Vector3 point)
	{
		Vector3 vector = point - island.GetPosition();
		vector.y = 0f;
		return Quaternion.Inverse(island.GetRotation()) * vector;
	}

	private static bool InRange(Vector3 player, Vector3 island, SimulationDistance distance)
	{
		Vector2s zone = ZoneSystem.GetZone(player);
		Vector2s zone2 = ZoneSystem.GetZone(island);
		if (distance.IsClassic)
		{
			return Mathf.Max(Mathf.Abs(zone.x - zone2.x), Mathf.Abs(zone.y - zone2.y)) <= distance.TotalSimulationDistance;
		}
		if (!ZoneSystem.instance.ZonesWithinRadius(zone, zone2, distance.TotalSimulationDistance, ghostZone: true))
		{
			return ZoneSystem.instance.ZonesWithinRadius(zone, zone2, distance.NearSimulationDistance);
		}
		return true;
	}

	private static bool HoldsGrave(ZDO island, LevCastleShape shape)
	{
		int stableHashCode = "Player_tombstone".GetStableHashCode();
		foreach (ZDO item in SeaPieces.Gather(island.GetPosition(), 150f))
		{
			if (item.GetPrefab() == stableHashCode)
			{
				Vector3 vector = Local(island, item.GetPosition());
				if (shape.Meshed(vector.x, vector.z))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void Remove(ZDO island, LevCastleShape shape, string why)
	{
		Vector3 position = island.GetPosition();
		int site = island.GetInt(LevCastle.K("site"), 200000);
		int num = 0;
		int num2 = 0;
		List<ZDO> list = SeaPieces.Gather(position, 150f);
		foreach (ZDO item in list)
		{
			if (item.m_uid == island.m_uid || LevCastle.IsOf(item, site))
			{
				continue;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
			if (!(prefab == null) && LevCastle.IsPlayersBuilding(item, prefab))
			{
				Vector3 vector = Local(island, item.GetPosition());
				if (shape.Meshed(vector.x, vector.z) && Break(item))
				{
					num++;
				}
			}
		}
		foreach (ZDO item2 in list)
		{
			if (!(item2.m_uid == island.m_uid) && item2.IsValid())
			{
				GameObject prefab2 = ZNetScene.instance.GetPrefab(item2.GetPrefab());
				bool num3 = prefab2 != null && prefab2.GetComponent<TerrainComp>() != null && LevIsland.IsIslandSpot(item2.GetPosition()) && Vector3.Distance(item2.GetPosition(), new Vector3(position.x, item2.GetPosition().y, position.z)) < 2f;
				bool flag = false;
				if (prefab2 != null && prefab2.GetComponent<TreeLog>() != null)
				{
					Vector3 vector2 = Local(island, item2.GetPosition());
					flag = shape.Meshed(vector2.x, vector2.z);
				}
				if (num3 || flag || LevCastle.IsOf(item2, site))
				{
					SeaIslandDirector.Remove(item2);
					num2++;
				}
			}
		}
		int num4 = island.GetInt(LevCastle.K("mn"));
		for (int i = 0; i < num4 && i < 40; i++)
		{
			ZDOID zDOID = island.GetZDOID(LevCastle.K("m" + i));
			ZDO zDO = (zDOID.IsNone() ? null : ZDOMan.instance.GetZDO(zDOID));
			if (zDO != null)
			{
				SeaIslandDirector.Remove(zDO);
				num2++;
			}
		}
		Host.Log.LogInfo("lev castle: the island at " + position.ToString("0") + " is gone (" + why + "): " + num2 + " object(s) of its taken away, " + num + " built piece(s) of players broken.");
		SeaIslandDirector.Remove(island);
	}

	private static bool Break(ZDO z)
	{
		try
		{
			ZNetView zNetView = ZNetScene.instance.FindInstance(z);
			GameObject gameObject = ((zNetView != null) ? zNetView.gameObject : ((GameObject)CreateObject.Invoke(ZNetScene.instance, new object[1] { z })));
			if (gameObject == null)
			{
				return false;
			}
			gameObject.GetComponent<ZNetView>().ClaimOwnership();
			Container[] componentsInChildren = gameObject.GetComponentsInChildren<Container>();
			foreach (Container obj in componentsInChildren)
			{
				CheckForChanges.Invoke(obj, null);
			}
			LevDrops.Breaking = true;
			try
			{
				WearNTear component = gameObject.GetComponent<WearNTear>();
				if (component != null)
				{
					component.Remove();
				}
				else
				{
					gameObject.GetComponent<Piece>().DropResources();
					ZNetScene.instance.Destroy(gameObject);
				}
			}
			finally
			{
				LevDrops.Breaking = false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("lev castle: a piece could not be broken: " + ex.Message);
			return false;
		}
	}
}
