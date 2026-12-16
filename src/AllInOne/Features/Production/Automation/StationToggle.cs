using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch]
internal static class StationToggle
{
	private static readonly PeerChannel<(int Sequence, float Next)> Peers = new(
		NetworkProtocol.StationRequest, Receive, NetworkProtocol.StationApply, Apply,
		clientExtra: NetworkProtocol.StationDenied, onClientExtra: Denied);
	private static int sequence, waiting, expected;
	private static ZDOID target;
	private static float deadline;

	internal static void Reset()
	{
		Peers.Clear();
		sequence = waiting = 0;
		target = ZDOID.None;
	}

	internal static void Tick()
	{
		if (!PeerSession.Current || !Settings.Ready) return;
		Peers.Activate();
		if (Settings.Dedicated || !ZNetScene.instance || ZDOMan.instance == null) return;

		// The replicated record is the confirmation, including on a listen server.
		if (waiting != 0)
		{
			var record = ZDOMan.instance.GetZDO(target);
			if (record != null && record.IsValid() && StationState.Revision(record) != expected)
			{
				waiting = 0;
				Notify(StationState.Paused(record) ? Loc.T("production.toggle.off") : Loc.T("production.toggle.on"));
			}
			else if (Time.unscaledTime >= deadline)
			{
				waiting = 0;
				Notify(Loc.T("production.toggle.timeout"));
			}
			else return;
		}

		var key = AllInOnePlugin.StationToggleKey.Value;
		if (key.MainKey == KeyCode.None || !key.IsDown() || !Hover(out var station)) return;
		target = station.m_uid;
		expected = StationState.Revision(station);
		waiting = ++sequence;
		deadline = Time.unscaledTime + 5f;
		var net = ZNet.instance;
		if (net.IsServer())
		{
			if (!Authorize(ZNet.GetUID(), station, expected)) Reject();
			return;
		}

		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Peers.ContainsKey(rpc)) { Reject(); return; }
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(waiting);
		packet.Write(target);
		packet.Write(expected);
		rpc.Invoke(NetworkProtocol.StationRequest, packet);
	}

	private static bool Hover(out ZDO record)
	{
		record = null;
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.IsTeleporting() || !player.TakeInput() ||
			GameplayWindows.AnyOpen || ConfigActions.ManagerOpen || Hud.IsPieceSelectionVisible() ||
			InventoryGui.IsVisible() || TextInput.IsVisible() || Console.IsVisible() || Minimap.IsOpen() ||
			Menu.IsVisible() || Chat.instance && Chat.instance.IsChatDialogWindowVisible()) return false;
		var hover = player.GetHoverObject();
		var piece = hover ? hover.GetComponentInParent<Piece>() : null;
		if (!piece || !piece.TryGetComponent(out ZNetView view) || !view.IsValid() ||
			!Supported(piece) || !WorldAccess.Within(player.transform.position, piece.transform.position, StationState.Reach)) return false;
		record = view.GetZDO();
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
	private static void Hint(Hud __instance)
	{
		if (!PeerSession.Current || !Settings.Ready || !__instance.m_hoverName ||
			string.IsNullOrEmpty(__instance.m_hoverName.text)) return;
		var key = AllInOnePlugin.StationToggleKey.Value;
		if (key.MainKey == KeyCode.None || !Hover(out var station)) return;
		string hint = StationState.Paused(station) ? Loc.T("production.toggle.resume", key) : Loc.T("production.toggle.pause", key);
		// Hud strips the surrounding markup from gamepad sprites.
		string use = Localization.instance.Localize(ZInput.IsGamepadActive() ? "$KEY_Use" : "[<color=yellow><b>$KEY_Use</b></color>]");
		__instance.m_hoverName.text = AfterUse(__instance.m_hoverName.text, use, hint);
	}

	internal static string AfterUse(string text, string use, string hint)
	{
		int index = string.IsNullOrEmpty(use) ? -1 : text.IndexOf(use, System.StringComparison.Ordinal);
		int end = index < 0 ? -1 : text.IndexOf('\n', index);
		return end < 0 ? text + "\n" + hint : text.Insert(end, "\n" + hint);
	}

	private static bool Supported(Piece piece)
	{
		if (!piece || piece.GetComponentInParent<PlanBuild.Plans.PlanPiece>()) return false;
		var station = PreviewRules.Station(piece);
		return station && PreviewRules.Radius(station, out _) > 0;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var peer = PeerSession.GetClient(rpc);
		if (peer == null || !Read(packet, out int token, out var station, out int revision)) return;
		var state = Peers[rpc];
		if (token <= state.Sequence) return;
		float now = Time.unscaledTime;
		Peers[rpc] = (token, now < state.Next ? state.Next : now + .15f);
		if (now >= state.Next && Authorize(peer.m_uid, station, revision)) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(token);
		rpc.Invoke(NetworkProtocol.StationDenied, reply);
	}

	private static bool Authorize(long sender, ZDO station, int revision)
	{
		if (!ZNetScene.instance || !StationState.CanRequest(sender, station, revision)) return false;
		var prefab = ZNetScene.instance.GetPrefab(station.GetPrefab());
		if (!prefab || !Supported(prefab.GetComponent<Piece>())) return false;
		int ownerRevision = station.OwnerRevision;
		if (station.IsOwner()) return Commit(station, ownerRevision, revision);
		var rpc = ZNet.instance.GetPeer(station.GetOwner())?.m_rpc;
		if (PeerSession.GetClient(rpc) == null || !Peers.ContainsKey(rpc)) return false;
		var permit = NetworkProtocol.CreatePacket();
		permit.Write(ownerRevision);
		permit.Write(station.m_uid);
		permit.Write(revision);
		rpc.Invoke(NetworkProtocol.StationApply, permit);
		return true;
	}

	private static void Apply(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			!Read(packet, out int ownerRevision, out var station, out int revision)) return;
		Commit(station, ownerRevision, revision);
	}

	private static bool Commit(ZDO station, int ownerRevision, int revision)
	{
		if (station == null || !station.IsValid() || !ZNetScene.instance) return false;
		var instance = ZNetScene.instance.FindInstance(station.m_uid);
		if (!instance || !Supported(instance.GetComponent<Piece>()) ||
			!StationState.Change(station, ownerRevision, revision)) return false;
		ZDOMan.instance.ForceSendZDO(station.m_uid);
		return true;
	}

	private static bool Read(ZPackage packet, out int token, out ZDO station, out int revision)
	{
		token = revision = 0;
		station = null;
		// Header, token, ZDOID (Int64 + UInt32), station revision.
		if (ZDOMan.instance == null || packet?.Size() != 24 || !NetworkProtocol.TryReadHeader(packet)) return false;
		token = packet.ReadInt();
		station = ZDOMan.instance.GetZDO(packet.ReadZDOID());
		revision = packet.ReadInt();
		return true;
	}

	private static void Denied(ZRpc rpc, ZPackage packet)
	{
		if (waiting != 0 && packet?.Size() == 8 && NetworkProtocol.TryReadHeader(packet) && packet.ReadInt() == waiting)
			Reject();
	}

	private static void Reject()
	{
		waiting = 0;
		Notify(Loc.T("production.toggle.denied"));
	}

	private static void Notify(string message)
	{
		if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
	}
}
