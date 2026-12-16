using System;
using System.Collections;
using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestBossNet
{
	private const float Radius = 100f;

	private static CustomRPC rpc;

	internal static void Init()
	{
		rpc = NetworkManager.Instance.AddRPC("IT_BossDeath", OnServer, OnClient);
	}

	internal static void Report(string prefab, Vector3 at, string damagers)
	{
		if (ZNet.instance == null)
		{
			return;
		}
		if (ZNet.instance.IsServer())
		{
			Handle(prefab, at, damagers);
			return;
		}
		ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
		if (serverPeer != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(prefab);
			zPackage.Write(at);
			zPackage.Write(damagers ?? "");
			rpc.SendPackage(serverPeer.m_uid, zPackage);
		}
	}

	private static void Handle(string prefab, Vector3 at, string damagers)
	{
		HashSet<string> hashSet = new HashSet<string>((damagers ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && Vector3.Distance(localPlayer.transform.position, at) <= 100f && hashSet.Contains(localPlayer.GetPlayerID().ToString()))
		{
			QuestSites.CreditBoss(prefab);
		}
		if (ZDOMan.instance == null)
		{
			return;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && !peer.m_characterID.IsNone())
			{
				ZDO zDO = ZDOMan.instance.GetZDO(peer.m_characterID);
				if (zDO != null && !(Vector3.Distance(zDO.GetPosition(), at) > 100f) && hashSet.Contains(zDO.GetLong("playerID", 0L).ToString()))
				{
					ZPackage zPackage = new ZPackage();
					zPackage.Write(prefab);
					rpc.SendPackage(peer.m_uid, zPackage);
				}
			}
		}
	}

	private static IEnumerator OnServer(long sender, ZPackage pkg)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer() && ZNet.instance.GetPeer(sender) != null)
		{
			string prefab = pkg.ReadString();
			Vector3 at = pkg.ReadVector3();
			string damagers = pkg.ReadString();
			Handle(prefab, at, damagers);
		}
		yield break;
	}

	private static IEnumerator OnClient(long sender, ZPackage pkg)
	{
		QuestSites.CreditBoss(pkg.ReadString());
		yield break;
	}
}
