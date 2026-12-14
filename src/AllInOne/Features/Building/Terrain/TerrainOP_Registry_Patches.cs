using System.Collections.Generic;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

[HarmonyPatch(typeof(ObjectDB), "UpdateRegisters")]
internal static class TerrainOP_Registry_Patches
{
	private static List<TerrainOp> _ours;

	private static readonly HashSet<string> _ourNames = new HashSet<string>();

	internal static bool IsOurs(TerrainOp op)
	{
		if (op != null && Ours().Count > 0)
		{
			return _ourNames.Contains(Utils.GetPrefabName(op.gameObject.name));
		}
		return false;
	}

	internal static void AddOurName(string prefabName)
	{
		_ourNames.Add(prefabName);
	}

	private static List<TerrainOp> Ours()
	{
		if (_ours != null)
		{
			return _ours;
		}
		_ours = new List<TerrainOp>();
		AssetBundle dirtyhoe = LandscapeTools.dirtyhoe;
		if (dirtyhoe == null)
		{
			return _ours;
		}
		GameObject[] array = dirtyhoe.LoadAllAssets<GameObject>();
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null))
			{
				TerrainOp component = gameObject.GetComponent<TerrainOp>();
				if (component != null)
				{
					_ours.Add(component);
					_ourNames.Add(gameObject.name);
				}
			}
		}
		AllInOnePlugin.Log.LogInfo($"[MyDirtyHoe] {_ours.Count} terrain op prefab(s) to register with ObjectDB");
		return _ours;
	}

	private static void Prefix(ObjectDB __instance)
	{
		if (__instance == null || __instance.m_terrainOps == null)
		{
			return;
		}
		int num = 0;
		foreach (TerrainOp item in Ours())
		{
			if (item != null && !__instance.m_terrainOps.Contains(item))
			{
				__instance.m_terrainOps.Add(item);
				num++;
			}
		}
		if (num > 0)
		{
			AllInOnePlugin.Log.LogInfo($"[MyDirtyHoe] registered {num} terrain op(s) with ObjectDB " + $"(total {__instance.m_terrainOps.Count})");
		}
	}
}
