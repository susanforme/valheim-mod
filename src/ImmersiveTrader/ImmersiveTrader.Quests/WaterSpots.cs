using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode.Sea;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class WaterSpots : MonoBehaviour
{
	private const string Tell = "IT_waterspots";

	private const string All = "IT_waterspots_all";

	private const float Every = 5f;

	private const float Forget = 20f;

	private static readonly string[] Barrels = new string[3] { "bt0", "bt1", "bt2" };

	private static readonly string[] Shoal = new string[1] { "t" };

	private static readonly string[] Hideout = new string[1] { "isle" };

	private static readonly string[] Merchants = new string[1] { "wrecks" };

	private static readonly Dictionary<long, KeyValuePair<float, List<Vector3>>> told = new Dictionary<long, KeyValuePair<float, List<Vector3>>>();

	private static List<Vector3> world = new List<Vector3>();

	private ZRoutedRpc registered;

	private float next;

	private void Update()
	{
		ZRoutedRpc instance = ZRoutedRpc.instance;
		if (instance == null || ZNet.instance == null)
		{
			return;
		}
		if (instance != registered)
		{
			registered = instance;
			told.Clear();
			world = new List<Vector3>();
			instance.Register<ZPackage>("IT_waterspots", Told);
			instance.Register<ZPackage>("IT_waterspots_all", Heard);
		}
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 5f;
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				instance.InvokeRoutedRPC("IT_waterspots", Write(Mine(localPlayer, null)));
			}
			if (ZNet.instance.IsServer())
			{
				Serve(instance);
			}
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogWarning("Water places: " + ex);
		}
	}

	private static List<Vector3> Mine(Player player, string except)
	{
		List<Vector3> list = new List<Vector3>();
		foreach (SeaOrder item in SeaContracts.Held(player))
		{
			if (item.Step < item.Last)
			{
				list.Add(item.Target);
			}
		}
		Quest(list, "grimvald_q2_barrels", Barrels, except);
		Quest(list, "bjarki_03_kelp_barrels", Barrels, except);
		Quest(list, "grimvald_q3_shoal", Shoal, except);
		Quest(list, "grimvald_q4_brinewyrm", Shoal, except);
		Quest(list, "hrothgar_04_firewood", Hideout, except);
		Quest(list, "hrothgar_05_a_thief_dresses_warm", Merchants, except);
		return list;
	}

	private static void Quest(List<Vector3> list, string id, string[] names, string except)
	{
		if (id == except)
		{
			return;
		}
		QuestDef questDef = QuestCatalog.Get(id);
		if (questDef == null || QuestProgress.GetState(questDef) != QuestState.Active || QuestProgress.Step(questDef) >= questDef.Objectives.Count - 1)
		{
			return;
		}
		foreach (string text in names)
		{
			Vector2? vector = QuestProgress.Vec(questDef, text);
			if (vector.HasValue)
			{
				list.Add(new Vector3(vector.Value.x, 0f, vector.Value.y));
			}
		}
	}

	private static void Told(long sender, ZPackage package)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer())
		{
			told[sender] = new KeyValuePair<float, List<Vector3>>(Time.time, Read(package));
		}
	}

	private static void Heard(long sender, ZPackage package)
	{
		if (!(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			world = Read(package);
		}
	}

	private static void Serve(ZRoutedRpc rpc)
	{
		foreach (long item in (from x in told
			where Time.time - x.Value.Key > 20f
			select x.Key).ToList())
		{
			told.Remove(item);
		}
		world = told.Values.SelectMany((KeyValuePair<float, List<Vector3>> x) => x.Value).ToList();
		rpc.InvokeRoutedRPC(0L, "IT_waterspots_all", Write(world));
		if (world.Count == 0 || ZDOMan.instance == null)
		{
			return;
		}
		foreach (ZDO item2 in SeaEventServer.Leviathans())
		{
			Vector3 position = item2.GetPosition();
			if (Near(world, position, 300f))
			{
				ImmersiveTrader.Plugin.Log.LogInfo("Water places: a Leviathan at " + position.ToString("0") + " is taken out: a quest's place on the sea is within " + 300f.ToString("0") + " m.");
				item2.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(item2);
			}
		}
	}

	internal static bool Taken(Vector3 at, float distance)
	{
		return Near(world, at, distance);
	}

	internal static List<Vector3> Occupied(Player player, string except)
	{
		List<Vector3> own = ((except == null) ? new List<Vector3>() : Own(except));
		List<Vector3> list = world.Where((Vector3 x) => !Near(own, x, 1f)).ToList();
		if (player != null)
		{
			list.AddRange(Mine(player, except));
		}
		if (ItBridge.TryTraderPosition("grimvald", out var position))
		{
			Vector2 origin = new Vector2(position.x, position.z);
			foreach (Vector2 item in QuestWorld.DeepBarrels(origin))
			{
				list.Add(new Vector3(item.x, 0f, item.y));
			}
			Vector2? vector = QuestWorld.ShoalSpot(origin);
			if (vector.HasValue)
			{
				list.Add(new Vector3(vector.Value.x, 0f, vector.Value.y));
			}
		}
		return list;
	}

	private static List<Vector3> Own(string questId)
	{
		List<Vector3> list = new List<Vector3>();
		QuestDef questDef = QuestCatalog.Get(questId);
		if (questDef == null)
		{
			return list;
		}
		string[] barrels = Barrels;
		foreach (string text in barrels)
		{
			Vector2? vector = QuestProgress.Vec(questDef, text);
			if (vector.HasValue)
			{
				list.Add(new Vector3(vector.Value.x, 0f, vector.Value.y));
			}
		}
		return list;
	}

	internal static bool Near(List<Vector3> list, Vector3 at, float distance)
	{
		foreach (Vector3 item in list)
		{
			float num = item.x - at.x;
			float num2 = item.z - at.z;
			if (num * num + num2 * num2 <= distance * distance)
			{
				return true;
			}
		}
		return false;
	}

	private static ZPackage Write(List<Vector3> list)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(list.Count);
		foreach (Vector3 item in list)
		{
			zPackage.Write(item);
		}
		return zPackage;
	}

	private static List<Vector3> Read(ZPackage package)
	{
		List<Vector3> list = new List<Vector3>();
		int num = package.ReadInt();
		while (num > 0 && list.Count < 256)
		{
			list.Add(package.ReadVector3());
			num--;
		}
		return list;
	}
}
