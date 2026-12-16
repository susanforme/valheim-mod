using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class CampVegetationClearing : MonoBehaviour
{
	public string TraderId = string.Empty;

	public float Radius = 14f;

	private static readonly List<CampVegetationClearing> Active = new List<CampVegetationClearing>();

	private static readonly List<ZDO> Found = new List<ZDO>();

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(3f);
		int pass = 0;
		while (true)
		{
			if (ZDOMan.instance != null)
			{
				Sweep();
			}
			yield return new WaitForSeconds((pass < 20) ? 3f : 8f);
			pass++;
		}
	}

	internal static string SweepLoaded()
	{
		if (!MultiplayerNetwork.IsServerAuthority)
		{
			return "Vegetation is cleared by the server only.";
		}
		int num = 0;
		int num2 = 0;
		CampVegetationClearing[] array = Active.ToArray();
		foreach (CampVegetationClearing campVegetationClearing in array)
		{
			if (campVegetationClearing != null)
			{
				num += campVegetationClearing.Sweep();
				num2++;
			}
		}
		if (num2 != 0)
		{
			return $"ImmersiveTrader: {num} tree/bush/rock/plant object(s) cleared around {num2} loaded camp(s).";
		}
		return "ImmersiveTrader: no camp is loaded here - walk to a camp (it goto <traderId>) and run it again.";
	}

	private int Sweep()
	{
		ZDOMan instance = ZDOMan.instance;
		ZNetScene instance2 = ZNetScene.instance;
		if (instance == null || instance2 == null || ZoneSystem.instance == null)
		{
			return 0;
		}
		Vector3 position = transform.position;
		Found.Clear();
		instance.FindSectorObjects(ZoneSystem.GetZone(position), new SimulationDistance(1, 0, classic: true), Found);
		float num = (Radius + 3f) * (Radius + 3f);
		int num2 = 0;
		foreach (ZDO item in Found)
		{
			Vector3 position2 = item.GetPosition();
			float num3 = position2.x - position.x;
			float num4 = position2.z - position.z;
			if (!(num3 * num3 + num4 * num4 > num) && IsNaturalVegetation(instance2, item.GetPrefab()) && !NativeObjects.PlayerPlaced(item))
			{
				item.SetOwner(ZDOMan.GetSessionID());
				ZNetView zNetView = instance2.FindInstance(item);
				if (zNetView != null)
				{
					instance2.Destroy(zNetView.gameObject);
				}
				else
				{
					instance.DestroyZDO(item);
				}
				num2++;
			}
		}
		num2 += RemoveOrphanGuck(instance, instance2, position);
		Found.Clear();
		if (num2 > 0)
		{
			Plugin.Log.LogDebug($"Camp {TraderId}: {num2} tree/bush/rock/plant object(s) cleared within {Radius:0} m.");
		}
		return num2;
	}

	private int RemoveOrphanGuck(ZDOMan zdos, ZNetScene scene, Vector3 centre)
	{
		List<Vector3> list = new List<Vector3>();
		List<ZDO> list2 = new List<ZDO>();
		float num = (Radius + 20f) * (Radius + 20f);
		foreach (ZDO item in Found)
		{
			if (!item.IsValid())
			{
				continue;
			}
			Vector3 position = item.GetPosition();
			float num2 = position.x - centre.x;
			float num3 = position.z - centre.z;
			if (num2 * num2 + num3 * num3 > num)
			{
				continue;
			}
			int prefab = item.GetPrefab();
			GameObject prefab2 = scene.GetPrefab(prefab);
			if (!(prefab2 == null))
			{
				if (prefab2.name.StartsWith("GuckSack", StringComparison.OrdinalIgnoreCase))
				{
					list2.Add(item);
				}
				else if (prefab2.GetComponent<TreeBase>() != null)
				{
					list.Add(position);
				}
			}
		}
		int num4 = 0;
		foreach (ZDO item2 in list2)
		{
			Vector3 position2 = item2.GetPosition();
			bool flag = false;
			foreach (Vector3 item3 in list)
			{
				float num5 = item3.x - position2.x;
				float num6 = item3.z - position2.z;
				if (num5 * num5 + num6 * num6 < 36f)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				item2.SetOwner(ZDOMan.GetSessionID());
				ZNetView zNetView = scene.FindInstance(item2);
				if (zNetView != null)
				{
					scene.Destroy(zNetView.gameObject);
				}
				else
				{
					zdos.DestroyZDO(item2);
				}
				num4++;
			}
		}
		return num4;
	}

	private static bool IsNaturalVegetation(ZNetScene scene, int prefabHash)
	{
		return NativeObjects.IsNaturalPrefab(scene, prefabHash, loosePickables: true);
	}
}
