using System.Collections.Generic;
using Common;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.Adventure;

internal static class AdventureSpawnSaveMarker
{
	[HarmonyPatch(typeof(ZDO), "Deserialize")]
	private static class ZDO_Deserialize_Patch
	{
		[UsedImplicitly]
		private static void Postfix(ZDO __instance)
		{
			if ((__instance.GetPrefab() == AdventureSpawnController.PrefabHash || (Pending.Count != 0 && Pending.Remove(__instance.m_uid))) && !(ZNet.instance == null) && ZNet.instance.IsServer() && ZDOMan.instance != null)
			{
				ZDOMan.instance.SetDirtySector(__instance);
			}
		}
	}

	private const string PlacedRpc = "el.AdventureSpawnPlaced";

	private const float PendingSeconds = 60f;

	private static readonly Dictionary<ZDOID, float> Pending = new Dictionary<ZDOID, float>();

	private static readonly List<ZDOID> ExpiredScratch = new List<ZDOID>();

	internal static void RegisterRPC(ZRoutedRpc routedRpc)
	{
		if (Common.Utils.IsServer())
		{
			routedRpc.Register<ZPackage>("el.AdventureSpawnPlaced", RPC_Placed);
		}
	}

	internal static void MarkPlaced(IReadOnlyList<ZDO> placed)
	{
		if (placed.Count == 0 || ZNet.instance == null || ZDOMan.instance == null)
		{
			return;
		}
		if (ZNet.instance.IsServer())
		{
			foreach (ZDO item in placed)
			{
				ZDOMan.instance.SetDirtySector(item);
			}
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(placed.Count);
		foreach (ZDO item2 in placed)
		{
			zPackage.Write(item2.m_uid);
		}
		ZRoutedRpc.instance.InvokeRoutedRPC("el.AdventureSpawnPlaced", zPackage);
	}

	private static void RPC_Placed(long sender, ZPackage pkg)
	{
		if (ZDOMan.instance == null)
		{
			return;
		}
		PruneExpired();
		int num = pkg.ReadInt();
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			ZDOID zDOID = pkg.ReadZDOID();
			ZDO zDO = ZDOMan.instance.GetZDO(zDOID);
			if (zDO != null)
			{
				ZDOMan.instance.SetDirtySector(zDO);
				continue;
			}
			Pending[zDOID] = Time.time;
			num2++;
		}
		EpicLoot.Log($"Marked {num - num2} placed adventure object(s) for the next world save; " + $"{num2} will be marked when they arrive.");
	}

	private static void PruneExpired()
	{
		if (Pending.Count == 0)
		{
			return;
		}
		ExpiredScratch.Clear();
		foreach (KeyValuePair<ZDOID, float> item in Pending)
		{
			if (Time.time - item.Value > 60f)
			{
				ExpiredScratch.Add(item.Key);
			}
		}
		foreach (ZDOID item2 in ExpiredScratch)
		{
			Pending.Remove(item2);
		}
		ExpiredScratch.Clear();
	}
}
