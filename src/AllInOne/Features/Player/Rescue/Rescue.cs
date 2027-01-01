using System;
using UnityEngine;
using static AllInOne.NetworkProtocol;
using static AllInOne.RescueSettings;

namespace AllInOne;

internal static partial class TeamRevival
{
	private static readonly PeerChannel<Connection> Channel = new(RescueIntent, ReceiveRequest, RescueState, ReceiveState);
	private static long Now => DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;

	internal static void Tick()
	{
		if (!Settings.Dedicated) RescueMotion.Restore();
		if (!PeerSession.Current || !Settings.Ready || !ZNetScene.instance || ZDOMan.instance == null)
		{
			if (!Settings.Dedicated) StopRescueLoop();
			return;
		}
		Channel.Activate();
		if (ZNet.instance.IsServer()) ServerTick();
		if (!Settings.Dedicated) ClientTick();
	}

	internal static void Reset()
	{
		Channel.Clear();
		ResetServer();
		ResetClient();
	}

	private static void Send(RescueAction action, long target = 0, long serial = 0)
	{
		if (!PeerSession.Current || !Settings.Ready || !Player.m_localPlayer) return;
		var character = Player.m_localPlayer.GetZDOID();
		var net = ZNet.instance;
		if (net.IsServer())
		{
			Request(null, character, action, target, serial);
			return;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !Channel.ContainsKey(rpc)) return;
		var packet = CreatePacket();
		packet.Write(character);
		packet.Write((byte)action);
		packet.Write(target);
		packet.Write(serial);
		rpc.Invoke(RescueIntent, packet);
	}

	private static void ReceiveRequest(ZRpc rpc, ZPackage packet)
	{
		var peer = PeerSession.GetClient(rpc);
		if (peer == null || packet == null || packet.Size() != 33 || !TryReadHeader(packet)) return;
		var character = peer.m_characterID;
		if (packet.ReadLong() != character.UserID || packet.ReadUInt() != character.ID) return;
		var action = (RescueAction)packet.ReadByte();
		if (action is RescueAction.Sync or RescueAction.Fall)
		{
			var connection = Channel[rpc];
			if (Now < connection.NextQuery) return;
			connection.NextQuery = Now + 200;
		}
		Request(peer, character, action, packet.ReadLong(), packet.ReadLong());
	}

	private static readonly int Obstacles = LayerMask.GetMask("terrain", "piece", "static_solid", "Default");
	private static bool Reachable(Vector3 from, Vector3 to) =>
		WorldAccess.Within(from, to, RescueRange.Value) &&
		!Physics.Linecast(from + Vector3.up, to + Vector3.up, Obstacles, QueryTriggerInteraction.Ignore);
}
