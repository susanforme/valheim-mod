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
	private static bool cycle;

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
				Notify(cycle ? Loc.T("production.recipe.selected", Label(record)) : StationState.Paused(record) ? Loc.T("production.toggle.off") : Loc.T("production.toggle.on"));
			}
			else if (Time.unscaledTime >= deadline)
			{
				waiting = 0;
				Notify(Loc.T("production.toggle.timeout"));
			}
			else return;
		}

		var key = AllInOnePlugin.StationToggleKey.Value;
		var recipe = AllInOnePlugin.StationRecipeKey.Value;
		cycle = recipe.MainKey != KeyCode.None && recipe.IsDown();
		if (!cycle && (key.MainKey == KeyCode.None || !key.IsDown()) || !Hover(out var station)) return;
		if (cycle && !Selectable(ZNetScene.instance.FindInstance(station.m_uid))) return;
		target = station.m_uid;
		expected = StationState.Revision(station);
		waiting = ++sequence;
		deadline = Time.unscaledTime + 5f;
		var net = ZNet.instance;
		if (net.IsServer())
		{
			if (!Authorize(ZNet.GetUID(), station, expected, cycle)) Reject();
			return;
		}

		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Peers.ContainsKey(rpc)) { Reject(); return; }
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(waiting);
		packet.Write(target);
		packet.Write(expected);
		packet.Write(cycle);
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
	private static void AllInOne_StationHint(Hud __instance)
	{
		if (!PeerSession.Current || !Settings.Ready || !__instance.m_hoverName ||
			string.IsNullOrEmpty(__instance.m_hoverName.text)) return;
		var key = AllInOnePlugin.StationToggleKey.Value;
		if (!Hover(out var station)) return;
		string hint = key.MainKey == KeyCode.None ? "" : StationState.Paused(station) ? Loc.T("production.toggle.resume", key) : Loc.T("production.toggle.pause", key);
		var recipe = AllInOnePlugin.StationRecipeKey.Value;
		if (recipe.MainKey != KeyCode.None && Selectable(ZNetScene.instance.FindInstance(station.m_uid)))
			hint += (hint.Length > 0 ? "\n" : "") + Loc.T("production.recipe.hint", recipe, Label(station));
		if (hint.Length == 0) return;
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

	private static bool Selectable(GameObject instance) => instance && instance.TryGetComponent(out Smelter furnace) &&
		furnace.m_conversion?.Count > 1 && !CoalAutomation.IsKiln(furnace);

	private static string Label(ZDO station)
	{
		string selected = station.GetString(SaveKeys.StationInput);
		if (string.IsNullOrEmpty(selected)) return Loc.T("production.recipe.any");
		var prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(selected) : null;
		return prefab && prefab.TryGetComponent(out ItemDrop drop) ? Loc.GameText(drop.m_itemData.m_shared.m_name) : selected;
	}

	private static string Next(Smelter furnace, ZDO station)
	{
		string selected = station.GetString(SaveKeys.StationInput);
		bool take = string.IsNullOrEmpty(selected);
		foreach (var recipe in furnace.m_conversion)
		{
			if (recipe == null || !recipe.m_from || !recipe.m_to) continue;
			string input = recipe.m_from.gameObject.name;
			if (take && input != selected) return input;
			if (input == selected) take = true;
		}
		return string.Empty;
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
		if (peer == null || !Read(packet, out int token, out var station, out int revision, out bool select)) return;
		var state = Peers[rpc];
		if (token <= state.Sequence) return;
		float now = Time.unscaledTime;
		Peers[rpc] = (token, now < state.Next ? state.Next : now + .15f);
		if (now >= state.Next && Authorize(peer.m_uid, station, revision, select)) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(token);
		rpc.Invoke(NetworkProtocol.StationDenied, reply);
	}

	private static bool Authorize(long sender, ZDO station, int revision, bool select)
	{
		if (!ZNetScene.instance || !StationState.CanRequest(sender, station, revision)) return false;
		var prefab = ZNetScene.instance.GetPrefab(station.GetPrefab());
		if (!prefab || !Supported(prefab.GetComponent<Piece>())) return false;
		if (select && !prefab.GetComponent<Smelter>()) return false;
		int ownerRevision = station.OwnerRevision;
		if (station.IsOwner()) return Commit(station, ownerRevision, revision, select);
		var rpc = ZNet.instance.GetPeer(station.GetOwner())?.m_rpc;
		if (PeerSession.GetClient(rpc) == null || !Peers.ContainsKey(rpc)) return false;
		var permit = NetworkProtocol.CreatePacket();
		permit.Write(ownerRevision);
		permit.Write(station.m_uid);
		permit.Write(revision);
		permit.Write(select);
		rpc.Invoke(NetworkProtocol.StationApply, permit);
		return true;
	}

	private static void Apply(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			!Read(packet, out int ownerRevision, out var station, out int revision, out bool select)) return;
		Commit(station, ownerRevision, revision, select);
	}

	private static bool Commit(ZDO station, int ownerRevision, int revision, bool select)
	{
		if (station == null || !station.IsValid() || !ZNetScene.instance) return false;
		var instance = ZNetScene.instance.FindInstance(station.m_uid);
		if (!instance || !Supported(instance.GetComponent<Piece>()) ||
			select && !Selectable(instance) ||
			!StationState.Change(station, ownerRevision, revision, select ? Next(instance.GetComponent<Smelter>(), station) : null)) return false;
		ZDOMan.instance.ForceSendZDO(station.m_uid);
		return true;
	}

	private static bool Read(ZPackage packet, out int token, out ZDO station, out int revision, out bool select)
	{
		token = revision = 0;
		select = false;
		station = null;
		// Header, token, ZDOID (Int64 + UInt32), station revision, recipe selector.
		if (ZDOMan.instance == null || packet?.Size() != 25 || !NetworkProtocol.TryReadHeader(packet)) return false;
		token = packet.ReadInt();
		station = ZDOMan.instance.GetZDO(packet.ReadZDOID());
		revision = packet.ReadInt();
		select = packet.ReadBool();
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
