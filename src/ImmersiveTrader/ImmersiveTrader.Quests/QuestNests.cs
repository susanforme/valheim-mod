using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestNests
{
	private sealed class Nest
	{
		internal Vector3 At;

		internal string State = "down";
	}

	private const string Prefab = "Spawner_GreydwarfNest";

	private const int Wanted = 3;

	private const float NewFrom = 200f;

	private const float NewTo = 600f;

	private const float FromBuildings = 20f;

	private const float FromCamps = 150f;

	private const float SameSpot = 3f;

	private const string Down = "down";

	private const string Up = "up";

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-nests.txt");

	internal static void Record(Vector3 at)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer())
		{
			List<string> others = new List<string>();
			List<Nest> list = Read(others);
			Nest nest = list.FirstOrDefault((Nest n) => QuestObjectives.Flat(n.At, at) < 3f);
			if (nest == null)
			{
				list.Add(nest = new Nest());
			}
			nest.At = at;
			nest.State = "down";
			Write(others, list);
		}
	}

	internal static void Restore()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null)
		{
			return;
		}
		if (!ItBridge.TryTraderPosition("rudy_warg", out var camp))
		{
			Log("Rudy's camp is not known; no nests were put back.");
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("Spawner_GreydwarfNest");
		if (!prefab)
		{
			Log("the nest prefab Spawner_GreydwarfNest is missing; no nests were put back.");
			return;
		}
		List<string> others = new List<string>();
		List<Nest> list = Read(others);
		list.RemoveAll((Nest n) => n.State == "up" && !Stands(n.At));
		int num = 3 - Enumerable.Count(list, (Nest n) => n.State == "up");
		int num2 = 0;
		int num3 = 0;
		foreach (Nest item in (from n in list
			where n.State == "down"
			orderby QuestObjectives.Flat(n.At, camp)
			select n).ToList())
		{
			if (num <= 0)
			{
				break;
			}
			if (Allowed(item.At) && !Stands(item.At))
			{
				Grow(prefab, item.At);
				item.State = "up";
				num--;
				num2++;
			}
		}
		System.Random random = new System.Random();
		int num4 = 0;
		while (num > 0 && num4 < 4000)
		{
			float f = (float)random.NextDouble() * MathF.PI * 2f;
			float num5 = 200f + 400f * (float)random.NextDouble();
			Vector2 p = new Vector2(camp.x + Mathf.Cos(f) * num5, camp.z + Mathf.Sin(f) * num5);
			if (QuestSites.IsLand(p, Heightmap.Biome.BlackForest, 0f, (num4 < 3000) ? 1 : 2))
			{
				Vector3 at = new Vector3(p.x, WorldGenerator.instance.GetHeight(p.x, p.y), p.y);
				if (Allowed(at) && !list.Any((Nest n) => QuestObjectives.Flat(n.At, at) < 3f))
				{
					Grow(prefab, at);
					list.Add(new Nest
					{
						At = at,
						State = "up"
					});
					num--;
					num3++;
				}
			}
			num4++;
		}
		Write(others, list);
		Log("nests for 'Cutting the Nests': " + num2 + " grown back, " + num3 + " new, " + Enumerable.Count(list, (Nest n) => n.State == "up") + " standing of " + 3 + "." + ((num > 0) ? (" No place was found for " + num + ".") : "") + " At: " + string.Join(", ", from n in list
			where n.State == "up"
			select Mathf.RoundToInt(n.At.x) + " " + Mathf.RoundToInt(n.At.z)));
	}

	private static bool Allowed(Vector3 at)
	{
		if (!QuestSites.NearCamp(new Vector2(at.x, at.z), 150f))
		{
			return !Around(at).Any((ZDO z) => z.GetLong(ZDOVars.s_creator, 0L) != 0L && QuestObjectives.Flat(z.GetPosition(), at) < 20f);
		}
		return false;
	}

	private static bool Stands(Vector3 at)
	{
		int hash = "Spawner_GreydwarfNest".GetStableHashCode();
		return Around(at).Any((ZDO z) => z.GetPrefab() == hash && QuestObjectives.Flat(z.GetPosition(), at) < 3f);
	}

	private static List<ZDO> Around(Vector3 at)
	{
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(at), new SimulationDistance(1, 0, classic: true), list);
		return list;
	}

	private static void Grow(GameObject prefab, Vector3 at)
	{
		ZNetView.StartGhostInit();
		try
		{
			UnityEngine.Object.Destroy(UnityEngine.Object.Instantiate(prefab, at, Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f)));
		}
		finally
		{
			ZNetView.FinishGhostInit();
		}
	}

	private static List<Nest> Read(List<string> others)
	{
		string text = ZNet.instance.GetWorldUID().ToString(CultureInfo.InvariantCulture);
		List<Nest> list = new List<Nest>();
		string[] array = StateFile.ReadLines(FilePath);
		foreach (string text2 in array)
		{
			string[] array2 = text2.Split('\t');
			float result;
			float result2;
			float result3;
			if (array2.Length != 5 || array2[0] != text)
			{
				others.Add(text2);
			}
			else if (float.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result) && float.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result2) && float.TryParse(array2[3], NumberStyles.Float, CultureInfo.InvariantCulture, out result3))
			{
				list.Add(new Nest
				{
					At = new Vector3(result, result2, result3),
					State = ((array2[4] == "up") ? "up" : "down")
				});
			}
		}
		return list;
	}

	private static void Write(List<string> others, List<Nest> nests)
	{
		string world = ZNet.instance.GetWorldUID().ToString(CultureInfo.InvariantCulture);
		List<string> list = new List<string>(others);
		list.AddRange(nests.Select((Nest n) => string.Join("\t", world, n.At.x.ToString("R", CultureInfo.InvariantCulture), n.At.y.ToString("R", CultureInfo.InvariantCulture), n.At.z.ToString("R", CultureInfo.InvariantCulture), n.State)));
		try
		{
			StateFile.Rewrite(FilePath, list);
		}
		catch (Exception ex)
		{
			Log("the list of nests could not be written (" + ex.Message + ").");
		}
	}

	private static void Log(string text)
	{
		Plugin.Instance.LoggerGarden("Quest: " + text);
	}
}
