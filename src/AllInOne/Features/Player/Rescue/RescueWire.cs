using System.Collections.Generic;
using static AllInOne.NetworkProtocol;

namespace AllInOne;

internal static partial class TeamRevival
{
	private static void Publish(Actor target, RescuePhase phase, long serial, int remaining = 0,
		int progress = 0, bool broadcast = false)
	{
		if (broadcast && Down.TryGetValue(target.Id, out var fall) && phase == RescuePhase.Down)
			foreach (var hold in fall.Timer.Helpers) Participants.Add(hold.Player);
		try
		{
			ZPackage packet = null;
			Deliver(target, target, phase, serial, remaining, progress, ref packet);
			if (!broadcast) return;
			foreach (var viewer in Online.Values)
			{
				if (viewer.Id == target.Id || !VisibleTo(target, viewer)) continue;
				Deliver(viewer, target, phase, serial, remaining, progress, ref packet);
			}
		}
		finally { Participants.Clear(); }
	}

	// Reused on the main thread. Apply copies these IDs before returning.
	private static readonly List<long> Participants = new();

	private static void Deliver(Actor viewer, Actor target, RescuePhase phase, long serial, int remaining,
		int progress, ref ZPackage packet)
	{
		if (viewer.Peer == null)
		{
			if (!Settings.Dedicated)
				Apply(target.Character, target.Id, phase, serial, remaining, target.Position, progress, Participants);
			return;
		}
		var peer = viewer.Peer;
		if (peer.m_characterID != viewer.Character || PeerSession.GetClient(peer.m_rpc) != peer ||
			!Channel.ContainsKey(peer.m_rpc)) return;
		if (packet == null)
		{
			packet = CreatePacket();
			packet.Write(target.Character);
			packet.Write(target.Id);
			packet.Write((byte)phase);
			packet.Write(serial);
			packet.Write(remaining);
			packet.Write(target.Position);
			packet.Write(progress);
			packet.Write(Participants.Count);
			foreach (long helper in Participants) packet.Write(helper);
		}
		packet.SetPos(0);
		peer.m_rpc.Invoke(RescueState, packet);
	}

	private static void ReceiveState(ZRpc rpc, ZPackage packet)
	{
		const int fixedSize = 57;
		if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			packet == null || packet.Size() < fixedSize || !TryReadHeader(packet)) return;
		var character = packet.ReadZDOID();
		long id = packet.ReadLong();
		var phase = (RescuePhase)packet.ReadByte();
		long serial = packet.ReadLong();
		int remaining = packet.ReadInt();
		var position = packet.ReadVector3();
		int progress = packet.ReadInt(), count = packet.ReadInt();
		if (count is < 0 or > 256 || packet.Size() != fixedSize + sizeof(long) * count ||
			progress is < 0 or > 100 || !Networking.WorldUpdates.Valid(position)) return;
		try
		{
			for (int i = 0; i < count; i++) Participants.Add(packet.ReadLong());
			Apply(character, id, phase, serial, remaining, position, progress, Participants);
		}
		finally { Participants.Clear(); }
	}
}
