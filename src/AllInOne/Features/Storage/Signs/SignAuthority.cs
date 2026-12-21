using System;
using UnityEngine;

namespace AllInOne.Signs;

// The server commits sign edits. For other interactables only the requesting player's
// inventory owner may run the native UseItem callback, once, after authorization.
internal static class SignAuthority
{
	private const float UseRange = 6f;

	private sealed class Connection
	{
		internal int Last;
		internal float Next;
	}

	private sealed class Intent
	{
		internal int Serial;
		internal float Deadline;
		internal Component Target;
		internal ZDOID Id;
		internal ItemDrop.ItemData Item;
		internal int Hash;
		internal bool Assign;
	}

	private static readonly PeerChannel<Connection> Links = new(NetworkProtocol.SignRequest, Receive, NetworkProtocol.SignReply, Reply);
	private static Intent pending;
	private static int serial;

	internal static void Clear()
	{
		pending = null;
		Links.Clear();
	}

	internal static void Tick(ZNet net)
	{
		if (pending != null && Time.unscaledTime > pending.Deadline)
		{
			pending = null;
			Notify(Loc.T("SignAuthority.Request_timed_out_Check_that_server_and"));
		}
		Links.Activate();
	}

	internal static void Notify(string text)
	{
		if (MessageHud.instance) MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, text);
	}

	internal static void Submit(Component target, ItemDrop.ItemData item, bool quick)
	{
		var player = Player.m_localPlayer;
		var net = ZNet.instance;
		if (pending != null || !target || item == null || !item.m_dropPrefab || !player || !net ||
			!player.IsOwner() || player.IsDead() || player.IsTeleporting() || player.InAttack() || player.InDodge() ||
			!player.GetInventory().ContainsItem(item) || item.m_stack <= 0 ||
			quick && !SignModule.QuickUse || !PrivateArea.CheckAccess(target.transform.position)) return;
		bool assign = target is Sign;
		if (assign && !SignModule.Active || !assign && !quick) return;
		var view = target.GetComponentInParent<ZNetView>();
		if (!view || !view.IsValid()) { Notify(Loc.T("SignAuthority.Target_network_object_not_ready")); return; }
		if (view.GetComponent<LocationProxy>() && !(target is OfferingBowl)) return;
		var zdo = view.GetZDO();
		int expected = assign ? zdo.GetInt(ZDOVars.s_itemPrefab) : 0;
		var intent = new Intent
		{
			Serial = ++serial, Target = target, Id = zdo.m_uid, Item = item, Assign = assign,
			Hash = Utils.GetPrefabName(item.m_dropPrefab).GetStableHashCode(), Deadline = Time.unscaledTime + 4f
		};
		if (net.IsServer())
		{
			Complete(intent, Approve(ZNet.GetUID(), intent.Id, intent.Hash, assign, quick, expected));
			return;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Links.TryGetValue(rpc, out _))
		{
			Notify(Loc.T("SignAuthority.Still_synchronizing_Try_again_shortly"));
			return;
		}
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(intent.Serial);
		packet.Write(intent.Id);
		packet.Write(intent.Hash);
		packet.Write(assign);
		packet.Write(quick);
		packet.Write(expected);
		pending = intent;
		rpc.Invoke(NetworkProtocol.SignRequest, packet);
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !net.IsServer() || packet == null || packet.Size() > 64 || !Links.TryGetValue(rpc, out var link)) return;
		var peer = PeerSession.GetClient(rpc);
		if (peer == null || peer.m_characterID.IsNone()) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			if (token <= link.Last) return;
			link.Last = token;
			var id = packet.ReadZDOID();
			int hash = packet.ReadInt();
			bool assign = packet.ReadBool(), quick = packet.ReadBool();
			int expected = packet.ReadInt();
			if (packet.GetPos() != packet.Size()) return;
			bool allowed = Time.unscaledTime >= link.Next && Approve(peer.m_uid, id, hash, assign, quick, expected);
			link.Next = Time.unscaledTime + .08f;
			var answer = NetworkProtocol.CreatePacket();
			answer.Write(token);
			answer.Write(allowed);
			rpc.Invoke(NetworkProtocol.SignReply, answer);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogWarning("Invalid sign or item request " + error.Message); }
	}

	private static bool Approve(long sender, ZDOID id, int hash, bool assign, bool quick, int expected)
	{
		if (!Settings.Ready || !ObjectDB.instance || !ZNetScene.instance || ZDOMan.instance == null ||
			quick && !SignModule.QuickUse || !quick && !assign || assign && !SignModule.Active ||
			!WorldAccess.PlayerFor(sender, out var playerId, out var position)) return false;
		var target = ZDOMan.instance.GetZDO(id);
		if (target == null || !target.IsValid()) return false;
		var prefab = ZNetScene.instance.GetPrefab(target.GetPrefab());
		var item = ObjectDB.instance.GetItemPrefab(hash)?.GetComponent<ItemDrop>();
		if (!item || !prefab) return false;
		if (!assign && prefab.GetComponent<LocationProxy>())
			return AllowOffering(target, item, position, playerId);
		if (!WorldAccess.Within(position, target.GetPosition(), UseRange) || !WorldAccess.CanChange(target, playerId)) return false;
		if (!assign)
		{
			var chest = prefab.GetComponent<Container>();
			if (chest && !ContainerAccess.Allows(chest, target, playerId)) return false;
			return !prefab.GetComponent<Sign>() && prefab.GetComponentInChildren<Interactable>(true) != null;
		}

		// Compare the previous item before toggling. A delayed edit must not undo
		// a second player's newer assignment. Preserve native text and author.
		if (!prefab.GetComponent<Sign>() || target.GetInt(ZDOVars.s_itemPrefab) != expected ||
			expected != hash && !SignModule.Allowed(item)) return false;
		target.SetOwner(ZDOMan.GetSessionID());
		target.Set(ZDOVars.s_itemPrefab, expected == hash ? 0 : hash);
		ZDOMan.instance.ForceSendZDO(id);
		return true;
	}

	// The proxy prefab is empty. Resolve its altar from the server's location
	// asset even when the player's zone has no live instance on the server.
	private static bool AllowOffering(ZDO target, ItemDrop item, Vector3 position, long playerId)
	{
		var zones = ZoneSystem.instance;
		if (!zones) return false;
		var location = zones.GetLocation(target.GetInt(ZDOVars.s_location));
		if (location == null || !BossLocator.IsBossAltar(location.m_prefabName) || !location.m_prefab.IsValid ||
			!WorldAccess.Within(position, target.GetPosition(), location.m_exteriorRadius + UseRange)) return false;

		var reference = location.m_prefab;
		reference.Load();
		try
		{
			var root = reference.Asset;
			var bowl = root ? root.GetComponentInChildren<OfferingBowl>(true) : null;
			if (!bowl || bowl.m_useItemStands || !bowl.m_bossItem || bowl.GetComponentInParent<ZNetView>(true) ||
				bowl.m_bossItem.m_itemData.m_shared.m_name != item.m_itemData.m_shared.m_name) return false;
			var offset = root.transform.InverseTransformPoint(bowl.transform.position);
			var point = target.GetPosition() + target.GetRotation() * offset;
			return WorldAccess.Within(position, point, UseRange) && WorldAccess.CanChange(point, playerId);
		}
		finally { reference.Release(); }
	}

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || pending == null || packet?.Size() != 9 ||
			!NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != pending.Serial) return;
		var request = pending;
		pending = null;
		Complete(request, packet.ReadBool());
	}

	private static void Complete(Intent request, bool allowed)
	{
		if (!allowed) { Notify(Loc.T("SignAuthority.Server_denied_the_action_Check_permissions_distance")); return; }
		if (request.Assign) { SignDisplay.Refresh(); return; }
		var player = Player.m_localPlayer;
		if (!SignModule.QuickUse || !player || !player.IsOwner() || player.IsDead() || player.IsTeleporting() ||
			Time.unscaledTime > request.Deadline || !request.Target || !request.Item.m_dropPrefab ||
			!player.GetInventory().ContainsItem(request.Item) || request.Item.m_stack < 1 ||
			Utils.GetPrefabName(request.Item.m_dropPrefab).GetStableHashCode() != request.Hash) return;
		var view = request.Target.GetComponentInParent<ZNetView>();
		if (!view || !view.IsValid() || view.GetZDO().m_uid != request.Id || TargetInput.Hover(player) != request.Target ||
			!PrivateArea.CheckAccess(request.Target.transform.position)) return;
		// Calling Humanoid.UseItem here would consume/equip a rejected item.
		player.TryUseItemOnInteractable(request.Item, player.GetHoverObject(), false);
	}
}
