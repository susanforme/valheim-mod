global using ZDOID = System.Int32;
using System;
using System.Collections.Generic;
using AllInOne.Logistics;

namespace AllInOne;

internal sealed class ZRpc
{
	internal int Forget, Confirmed;
}

internal sealed record ZNetPeer(ZRpc m_rpc);

internal partial class ZNet
{
	internal static long GetUID() => 1;
	internal readonly Dictionary<long, ZNetPeer> Peers = new();
	internal ZNetPeer GetPeer(long id) => Peers.GetValueOrDefault(id);
}

internal sealed class ZDOMan
{
	internal static readonly ZDOMan instance = new();
	internal ZDO Chest;
	internal ZDO GetZDO(int id) => Chest?.m_uid == id ? Chest : null;
}

internal static class SaveKeys
{
	internal const string ChestReceipts = "receipts", LogisticsLease = "lease";
}
internal partial class ZDO
{
	internal bool Persistent = true;
	internal int OwnerRevision;
	internal long Stamp;
	internal long GetLong(string key) => key == SaveKeys.LogisticsLease ? Stamp : throw new Exception(key);
	internal string Receipts;
	internal string GetString(string key) => key == SaveKeys.ChestReceipts ? Receipts : throw new Exception(key);
	internal bool IsOwner() => Owned && Sender == ZNet.GetUID();
	internal void SetOwner(long id) { Owned = true; Sender = id; }
}
