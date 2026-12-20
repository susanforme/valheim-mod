using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

// Vanilla charges the player before RPC_AddOre. Transfer simulation first,
// then run the interaction and its local RPC together on the Unity thread.
[HarmonyPatch(typeof(Smelter))]
internal static class ManualOre
{
	private sealed class Request(Smelter station, ZDO record, Player player, ItemDrop.ItemData item, bool fill)
	{
		internal readonly Smelter Station = station;
		internal readonly ZDO Record = record;
		internal readonly ZDOID Id = record.m_uid;
		internal readonly int OwnerRevision = record.OwnerRevision;
		internal readonly int Revision = StationState.Revision(record);
		internal readonly Player Player = player;
		internal readonly ItemDrop.ItemData Item = item;
		internal readonly bool Fill = fill;
		internal readonly float Deadline = Time.unscaledTime + 3f;
	}

	private static readonly PeerChannel<float> Peers = new(NetworkProtocol.ManualOre, Receive);
	private static Request pending;

	internal static void Reset()
	{
		pending = null;
		Peers.Clear();
	}

	internal static bool RequestControl(Smelter station, Player player, ItemDrop.ItemData item, bool fill)
	{
		if (pending != null) return pending.Station == station && pending.Item == item && pending.Fill == fill;
		if (!PeerSession.Current) return false;
		var record = station.m_nview.GetZDO();
		var request = new Request(station, record, player, item, fill);
		if (ZNet.instance.IsServer())
		{
			if (!Authorize(ZNet.GetUID(), record, request.Revision)) return false;
		}
		else
		{
			var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
			if (rpc == null || !Peers.ContainsKey(rpc) || !rpc.IsConnected()) return false;
			rpc.Invoke(NetworkProtocol.ManualOre, Packet(record));
		}
		pending = request;
		return true;
	}

	// A client requests control of a station, never an item or a quantity.
	// Only the server can identify the requester and assign an unowned ZDO.
	private static ZPackage Packet(ZDO record)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(record.m_uid);
		packet.Write((int)record.OwnerRevision);
		packet.Write(StationState.Revision(record));
		return packet;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		bool server = ZNet.instance.IsServer();
		if (!ZNetScene.instance || ZDOMan.instance == null || packet?.Size() != (server ? 24 : 32) ||
			!NetworkProtocol.TryReadHeader(packet) || !LineNetwork.TryReadNode(packet, out var id)) return;
		var record = ZDOMan.instance.GetZDO(id);
		if (record == null || !record.IsValid() || packet.ReadInt() != record.OwnerRevision) return;
		int revision = packet.ReadInt();
		if (server)
		{
			var peer = PeerSession.GetClient(rpc);
			if (peer == null || Time.unscaledTime < Peers[rpc]) return;
			Peers[rpc] = Time.unscaledTime + .1f;
			Authorize(peer.m_uid, record, revision);
		}
		else if (ZNet.instance.GetServerPeer()?.m_rpc == rpc && record.IsOwner() &&
			StationState.Revision(record) == revision)
		{
			Transfer(record, packet.ReadLong());
		}
	}

	private static bool Authorize(long sender, ZDO record, int revision)
	{
		if (!ZNetScene.instance || LineDispatch.Reserved(record) ||
			!StationState.CanRequest(sender, record, revision)) return false;
		var prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!prefab || !prefab.TryGetComponent<Smelter>(out _)) return false;
		if (!record.HasOwner() || record.IsOwner())
		{
			Transfer(record, sender);
			return true;
		}
		var rpc = PeerSession.GetClient(record.GetOwner())?.m_rpc;
		if (rpc == null || !Peers.ContainsKey(rpc)) return false;
		var permit = Packet(record);
		permit.Write(sender);
		rpc.Invoke(NetworkProtocol.ManualOre, permit);
		return true;
	}

	private static void Transfer(ZDO record, long sender)
	{
		record.SetOwner(sender);
		ZDOMan.instance.ForceSendZDO(record.m_uid);
	}

	internal static void Tick()
	{
		Peers.Activate();
		if (Settings.Dedicated || pending is not { } request) return;
		var player = request.Player;
		var station = request.Station;
		if (!player || player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting())
		{
			pending = null;
			return;
		}
		var view = station ? station.m_nview : null;
		var record = request.Record;
		if (view && view.IsValid() && ReferenceEquals(record, view.GetZDO()) && record.m_uid == request.Id &&
			Time.unscaledTime < request.Deadline && StationState.Revision(record) == request.Revision)
		{
			if (!view.IsOwner() && record.OwnerRevision == request.OwnerRevision) return;
			if (view.IsOwner() && record.OwnerRevision == unchecked((ushort)(request.OwnerRevision + 1)) &&
				request.Fill == CraftFromContainers.FillOre)
			{
				pending = null;
				// Re-enter the ordinary prefix to verify access, inventory and live capacity.
				station.OnAddOre(station.m_addOreSwitch, player, request.Item);
				return;
			}
		}
		pending = null;
		player.Message(MessageHud.MessageType.Center, Loc.T("production.recipe.retry"));
	}

	[HarmonyPrefix, HarmonyPatch("RPC_AddOre")]
	internal static bool AllInOne_ValidateOre(Smelter __instance, long sender)
	{
		var view = __instance.m_nview;
		// Both automation and manual input now dispatch locally. Vanilla checks
		// conversions, but does not recheck capacity on receipt.
		return Settings.Ready && view && view.IsValid() && view.IsOwner() && sender == view.GetZDO().GetOwner() &&
			__instance.GetQueueSize() < __instance.m_maxOre;
	}
}
