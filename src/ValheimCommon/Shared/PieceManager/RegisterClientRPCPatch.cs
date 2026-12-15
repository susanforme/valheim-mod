using HarmonyLib;

namespace ValheimCommon.PieceManager;

[HarmonyPatch(typeof(ZNet), "OnNewConnection")]
internal class RegisterClientRPCPatch
{
	private static void Postfix(ZNet __instance, ZNetPeer peer)
	{
		if (!__instance.IsServer())
		{
			peer.m_rpc.Register<ZPackage>(BuildPiece._plugin?.Info.Metadata.Name + " PMAdminStatusSync", RPC_InitialAdminSync);
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(__instance.ListContainsId(__instance.m_adminList, peer.m_rpc.GetSocket().GetHostName()));
		peer.m_rpc.Invoke(BuildPiece._plugin?.Info.Metadata.Name + " PMAdminStatusSync", zPackage);
	}

	private static void RPC_InitialAdminSync(ZRpc rpc, ZPackage package)
	{
		AdminSyncing.RPC_AdminPieceAddRemove(0L, package);
	}
}
