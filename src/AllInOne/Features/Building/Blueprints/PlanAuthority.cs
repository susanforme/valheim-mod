using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using WorldAccess = AllInOne.WorldAccess;
using HarmonyLib;
using Jotunn.Managers;
using PlanBuild.Blueprints;
using PlanBuild.Plans;
using UnityEngine;
using NetworkProtocol = AllInOne.NetworkProtocol;
using PeerSession = AllInOne.PeerSession;
using Rules = AllInOne.Settings;

namespace PlanBuild;

[Flags]
internal enum PlanAction
{
	Rune = 1, Direct = 2, Terrain = 4, Admin = 8, Plan = 16, Totem = 32, Marker = 64,
	Automation = 128, Hammer = 256, Free = 512, AddExclusion = 1024, RemoveExclusion = 2048, AreaPaste = 4096
}

// The connection identifies the actor. An approved interaction waits for the ZDO
// before touching an inventory. No resource counts or creator IDs come from the wire.
internal static class PlanAuthority
{
	private static readonly ConditionalWeakTable<ZRpc, AllInOne.RequestSequence> Sequences = new();
	private static readonly AllInOne.PendingRequests<ZDOID, (long Owner, float Until)> Leases = new(
		static (_, lease, now) => lease.Until <= now);
	private static readonly AllInOne.RequestSequence Requests = new();
	private static int waiting;
	private static float deadline;
	private static Action commit;

	internal static bool Waiting => waiting != 0;
	internal static bool Ready => Rules.Ready && ZNet.instance && ZNetScene.instance;
	internal static bool Admin => Ready && (ZNet.instance.IsServer() || SynchronizationManager.Instance.PlayerIsAdmin);
	internal static bool Rune => Ready && (Config.AllowBlueprintRune.Value || Admin);
	internal static bool Terrain => Rune && (Config.AllowTerrainmodConfig.Value || Admin);

	[HarmonyPatch(typeof(ZNet), "OnNewConnection"), HarmonyPostfix]
	private static void Connect(ZNet __instance, ZNetPeer peer)
	{
		if (__instance.IsServer()) peer.m_rpc.Register<ZPackage>(NetworkProtocol.PlanRequest, Request);
		else peer.m_rpc.Register<ZPackage>(NetworkProtocol.PlanReply, Reply);
	}

	internal static void Clear()
	{
		waiting = 0;
		commit = null;
		Leases.Entries.Clear();
		if (!Rules.Dedicated) AllInOne.BlueprintTool.Reset();
	}

	internal static void Tick()
	{
		if (waiting == 0 || Time.unscaledTime <= deadline) return;
		waiting = 0;
		commit = null;
		Notice(Loc.T("PlanAuthority.Blueprint_request_timed_out_Check_the_server"));
	}

