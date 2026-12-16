using System.Collections;
using ImmersiveTrader.Quests.Wyrm;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestAreaNet
{
	private static CustomRPC rpc;

	internal static void Init()
	{
		rpc = NetworkManager.Instance.AddRPC("IT_QuestArea", OnServer, OnClient);
	}

	internal static void Report(string what, Vector3 at)
	{
		if (ZNet.instance == null)
		{
			return;
		}
		if (ZNet.instance.IsServer())
		{
			Relay(what, at);
			return;
		}
		ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
		if (serverPeer != null && rpc != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(what);
			zPackage.Write(at);
			rpc.SendPackage(serverPeer.m_uid, zPackage);
		}
	}

	private static void Relay(string what, Vector3 at)
	{
		if (what == "nestsback")
		{
			QuestNests.Restore();
			return;
		}
		if (what == "nest")
		{
			QuestNests.Record(at);
		}
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer && QuestObjectives.Flat(localPlayer.transform.position, at) <= 100f)
		{
			Apply(what, at);
		}
		if (ZDOMan.instance == null || rpc == null)
		{
			return;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && !peer.m_characterID.IsNone())
			{
				ZDO zDO = ZDOMan.instance.GetZDO(peer.m_characterID);
				if (zDO != null && !(QuestObjectives.Flat(zDO.GetPosition(), at) > 100f))
				{
					ZPackage zPackage = new ZPackage();
					zPackage.Write(what);
					zPackage.Write(at);
					rpc.SendPackage(peer.m_uid, zPackage);
				}
			}
		}
	}

	private static IEnumerator OnServer(long sender, ZPackage pkg)
	{
		if (!(ZNet.instance == null) && ZNet.instance.IsServer() && ZNet.instance.GetPeer(sender) != null)
		{
			string what = pkg.ReadString();
			Vector3 at = pkg.ReadVector3();
			Relay(what, at);
		}
		yield break;
	}

	private static IEnumerator OnClient(long sender, ZPackage pkg)
	{
		string what = pkg.ReadString();
		Vector3 at = pkg.ReadVector3();
		Apply(what, at);
		yield break;
	}

	private static void Apply(string what, Vector3 at)
	{
		if (!Player.m_localPlayer || WorldGenerator.instance == null)
		{
			return;
		}
		if (what == "bird")
		{
			QuestBirdCount.Count(at);
		}
		else if (what == "nest")
		{
			QuestNestCount.Count();
		}
		else if (what.StartsWith("kill:"))
		{
			QuestKillCount.Count(what.Substring(5), at);
		}
		else if (what.StartsWith("qdead:"))
		{
			string text = what.Substring(6);
			int num = text.IndexOf('|');
			string zdo = ((num < 0) ? text : text.Substring(0, num));
			QuestProgress.MarkKilled(zdo);
			if (num >= 0)
			{
				QuestProgress.MarkStolen(zdo);
			}
		}
		else if (what.StartsWith("seadied:"))
		{
			SeaEncounterRunner.Died(what.Substring(8));
		}
		else if (what.StartsWith("tally:"))
		{
			string text2 = what.Substring(6);
			int num2 = text2.IndexOf('|');
			QuestTally.Kill((num2 < 0) ? text2 : text2.Substring(0, num2), (num2 < 0) ? "None" : text2.Substring(num2 + 1), at);
		}
	}
}
