using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class SeaIslandDirector : MonoBehaviour
{
	private float next = 8f;

	private bool done;

	private string doneFor = "";

	private int doneTier = -1;

	private static readonly string[] Contents = new string[21]
	{
		"Skeleton", "Skeleton_Poison", "Troll", "Greydwarf_Elite", "Greydwarf_Shaman", "Draugr", "Draugr_Elite", "Draugr_Ranged", "TreasureChest_meadows", "TreasureChest_meadows_01",
		"TreasureChest_meadows_combat", "TreasureChest_swamp", "TreasureChest_mountains", "TreasureChest_plains_stone", "TreasureChest_trollcave", "TreasureChest_blackforest", "Pickable_Flint", "Pickable_Stone", "Pickable_Branch", "Pickable_Mushroom",
		"Pickable_Thistle"
	};

	internal static HashSet<string> RideNames
	{
		get
		{
			HashSet<string> hashSet = new HashSet<string>(Contents);
			hashSet.Add(SeaNames.Fire);
			hashSet.Add(SeaNames.Brazier);
			hashSet.Add(SeaNames.RiteBrazier);
			hashSet.Add(SeaNames.Torch);
			hashSet.Add(SeaNames.Door);
			hashSet.Add(SeaNames.Gate);
			hashSet.Add(SeaNames.Reward);
			foreach (string item in CreatureNames())
			{
				hashSet.Remove(item);
			}
			return hashSet;
		}
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 5f;
		if (!SeaSettings.Islands || !SeaProgress.Open || ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || ZNetScene.instance == null || !SeaWater.Ready)
		{
			done = false;
			return;
		}
		string text = ((ZNet.World != null) ? ZNet.World.m_uid.ToString() : "");
		try
		{
			SeaTerrain.BlockRocks();
			SeaTerrain.RegenerateZones();
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.terrain.regen", "terrain: " + ex);
		}
		if (done && doneFor == text && doneTier == SeaProgress.Tier())
		{
			return;
		}
		try
		{
			Ensure();
			done = true;
			doneFor = text;
			doneTier = SeaProgress.Tier();
		}
		catch (Exception ex2)
		{
			SeaLog.Error("the islands could not be placed: " + ex2);
			next = Time.time + 30f;
		}
	}

	internal static List<ZDO> Existing()
	{
		List<ZDO> list = new List<ZDO>();
		int index = 0;
		for (int i = 0; i < 200000; i++)
		{
			if (ZDOMan.instance.GetAllZDOsWithPrefabIterative(SeaNames.Island, list, ref index))
			{
				break;
			}
		}
		HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
		List<ZDO> list2 = new List<ZDO>();
		foreach (ZDO item in list)
		{
			if (hashSet.Add(item.m_uid))
			{
				list2.Add(item);
			}
		}
		return list2;
	}

	internal static void Remove(ZDO z)
	{
		if (z != null)
		{
			if (!z.IsOwner())
			{
				z.SetOwner(ZDOMan.GetSessionID());
			}
			ZDOMan.instance.DestroyZDO(z);
		}
	}

	private static List<string> CreatureNames()
	{
		List<string> list = new List<string> { "Skeleton", "Skeleton_Poison", "Troll", "Greydwarf_Elite", "Greydwarf_Shaman", "Draugr", "Draugr_Elite", "Draugr_Ranged" };
		for (int i = 1; i <= 7; i++)
		{
			foreach (CorsairRole value in Enum.GetValues(typeof(CorsairRole)))
			{
				list.Add(SeaCorsairs.IdOf(i, value));
			}
		}
		foreach (string key in SeaCorsairs.Defs.Keys)
		{
			if (!list.Contains(key))
			{
				list.Add(key);
			}
		}
		return list;
	}

	internal static int Clean(ZDO island)
	{
		Vector3 position = island.GetPosition();
		List<string> list = new List<string>(Contents);
		list.Add(SeaNames.Fire);
		list.Add(SeaNames.Brazier);
		list.Add(SeaNames.RiteBrazier);
		list.Add(SeaNames.Torch);
		list.Add(SeaNames.Door);
		list.Add(SeaNames.Gate);
		list.Add(SeaNames.Reward);
		list.AddRange(CreatureNames());
		int num = SeaPieces.Clear(island, island.GetString(SeaNames.Key("kind")), IslandPlans.Radius(island.GetString(SeaNames.Key("kind"))));
		foreach (string item in list)
		{
			List<ZDO> list2 = new List<ZDO>();
			int index = 0;
			for (int i = 0; i < 200000; i++)
			{
				if (ZDOMan.instance.GetAllZDOsWithPrefabIterative(item, list2, ref index))
				{
					break;
				}
			}
			foreach (ZDO item2 in list2)
			{
				Vector3 position2 = item2.GetPosition();
				if ((position2.x - position.x) * (position2.x - position.x) + (position2.z - position.z) * (position2.z - position.z) > 8100f)
				{
					continue;
				}
				ZNetView zNetView = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(item2) : null);
				GameObject gameObject = ((zNetView != null) ? zNetView.gameObject : null);
				if (gameObject != null)
				{
					ZNetScene.instance.Destroy(gameObject);
					num++;
					continue;
				}
				if (!item2.IsOwner())
				{
					item2.SetOwner(ZDOMan.GetSessionID());
				}
				ZDOMan.instance.DestroyZDO(item2);
				num++;
			}
		}
		return num;
	}

	private static void Purge(ZDO island)
	{
		Vector3 position = island.GetPosition();
		int num = Clean(island);
		Remove(island);
		SeaLog.Info("islands: an island of an older plan at " + position.ToString("0") + " taken away with " + num + " object(s) of its.");
	}

	internal static void Ensure()
	{
		foreach (ZDO item in Existing())
		{
			if (item.GetInt(SeaNames.Key("ver")) != 21)
			{
				Purge(item);
			}
		}
		Dictionary<int, List<ZDO>> dictionary = new Dictionary<int, List<ZDO>>();
		foreach (ZDO item2 in Existing())
		{
			if (item2.GetInt(SeaNames.Key("ver")) == 21)
			{
				int key = item2.GetInt(SeaNames.Key("site"), -1);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<ZDO>());
				}
				value.Add(item2);
			}
		}
		HashSet<int> hashSet = new HashSet<int>();
		foreach (KeyValuePair<int, List<ZDO>> item3 in dictionary)
		{
			if (item3.Value.Count == 1)
			{
				hashSet.Add(item3.Key);
				continue;
			}
			SeaLog.Info("islands: " + item3.Value.Count + " islands at one place (site " + item3.Key + "): all taken away, one is made again.");
			foreach (ZDO item4 in item3.Value)
			{
				Purge(item4);
			}
		}
		int stableHashCode = SeaNames.Island.GetStableHashCode();
		GameObject prefab = ZNetScene.instance.GetPrefab(SeaNames.Island);
		int num = 0;
		foreach (SeaSite island in SeaWorld.Islands)
		{
			if (island.Found && !hashSet.Contains(island.Index) && IslandPlans.RequiredTier(island.Kind, island.Index) <= SeaProgress.Tier())
			{
				ZDO zDO = ZDOMan.instance.CreateNewZDO(island.Pos, stableHashCode);
				zDO.Persistent = true;
				ZNetView zNetView = ((prefab != null) ? prefab.GetComponent<ZNetView>() : null);
				if (zNetView != null)
				{
					zDO.Type = zNetView.m_type;
					zDO.Distant = zNetView.m_distant;
				}
				zDO.SetPrefab(stableHashCode);
				zDO.SetRotation(Quaternion.Euler(0f, island.Yaw, 0f));
				zDO.Set(SeaNames.Key("site"), island.Index);
				zDO.Set(SeaNames.Key("kind"), island.Kind);
				zDO.Set(SeaNames.Key("ver"), 21);
				num++;
			}
		}
		SeaLog.Info("islands: " + num + " made, " + hashSet.Count + " were there.");
	}
}
