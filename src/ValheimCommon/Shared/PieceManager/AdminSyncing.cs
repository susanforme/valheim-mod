using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ValheimCommon.PieceManager;

public class AdminSyncing
{
	private static bool isServer;
	internal static bool registeredOnClient;
	[HarmonyPriority(700)]
	internal static void AdminStatusSync(ZNet __instance)
	{
		isServer = __instance.IsServer();
		if ((object)BuildPiece._plugin != null)
		{
			if (isServer)
			{
				ZRoutedRpc.instance.Register<ZPackage>(BuildPiece._plugin.Info.Metadata.Name + " PMAdminStatusSync", RPC_AdminPieceAddRemove);
			}
			else if (!registeredOnClient)
			{
				ZRoutedRpc.instance.Register<ZPackage>(BuildPiece._plugin.Info.Metadata.Name + " PMAdminStatusSync", RPC_AdminPieceAddRemove);
				registeredOnClient = true;
			}
		}
		if (isServer)
		{
			ZNet.instance.StartCoroutine(WatchAdminListChanges());
		}

		static void SendAdmin(List<ZNetPeer> peers, bool isAdmin)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(isAdmin);
			ZNet.instance.StartCoroutine(sendZPackage(peers, zPackage));
		}

		static IEnumerator WatchAdminListChanges()
		{
			List<string> currentList = new List<string>(ZNet.instance.m_adminList.GetList());
			while (true)
			{
				yield return new WaitForSeconds(30f);
				if (!ZNet.instance.m_adminList.GetList().SequenceEqual(currentList))
				{
					currentList = new List<string>(ZNet.instance.m_adminList.GetList());
					List<ZNetPeer> list = (from p in ZNet.instance.GetPeers()
						where ZNet.instance.ListContainsId(ZNet.instance.m_adminList, p.m_rpc.GetSocket().GetHostName())
						select p).ToList();
					SendAdmin(ZNet.instance.GetPeers().Except(list).ToList(), isAdmin: false);
					SendAdmin(list, isAdmin: true);
				}
			}
		}
	}

	private static IEnumerator sendZPackage(List<ZNetPeer> peers, ZPackage package)
	{
		if (!ZNet.instance)
		{
			yield break;
		}
		byte[] array = package.GetArray();
		if (array != null && array.LongLength > 10000)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(4);
			MemoryStream memoryStream = new MemoryStream();
			using (DeflateStream deflateStream = new DeflateStream(memoryStream, System.IO.Compression.CompressionLevel.Optimal))
			{
				deflateStream.Write(array, 0, array.Length);
			}
			zPackage.Write(memoryStream.ToArray());
			package = zPackage;
		}
		List<IEnumerator<bool>> writers = (from p in peers
			where p.IsReady()
			select TellPeerAdminStatus(p, package)).ToList();
		writers.RemoveAll((IEnumerator<bool> writer) => !writer.MoveNext());
		while (writers.Count > 0)
		{
			yield return null;
			writers.RemoveAll((IEnumerator<bool> writer) => !writer.MoveNext());
		}
	}

	private static IEnumerator<bool> TellPeerAdminStatus(ZNetPeer peer, ZPackage package)
	{
		ZRoutedRpc rpc = ZRoutedRpc.instance;
		if (rpc != null)
		{
			SendPackage(package);
		}
		void SendPackage(ZPackage pkg)
		{
			string text = BuildPiece._plugin?.Info.Metadata.Name + " PMAdminStatusSync";
			if (isServer)
			{
				peer.m_rpc.Invoke(text, pkg);
			}
			else
			{
				rpc.InvokeRoutedRPC(peer.m_server ? 0 : peer.m_uid, text, pkg);
			}
		}
		yield break;
	}

	internal static void RPC_AdminPieceAddRemove(long sender, ZPackage package)
	{
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		bool flag = false;
		try
		{
			flag = package.ReadBool();
		}
		catch
		{
		}
		if (isServer)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(0L, BuildPiece._plugin?.Info.Metadata.Name + " PMAdminStatusSync", new ZPackage());
			if (ZNet.instance.ListContainsId(ZNet.instance.m_adminList, peer.m_rpc.GetSocket().GetHostName()))
			{
				ZPackage zPackage = new ZPackage();
				zPackage.Write(data: true);
				peer.m_rpc.Invoke(BuildPiece._plugin?.Info.Metadata.Name + " PMAdminStatusSync", zPackage);
			}
			return;
		}
		foreach (BuildPiece registeredPiece in BuildPiece.registeredPieces)
		{
			if (!registeredPiece.SpecialProperties.AdminOnly)
			{
				continue;
			}
			Piece component = registeredPiece.Prefab.GetComponent<Piece>();
			string name = component.m_name;
			Localization.instance.Localize(name).Trim();
			if (!ObjectDB.instance || ObjectDB.instance.GetItemPrefab("YmirRemains") == null)
			{
				continue;
			}
			Piece[] array = Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
			foreach (Piece piece in array)
			{
				if (flag)
				{
					if (piece.m_name == name)
					{
						piece.m_enabled = true;
					}
				}
				else if (piece.m_name == name)
				{
					piece.m_enabled = false;
				}
			}
			List<GameObject> pieces = ObjectDB.instance.GetItemPrefab("Hammer").GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces.m_pieces;
			if (flag)
			{
				if (!pieces.Contains(ZNetScene.instance.GetPrefab(component.name)))
				{
					pieces.Add(ZNetScene.instance.GetPrefab(component.name));
				}
			}
			else if (pieces.Contains(ZNetScene.instance.GetPrefab(component.name)))
			{
				pieces.Remove(ZNetScene.instance.GetPrefab(component.name));
			}
		}
	}
}
