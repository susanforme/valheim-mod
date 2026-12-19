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
	private static string requestedInput;
	private static LineEdit editing;

	internal static void Reset()
	{
		Peers.Clear();
		sequence = waiting = 0;
		target = ZDOID.None;
		editing = null;
		requestedInput = null;
		StationRecipeMenu.Close();
	}

	internal static void Tick()
	{
		if (!PeerSession.Current || !Settings.Ready)
		{
			StationRecipeMenu.Close();
			return;
		}
		Peers.Activate();
		if (Settings.Dedicated) return;
		if (!ZNetScene.instance || ZDOMan.instance == null) { StationRecipeMenu.Close(); return; }
		if (StationRecipeMenu.Tick()) return;

		// The replicated record is the confirmation, including on a listen server.
		if (waiting != 0)
		{
			var record = ZDOMan.instance.GetZDO(target);
			if (record != null && record.IsValid() && StationState.Revision(record) != expected)
			{
				waiting = 0;
				if (editing != null) Notify(editing.Matches(record) ? Loc.T("line.saved") : Loc.T("line.denied"));
				else if (requestedInput != null)
					Notify(record.GetString(SaveKeys.StationInput) == requestedInput
						? Loc.T("production.recipe.selected", Label(record)) : Loc.T("production.toggle.denied"));
				else Notify(StationState.Paused(record) ? Loc.T("production.toggle.off") : Loc.T("production.toggle.on"));
			}
			else if (Time.unscaledTime >= deadline)
			{
				waiting = 0;
				Notify(Loc.T("production.toggle.timeout"));
			}
			else { if (LineWindow.Open) LineWindow.Tick(); return; }
		}

		// Open dialogs own their keys. In the world, a recipe on the targeted
		// furnace takes precedence over a shared toggle or overview shortcut.
		if (LineWindow.Open) { LineWindow.Tick(); return; }
		var recipe = AllInOnePlugin.StationRecipeKey.Value;
		if (recipe.MainKey != KeyCode.None && recipe.IsDown() && Hover(out var furnace) &&
			Selectable(ZNetScene.instance.FindInstance(furnace.m_uid), out var smelter))
		{
			StationRecipeMenu.Show(smelter, furnace);
			return;
		}
		var key = AllInOnePlugin.StationToggleKey.Value;
		if (key.MainKey != KeyCode.None && key.IsDown() && Hover(out var station))
		{
			Submit(station, StationState.Revision(station), null, null);
			return;
		}
		LineWindow.Tick();
	}

	// null keeps the recipe unchanged. An empty prefab name explicitly clears the filter.
	internal static void Submit(ZDO station, int revision, string input, LineEdit edit)
	{
		if (waiting != 0 || !PeerSession.Current || !Settings.Ready || station == null || !station.IsValid()) return;
		editing = edit;
		requestedInput = input;
		target = station.m_uid;
		expected = revision;
		waiting = ++sequence;
		deadline = Time.unscaledTime + 5f;
		var net = ZNet.instance;
		if (net.IsServer())
		{
			if (!Authorize(ZNet.GetUID(), station, expected, input, edit)) Reject();
			return;
		}

		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Peers.ContainsKey(rpc)) { Reject(); return; }
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(waiting);
		packet.Write(target);
		packet.Write(expected);
		WriteAction(packet, input, edit);
		rpc.Invoke(NetworkProtocol.StationRequest, packet);
	}

	internal static bool Hover(out ZDO record, bool naming = false)
	{
		record = null;
		var player = Player.m_localPlayer;
		if (Furniture.MoveModule.Preview || !player || player.IsDead() || player.IsTeleporting() || !player.TakeInput() ||
			GameplayWindows.AnyOpen || Hud.InRadial() || Hud.IsPieceSelectionVisible() ||
			InventoryGui.IsVisible() || TextInput.IsVisible() || Console.IsVisible() || Minimap.IsOpen() ||
			Menu.IsVisible() || Chat.instance && Chat.instance.IsChatDialogWindowVisible()) return false;
		var hover = player.GetHoverObject();
		var piece = hover ? hover.GetComponentInParent<Piece>() : null;
		if (!piece || !piece.TryGetComponent(out ZNetView view) || !view.IsValid() ||
			!(naming ? Nameable(piece) : Supported(piece)) || !WorldAccess.Within(player.transform.position, piece.transform.position, StationState.Reach)) return false;
		record = view.GetZDO();
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
	private static void AllInOne_StationHint(Hud __instance)
	{
		if (!PeerSession.Current || !Settings.Ready || !__instance.m_hoverName ||
			string.IsNullOrEmpty(__instance.m_hoverName.text)) return;
		var key = AllInOnePlugin.StationToggleKey.Value;
		bool naming = LineSettings.Naming.Value;
		if (!Hover(out var station, naming)) return;
		var instance = ZNetScene.instance.FindInstance(station.m_uid);
		var piece = instance ? instance.GetComponent<Piece>() : null;
		bool automatic = Supported(piece);
		string hint = !automatic || key.MainKey == KeyCode.None ? "" : StationState.Paused(station) ? Loc.T("production.toggle.resume", key) : Loc.T("production.toggle.pause", key);
		var recipe = AllInOnePlugin.StationRecipeKey.Value;
		if (automatic && recipe.MainKey != KeyCode.None && Selectable(instance, out _))
			hint += (hint.Length > 0 ? "\n" : "") + Loc.T("production.recipe.hint", recipe, Label(station));
		if (naming)
		{
			hint += (hint.Length > 0 ? "\n" : "") + Localization.instance.Localize(Display.ChestHoverText.RenameHint);
			var name = PieceLabel.StationName(station);
			var link = station.GetString(SaveKeys.StationTarget);
			if (name.Length > 0 && piece)
				__instance.m_hoverName.text = PieceLabel.Hover(__instance.m_hoverName.text, Loc.GameText(piece.m_name), name);
			if (LineSettings.Show.Value && LineSettings.Active && LineNetwork.Ready)
			{
				if (LineGraph.HasOutputs(station.m_uid))
				{
					int count = LineGraph.Targets(station.m_uid).Count;
					if (count > 0) hint += (hint.Length > 0 ? "\n" : "") + Loc.T("line.targetCount", count);
				}
				else if (link.Length > 0 && LineCargo.Valid(link, 64))
					hint += (hint.Length > 0 ? "\n" : "") + Loc.T("line.flow", link);
			}
			var editKey = LineSettings.Edit.Value;
			if (editKey.MainKey != KeyCode.None)
				hint += (hint.Length > 0 ? "\n" : "") + Loc.T("line.hint", editKey);
		}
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

	private static bool Selectable(GameObject instance, out Smelter furnace)
	{
		furnace = null;
		return instance && instance.TryGetComponent(out furnace) && furnace.m_conversion?.Count > 1 &&
			!CoalAutomation.IsKiln(furnace) && LinePorts.Allowed(furnace, AutomationAction.Input);
	}

	private static string Label(ZDO station)
	{
		string selected = station.GetString(SaveKeys.StationInput);
		if (string.IsNullOrEmpty(selected)) return Loc.T("production.recipe.any");
		var prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(selected) : null;
		return prefab && prefab.TryGetComponent(out ItemDrop drop) ? Loc.GameText(drop.m_itemData.m_shared.m_name) : selected;
	}

	private static bool Accepts(GameObject instance, string input, bool prefab)
	{
		if (input.Length > 128 || !Selectable(instance, out var furnace)) return false;
		if (input.Length == 0) return true;
		foreach (var recipe in furnace.m_conversion)
			if (recipe != null && recipe.m_from && recipe.m_to && recipe.m_from.gameObject.name == input) return true;
		// The server can hold just the prefab. The owner must have the actual conversion.
		return prefab && LinePorts.ExtraOre(furnace, input);
	}

	private static bool Nameable(Piece piece) => piece && piece.IsPlacedByPlayer() &&
		!piece.GetComponentInParent<PlanBuild.Plans.PlanPiece>() && PreviewRules.Station(piece);

	private static bool Supported(Piece piece)
	{
		if (!piece || piece.GetComponentInParent<PlanBuild.Plans.PlanPiece>()) return false;
		var station = PreviewRules.Station(piece);
		return station && PreviewRules.Radius(station, out _) > 0;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var peer = PeerSession.GetClient(rpc);
		if (peer == null || !Read(packet, out int token, out var station, out int revision, out string input, out var edit)) return;
		var state = Peers[rpc];
		if (token <= state.Sequence) return;
		float now = Time.unscaledTime;
		Peers[rpc] = (token, now < state.Next ? state.Next : now + .15f);
		if (now >= state.Next && Authorize(peer.m_uid, station, revision, input, edit)) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(token);
		rpc.Invoke(NetworkProtocol.StationDenied, reply);
	}

	private static bool Authorize(long sender, ZDO station, int revision, string input, LineEdit edit)
	{
		if (!ZNetScene.instance || !StationState.CanRequest(sender, station, revision, allowBase: input == null)) return false;
		var prefab = ZNetScene.instance.GetPrefab(station.GetPrefab());
		if (!prefab || (edit != null ? !edit.Valid(station) : !Supported(prefab.GetComponent<Piece>()))) return false;
		if (input != null && !Accepts(prefab, input, prefab: true)) return false;
		int ownerRevision = station.OwnerRevision;
		if (station.IsOwner()) return Commit(station, ownerRevision, revision, input, edit);
		var rpc = ZNet.instance.GetPeer(station.GetOwner())?.m_rpc;
		if (PeerSession.GetClient(rpc) == null || !Peers.ContainsKey(rpc)) return false;
		var permit = NetworkProtocol.CreatePacket();
		permit.Write(ownerRevision);
		permit.Write(station.m_uid);
		permit.Write(revision);
		WriteAction(permit, input, edit);
		rpc.Invoke(NetworkProtocol.StationApply, permit);
		return true;
	}

	private static void Apply(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			!Read(packet, out int ownerRevision, out var station, out int revision, out string input, out var edit)) return;
		Commit(station, ownerRevision, revision, input, edit);
	}

	private static bool Commit(ZDO station, int ownerRevision, int revision, string input, LineEdit edit)
	{
		if (station == null || !station.IsValid() || !ZNetScene.instance) return false;
		var instance = ZNetScene.instance.FindInstance(station.m_uid);
		if (!instance) return false;
		if (edit != null)
		{
			if (!Nameable(instance.GetComponent<Piece>()) || !edit.Apply(station, ownerRevision, revision)) return false;
		}
		else if (!Supported(instance.GetComponent<Piece>()) ||
			input != null && !Accepts(instance, input, prefab: false) ||
			!StationState.Change(station, ownerRevision, revision, input)) return false;
		ZDOMan.instance.ForceSendZDO(station.m_uid);
		return true;
	}

	private static bool Read(ZPackage packet, out int token, out ZDO station, out int revision, out string input, out LineEdit edit)
	{
		token = revision = 0;
		input = null;
		edit = null;
		station = null;
		// Header, token, ZDOID (Int64 + UInt32), station revision, recipe selector.
		if (ZDOMan.instance == null || packet == null || packet.Size() is < 25 or > 420 || !NetworkProtocol.TryReadHeader(packet)) return false;
		token = packet.ReadInt();
		if (!LineNetwork.TryReadNode(packet, out var id)) return false;
		station = ZDOMan.instance.GetZDO(id);
		revision = packet.ReadInt();
		return ReadAction(packet, out input, out edit);
	}

	private static void WriteAction(ZPackage packet, string input, LineEdit edit)
	{
		packet.Write(input != null);
		if (input != null) packet.Write(input);
		else edit?.Write(packet);
	}

	private static bool ReadAction(ZPackage packet, out string input, out LineEdit edit)
	{
		input = null;
		edit = null;
		try
		{
			if (packet.ReadBool()) input = packet.ReadString();
			else if (packet.GetPos() != packet.Size()) edit = new LineEdit(packet.ReadString(), packet.ReadString());
			return packet.GetPos() == packet.Size();
		}
		catch (System.Exception e) when (e is System.IO.IOException or System.FormatException or System.ArgumentException) { return false; }
	}

	private static void Denied(ZRpc rpc, ZPackage packet)
	{
		if (waiting != 0 && packet?.Size() == 8 && NetworkProtocol.TryReadHeader(packet) && packet.ReadInt() == waiting)
			Reject();
	}

	private static void Reject()
	{
		waiting = 0;
		Notify(editing != null ? Loc.T("line.denied") : Loc.T("production.toggle.denied"));
	}

	private static void Notify(string message)
	{
		if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
	}
}