	private static void Notice(string text)
	{
		if (!Rules.Dedicated && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	internal static void Run(PlanAction action, Vector3 point, Action apply, float radius = 0,
		ZNetView target = null, ZNetView source = null, string prefab = "", HashSet<int> pieces = null, Vector3 extents = default)
	{
		bool automation = action == PlanAction.Automation;
		if (!Ready)
		{
			if (!automation) Notice(Loc.T("PlanAuthority.Waiting_for_blueprint_settings"));
			return;
		}
		if ((!automation && waiting != 0) || (target && !target.IsValid())) return;
		var id = target ? target.GetZDO().m_uid : ZDOID.None;
		var other = source && source.IsValid() ? source.GetZDO().m_uid : ZDOID.None;
		if (ZNet.instance.IsServer())
		{
			if (Allowed(ZNet.GetUID(), action, point, radius, id, other, prefab, true, pieces, extents)) apply?.Invoke();
			else if (!automation) Notice(Loc.T("PlanAuthority.Action_denied_Check_permissions_range_and_wards"));
			return;
		}
		var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
		if (rpc == null) return;
		var packet = NetworkProtocol.CreatePacket();
		if (!Requests.TryIssue(out int serial)) return;
		packet.Write(serial);
		packet.Write((int)action);
		packet.Write(point);
		packet.Write(radius);
		packet.Write(id);
		packet.Write(other);
		packet.Write(prefab);
		if ((action & PlanAction.AreaPaste) != 0) packet.Write(extents);
		packet.Write(pieces?.Count ?? 0);
		if (pieces != null) foreach (int hash in pieces) packet.Write(hash);
		if (!automation)
		{
			deadline = Time.unscaledTime + 3f;
			waiting = serial;
			commit = apply;
		}
		rpc.Invoke(NetworkProtocol.PlanRequest, packet);
	}

	internal static void Interact(PlanAction action, ZNetView view, Action apply)
	{
		if (!Ready || !view || !view.IsValid()) return;
		var actor = Player.m_localPlayer;
		var session = ZNet.instance;
		float expires = Time.unscaledTime + 1.8f;
		Run(action, view.transform.position, () => PlanningModule.Instance.StartCoroutine(Owned()), target: view);
		IEnumerator Owned()
		{
			while (Ready && session == ZNet.instance && actor && actor == Player.m_localPlayer &&
				!actor.IsDead() && view && view.IsValid() && Time.unscaledTime <= expires)
			{
				if (view.IsOwner())
				{
					if (Vector3.Distance(actor.transform.position, view.transform.position) <= 8f &&
						PrivateArea.CheckAccess(view.transform.position, 0f, true)) apply();
					yield break;
				}
				yield return null;
			}
		}
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (!Ready || !ZNet.instance.IsServer() || packet == null || packet.Size() > 65536) return;
		try
		{
			var peer = PeerSession.GetClient(rpc);
			if (peer == null || !NetworkProtocol.TryReadHeader(packet)) return;
			var seq = Sequences.GetOrCreateValue(rpc);
			int token = packet.ReadInt();
			if (!seq.TryAccept(token)) return;
			var action = (PlanAction)packet.ReadInt();
			var point = packet.ReadVector3();
			float radius = packet.ReadSingle();
			var id = packet.ReadZDOID();
			var source = packet.ReadZDOID();
			string prefab = packet.ReadString();
			Vector3 extents = default;
			if ((action & PlanAction.AreaPaste) != 0)
			{
				if (packet.Size() - packet.GetPos() < NetworkProtocol.BlueprintExtentBytes + sizeof(int)) return;
				extents = packet.ReadVector3();
			}
			int count = packet.ReadInt();
			if (count < 0 || count > 16384 || count * sizeof(int) != packet.Size() - packet.GetPos()) return;
			var pieces = count == 0 ? null : new HashSet<int>();
			for (int i = 0; i < count; i++) pieces.Add(packet.ReadInt());
			bool ok = packet.GetPos() == packet.Size() && Allowed(peer.m_uid, action, point, radius, id, source,
				prefab, PeerSession.IsAdmin(peer), pieces, extents);
			if (action == PlanAction.Automation) return;
			var result = NetworkProtocol.CreatePacket();
			result.Write(token);
			result.Write(ok);
			rpc.Invoke(NetworkProtocol.PlanReply, result);
		}
		catch (Exception e) { AllInOne.AllInOnePlugin.Log.LogWarning(Loc.T("PlanAuthority.Invalid_blueprint_request") + e.Message); }
	}

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		if (!Ready || ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc || waiting == 0 ||
			packet == null || packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != waiting) return;
		var apply = commit;
		waiting = 0;
		commit = null;
		if (packet.ReadBool() && Time.unscaledTime <= deadline) apply?.Invoke();
		else Notice(Loc.T("PlanAuthority.Server_denied_blueprint_construction_Check_permissions_range"));
	}

	private static bool Allowed(long sender, PlanAction action, Vector3 point, float radius,
		ZDOID id, ZDOID source, string name, bool admin, HashSet<int> pieces, Vector3 extents)
	{
		if (action == PlanAction.Automation)
		{
			var totem = ZDOMan.instance.GetZDO(source);
			var plan = ZDOMan.instance.GetZDO(id);
			if (totem == null || !totem.IsValid() || totem.GetOwner() != sender ||
				totem.GetPrefab() != PlanTotemPrefab.PlanTotemPieceName.GetStableHashCode() ||
				!totem.GetBool(AllInOne.SaveKeys.PlanEnabled, true) || !IsPlan(plan, false)) return false;
			var delta = totem.GetPosition() - plan.GetPosition();
			delta.y = 0;
			return delta.magnitude <= Config.RadiusConfig.Value &&
				WorldAccess.CanChange(plan, totem.GetLong(ZDOVars.s_creator)) && Assign(plan, sender);
		}
		if (!WorldAccess.PlayerFor(sender, out var player, out var position)) return false;
		if (action is PlanAction.AreaPaste or (PlanAction.AreaPaste | PlanAction.Terrain))
		{
			if (!AllInOne.Blueprint.CanPaste(admin, (action & PlanAction.Terrain) != 0) ||
				radius != AllInOne.AllInOnePlugin.BlueprintRadius.Value || pieces == null || pieces.Count == 0 ||
				!AllInOne.Blueprint.Fits(extents, radius, AllInOne.AllInOnePlugin.BlueprintUp.Value,
					AllInOne.AllInOnePlugin.BlueprintDown.Value) ||
				!WorldAccess.Within(position, point, 6f) || !AllInOne.PlacementRules.CanChange(point, player, radius)) return false;
			foreach (int hash in pieces)
			{
				var prefab = ZNetScene.instance.GetPrefab(hash);
				if (!prefab || !prefab.GetComponent<Piece>() || !Allows(prefab, admin)) return false;
			}
			return true;
		}
		if (action is PlanAction.AddExclusion or PlanAction.RemoveExclusion)
		{
			if (!admin || string.IsNullOrWhiteSpace(name) || name.IndexOfAny(new[] { ',', '\r', '\n' }) >= 0) return false;
			if (action == PlanAction.AddExclusion && !ZNetScene.instance.GetPrefab(name)?.GetComponent<Piece>()) return false;
			PlanBlacklist.Change(name, action == PlanAction.AddExclusion);
			return true;
		}
		if (action is PlanAction.Plan or PlanAction.Totem or PlanAction.Marker or (PlanAction.Plan | PlanAction.Free))
		{
			var zdo = ZDOMan.instance.GetZDO(id);
			if (zdo == null || !zdo.IsValid() || Vector3.Distance(zdo.GetPosition(), position) > 8f ||
				!WorldAccess.CanChange(zdo, player)) return false;
			bool valid = action switch
			{
				PlanAction.Totem => zdo.GetPrefab() == PlanTotemPrefab.PlanTotemPieceName.GetStableHashCode(),
				PlanAction.Marker => zdo.GetPrefab() == BlueprintAssets.PieceTerrainModInstanceName.GetStableHashCode()
					&& (admin || Config.AllowBlueprintRune.Value && Config.AllowTerrainmodConfig.Value),
				_ => IsPlan(zdo, admin) && (action == PlanAction.Plan || admin)
			};
			return valid && Assign(zdo, sender);
		}
		if (action == PlanAction.Hammer)
		{
			if (!PlanDB.Instance.FindOriginalByPrefabName(name, out var original) ||
				!Allows(original.gameObject, admin)) return false;
		}
		else if ((action & PlanAction.Rune) == 0 ||
			(action & ~(PlanAction.Rune | PlanAction.Admin | PlanAction.Terrain | PlanAction.Direct)) != 0 ||
			!admin && (!Config.AllowBlueprintRune.Value || (action & PlanAction.Admin) != 0 ||
			(action & PlanAction.Terrain) != 0 && !Config.AllowTerrainmodConfig.Value ||
			(action & PlanAction.Direct) != 0 && !Config.AllowDirectBuildConfig.Value)) return false;
		if (pieces != null)
			foreach (int hash in pieces)
				if (!Allows(ZNetScene.instance.GetPrefab(hash), admin)) return false;
		float reach = AllInOne.PlacementRules.Enabled ? Config.RayDistanceConfig.Value : 5f;
		return Vector3.Distance(position, point) <= reach + 2f &&
			AllInOne.PlacementRules.CanChange(point, player, radius);
	}

	internal static bool Allows(GameObject prefab, bool admin) =>
		prefab && (admin || !PlanBlacklist.Excluded(prefab.name)) && global::BuildingPieces.PieceCatalog.AllowsBlueprint(prefab, admin);

	private static bool IsPlan(ZDO zdo, bool admin)
	{
		if (zdo == null || !zdo.IsValid()) return false;
		var prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		return prefab && prefab.TryGetComponent<PlanPiece>(out var plan) && plan.originalPiece && Allows(plan.originalPiece.gameObject, admin);
	}

	private static bool Assign(ZDO zdo, long sender)
	{
		float now = Time.unscaledTime;
		if (Leases.Entries.TryGetValue(zdo.m_uid, out var lease) && lease.Owner != sender && lease.Until > now) return false;
		if (Leases.Entries.Count > 128) Leases.Sweep(now);
		Leases.Entries[zdo.m_uid] = (sender, now + 2f);
		if (zdo.GetOwner() != sender) zdo.SetOwner(sender);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return true;
	}
}
