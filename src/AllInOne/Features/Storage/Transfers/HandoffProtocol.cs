using AllInOne.MultiUser;
using AllInOne.Pantry;
using AllInOne.Storage;
using UnityEngine;

namespace AllInOne;

// Ownership transfer only. No inventory writes and no vanilla StackAll response.
// The owner resolves the request's actor and range against its own synced rules.
internal static class HandoffProtocol
{
	internal static void Attach(Container box)
	{
		var view = box.m_nview;
		if (!view || !view.IsValid()) return;
		view.Unregister(NetworkProtocol.ChestHandoff);
		view.Unregister(NetworkProtocol.ChestHandoffReply);
		view.Register<ZPackage>(NetworkProtocol.ChestHandoff, (sender, packet) => Receive(box, sender, packet));
		view.Register<ZPackage>(NetworkProtocol.ChestHandoffReply, (sender, packet) =>
		{
			if (packet == null || packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet)) return;
			ChestHandoff.Reply(box, sender, packet.ReadInt(), packet.ReadBool());
		});
	}

	internal static void Request(ZNetView view, int serial, ZNetView actor, HandoffUse use)
	{
		if (!Settings.Ready || !Player.m_localPlayer || Player.m_localPlayer.IsDead() || use == HandoffUse.Automation &&
			(!actor || !actor.IsValid() || !actor.IsOwner())) return;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(serial);
		packet.Write((int)view.GetZDO().OwnerRevision);
		packet.Write(Player.m_localPlayer.GetPlayerID());
		packet.Write((byte)use);
		packet.Write(actor ? actor.GetZDO().m_uid : ZDOID.None);
		view.InvokeRPC(NetworkProtocol.ChestHandoff, packet);
	}

	private static void Receive(Container box, long sender, ZPackage packet)
	{
		if (!box || !box.m_nview || !box.m_nview.IsValid() || !box.IsOwner() || !Settings.Ready ||
			packet == null || packet.Size() > 64 || !NetworkProtocol.TryReadHeader(packet)) return;
		var record = box.m_nview.GetZDO();
		int serial;
		bool allowed;
		try
		{
			serial = packet.ReadInt();
			int revision = packet.ReadInt();
			long id = packet.ReadLong();
			var use = (HandoffUse)packet.ReadByte();
			var actor = packet.ReadZDOID();
			if (serial <= 0 || packet.GetPos() != packet.Size()) return;
			allowed = revision == record.OwnerRevision && sender != 0 && sender != record.GetOwner() &&
				CanTransfer(box, record, sender, id, use, actor) && record.IsOwner() && revision == record.OwnerRevision;
		}
		catch (System.IO.EndOfStreamException) { return; }
		if (allowed)
		{
			ZDOMan.instance.ForceSendZDO(sender, record.m_uid);
			record.SetOwner(sender);
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(serial);
		reply.Write(allowed);
		box.m_nview.InvokeRPC(sender, NetworkProtocol.ChestHandoffReply, reply);
	}

	private static bool CanTransfer(Container box, ZDO record, long sender, long id, HandoffUse use, ZDOID actorId)
	{
		if (!ChestModule.Shareable(box) || ChestRequests.Blocked(record) || box.m_loading ||
			ContainerScanner.IsOpen(box) || box.m_wagon && box.m_wagon.InUse() ||
			!string.IsNullOrEmpty(record.GetString(SaveKeys.ChestReceipts)) || ChestAuthority.InFlight(record.m_uid) ||
			box.GetComponentInParent<TombStone>() || box.GetComponentInParent<Incinerator>() ||
			box.GetComponentInParent<Player>() || box.GetComponentInParent<PlanBuild.Plans.PlanPiece>()) return false;
		Vector3 origin;
		if (ZNet.instance.IsServer())
		{
			if (!WorldAccess.PlayerFor(sender, out var actual, out origin) || actual != id) return false;
		}
		else
		{
			var player = Player.GetPlayer(id);
			if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
				player.m_nview.GetZDO().GetOwner() != sender) return false;
			origin = player.transform.position;
		}
		var point = box.transform.position;
		if (!ContainerAccess.AllowsLive(box, id) ||
			(box.m_checkGuardStone || use == HandoffUse.Automation) && !WorldAccess.CanChange(point, id)) return false;
		if (use != HandoffUse.Automation && !actorId.IsNone()) return false;
		switch (use)
		{
			case HandoffUse.Craft:
				return CraftFromContainers.Enabled && CraftFromContainers.AllowContainerType(box) &&
					new MaterialSearch(origin, MaterialUse.Craft).Contains(point);
			case HandoffUse.Feed:
				return (CraftFromContainers.Enabled ? CraftFromContainers.AllowContainerType(box) : StationFeed.Enabled) &&
					new MaterialSearch(origin, MaterialUse.Feed).Contains(point);
			case HandoffUse.Stack:
			case HandoffUse.Restock:
				return !ChestModule.Enabled && StorageTransfers.CheckPieceConfigs(box) &&
					WorldAccess.Within(origin, point, use == HandoffUse.Stack
						? StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value
						: StorageSettings.RestockConfig.RestockFromNearbyRange.Value);
			case HandoffUse.Automation:
				if (actorId.IsNone() || !ResourceTurn.CanAutomate(record)) return false;
				var actor = ZDOMan.instance.GetZDO(actorId);
				if (actor == null || !actor.IsValid() || actor.GetOwner() != sender) return false;
				var prefab = ZNetScene.instance.GetPrefab(actor.GetPrefab());
				if (!prefab) return false;
				if (prefab.GetComponent<MonsterAI>())
					return prefab.GetComponent<Tameable>() && actor.GetFloat(ZDOVars.s_health, 1f) > 0 &&
						PantryModule.Ready && PantryModule.Allowed(actor) && PantryModule.ChestType(box) &&
						record.GetLong(ZDOVars.s_creator) != 0 && WorldAccess.CanChange(actor, id) &&
						WorldAccess.Within(actor.GetPosition(), point, PantryModule.Radius.Value);
				if (StationState.Paused(actor)) return false;
				var area = LineDispatch.ContainerArea(actor, actor.GetPosition());
				if (area == null && LineBoxes.Managed(record.m_uid)) area = BaseDetection.MembershipAt(actor.GetPosition());
				if (area != null && !area.Contains(point)) return false;
				if (LineBoxes.Routed(actorId) || LineBoxes.Managed(record.m_uid))
				{
					long creator = actor.GetLong(ZDOVars.s_creator);
					var station = LinePorts.Station(actor);
					if (!station || !ResourceTurn.CanAutomate(actor) || !ProductionContainers.PlayerBuilt(box) ||
						!ContainerAccess.AllowsLive(box, creator) || !WorldAccess.CanChange(actor, id) ||
						!WorldAccess.CanChange(actor, creator) || !WorldAccess.CanChange(point, creator) ||
						record.GetBool(SaveKeys.ChestIgnore) || (box.m_defaultItems?.m_drops?.Count ?? 0) != 0) return false;
					bool MayTransfer(bool linked) =>
						LineBoxes.CanRequest(actorId, record.m_uid, true, linked) && LinePorts.Allowed(station, AutomationAction.Output) ||
						LineBoxes.CanRequest(actorId, record.m_uid, false, linked) &&
						(LinePorts.Allowed(station, AutomationAction.Input) || LinePorts.Allowed(station, AutomationAction.Fuel));
					if (area != null && MayTransfer(true)) return true;
					if (!MayTransfer(false)) return false;
					// Unlinked fallback remains within the station's normal range.
					if (LineBoxes.Routed(actorId) && WorldAccess.Within(actor.GetPosition(), point, PreviewRules.Radius(station, out _)))
						return true;
				}
				if (WorksAutomation.Supports(actor.GetPrefab()))
					return WorksAutomation.AllowsHandoff(prefab, actor, box, id);
				if (Settings.StationRules) return CoalAutomation.AllowsHandoff(prefab, actor, box, id);
				return actor.GetLong(ZDOVars.s_creator) == id && Production.SupportsHandoff(prefab) &&
					WorldAccess.Within(actor.GetPosition(), point, Production.Range);
			default:
				return false;
		}
	}
}
