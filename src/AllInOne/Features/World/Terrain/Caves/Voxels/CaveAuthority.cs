using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Digging;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

// Authorize the gesture on the authenticated connection. Run the original swing
// only after approval, so rejected digs do not roll drops or add durability costs.
// The normal writer is the local TerrainComp owner. For a shared tile, only the
// server may forward a validated write to the current owner.
internal static partial class VoxelWorld
{
	private enum Intent : byte { Swing, Grade, Console, Restore, Clear, Spot }

	private sealed class Channel
	{
		internal readonly RequestSequence Requests = new();
		internal readonly PendingRequests<int, Grant> Grants;

		public Channel() => Grants = new((key, grant, now) =>
			key <= Requests.Last - 32 || grant.Until < now);

		internal float NextSwing;
	}

	private sealed class Pending
	{
		internal Action Resume;
		internal Player Player;
		internal float Until;
	}

	private static readonly PeerChannel<Channel> Channels = new(NetworkProtocol.CaveIntent, Request,
		NetworkProtocol.CavePermit, Permit, NetworkProtocol.CaveCommit, Forward, NetworkProtocol.CaveApply, Apply);
	private static readonly PendingRequests<int, Pending> Waiting = new(static (_, entry, now) => entry.Until < now);
	private static readonly RequestSequence Intents = new(), Dispatches = new(), Received = new();
	private static bool replay;
	private static float nextSweep;

	internal static void ResetNetwork()
	{
		Channels.Clear();
		Waiting.Entries.Clear();
		InFlight.Entries.Clear();
		Received.Reset();
		activeGrant = 0;
		replay = false;
		nextSweep = 0;
	}

	internal static void PollNetwork()
	{
		Channels.Activate();
		if (Waiting.Entries.Count == 0 && InFlight.Entries.Count == 0) return;
		float now = Time.unscaledTime;
		if (now < nextSweep) return;
		nextSweep = now + .25f;
		if (Waiting.Sweep(now) > 0) Denied();
		InFlight.Sweep(now);
	}

	private static void Denied()
	{
		if (!Settings.Dedicated && Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("TerrainAuthority.Server_denied_terrain_changes_Check_range_tool"));
	}

	private static bool Submit(Intent intent, CarveOp op, Action resume)
	{
		var rpc = ZNet.instance?.GetServerPeer()?.m_rpc;
		if (rpc == null || !Settings.Ready || !Channels.ContainsKey(rpc) || Waiting.Entries.Count >= 32 ||
			!Player.m_localPlayer || !Intents.TryIssue(out int nonce))
		{
			Denied();
			return false;
		}
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(nonce);
		packet.Write((byte)intent);
		op.Write(packet);
		Waiting.Entries[nonce] = new Pending { Resume = resume, Until = Time.unscaledTime + 4f, Player = Player.m_localPlayer };
		rpc.Invoke(NetworkProtocol.CaveIntent, packet);
		return true;
	}

	internal static bool PermitSwing(Vector3 hit, GameObject prefab, Character actor, float noise,
		ItemDrop.ItemData weapon, ItemDrop.ItemData ammo, bool randomRotation, Vector3? direction)
	{
		if (replay || !ZNet.instance || ZNet.instance.IsServer()) return true;
		var profile = ToolLimits.Swing(weapon);
		var op = BuildCarveOp(hit, profile, direction, ToolLimits.Depth(weapon));
		Submit(Intent.Swing, op, () =>
		{
			if (!CaveSettings.DiggingEnabled || !prefab || !actor || Player.m_localPlayer != actor ||
				!ReferenceEquals(Player.m_localPlayer.GetRightItem(), weapon) || !profile.Equals(ToolLimits.Swing(weapon))) return;
			Attack.SpawnOnHitTerrain(hit, prefab, actor, noise, weapon, ammo, randomRotation);
		});
		return false;
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (!ZNet.instance.IsServer() || !Channels.TryGetValue(rpc, out var state) || !NetworkProtocol.TryReadHeader(packet) ||
			packet.Size() < 43 || packet.Size() > 59) return;
		int id = packet.ReadInt();
		if (!state.Requests.TryAccept(id)) return;
		var intent = (Intent)packet.ReadByte();
		if (!ReadOp(packet, out var op)) return;
		var peer = PeerSession.GetClient(rpc);
		bool ok = (intent != Intent.Swing || Time.unscaledTime >= state.NextSwing) && Allowed(peer, intent, op);
		if (ok)
		{
			if (intent == Intent.Swing) state.NextSwing = Time.unscaledTime + .1f;
			state.Grants.Entries[id] = new Grant { Kind = intent, Operation = op, Actor = peer.m_characterID, Until = Time.unscaledTime + 5f };
			if (state.Grants.Entries.Count > 32) state.Grants.Sweep(Time.unscaledTime);
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(ok);
		rpc.Invoke(NetworkProtocol.CavePermit, reply);
	}

	private static bool ReadOp(ZPackage packet, out CarveOp op)
	{
		op = default;
		if (packet.Size() - packet.GetPos() < 34) return false;
		try { op = CarveOp.Read(packet); }
		catch (System.IO.EndOfStreamException) { return false; }
		return packet.GetPos() == packet.Size() && op.Shape <= 2 && op.Type <= (byte)VoxelOpType.Raise &&
			WorldRange.Finite(op.Radius, op.Depth, op.Power) && op.Radius > 0f &&
			WorldRange.Finite(op.Direction.x, op.Direction.y, op.Direction.z) &&
			(WorldRange.Finite(op.FloorHeight) || float.IsNegativeInfinity(op.FloorHeight));
	}

	private static bool Allowed(ZNetPeer peer, Intent intent, CarveOp op)
	{
		if (!CaveSettings.DiggingEnabled || !WorldAccess.RemotePlayer(peer, out long actor, out Vector3 position, out var player)) return false;
		bool admin = intent is Intent.Console or Intent.Restore or Intent.Clear;
		if (admin && !PeerSession.IsAdmin(peer)) return false;
		float reach = admin ? 105f : intent == Intent.Swing ? 12f : PlacementRules.Reach(10f);
		if (!WorldAccess.Within(position, op.Point, reach) || op.Radius > 64f ||
			!PlacementRules.CanChange(op.Point, actor, op.Radius)) return false;
		if (admin)
			return intent switch
			{
				Intent.Clear => op.Radius == 32f,
				Intent.Restore => op.Radius <= 64f,
				_ => !op.IsBox && op.Radius <= 8f
			};
		var item = ObjectDB.instance?.GetItemPrefab(player.GetInt(ZDOVars.s_rightItem))?.GetComponent<ItemDrop>()?.m_itemData;
		if (item?.m_shared == null) return false;
		if (intent == Intent.Spot)
			return CaveSettings.RemoveModsClearsCaves.IsOn() && op.Radius <= 6f && item.m_shared.m_buildPieces;
		if (intent == Intent.Grade)
			return op.IsPlane && !op.IsBox && op.Radius <= 6f && op.Power >= 0 && op.Power <= 8 &&
				Math.Abs(op.Depth) <= 8f && op.FloorHeight == op.GradeFloor(VoxelZone.VerticalSpacing) &&
				item.m_shared.m_buildPieces;
		if (intent != Intent.Swing || !op.IsCarve || op.IsBox || !DigSettings.IsDigTool(item)) return false;
		float depth = Mathf.Min(CaveSettings.CaveDepth.Value, ToolLimits.Depth(item));
		if (!WorldRange.Finite(op.FloorHeight) || op.Point.y + op.Reach + .5f < op.FloorHeight) return false;
		if (Heightmap.GetHeight(op.Point, out var ground) && op.FloorHeight < ground - Mathf.Max(1f, depth) - .25f) return false;
		if (op.Type == (byte)VoxelOpType.Scoop && Mathf.Abs(op.Direction.sqrMagnitude - 1f) > .01f) return false;
		var profile = ToolLimits.Clamp(DigProfile.FromConfig, ToolLimits.Radius(item));
		if (DigSettings.CustomizationAllowed)
		{
			if (op.Radius > Mathf.Min(DigSettings.MaxRadius, ToolLimits.Radius(item))) return false;
		}
		else if (!Mathf.Approximately(op.Radius, profile.Radius) || op.Shape != ShapeOf(profile.Shape) ||
			(op.Type == (byte)VoxelOpType.Scoop) != (profile.Mode == CaveSettings.DigStyle.Gradual)) return false;
		return op.Type != (byte)VoxelOpType.Scoop || Mathf.Approximately(op.Depth, Mathf.Clamp(CaveSettings.DigDepthPerHit.Value, .25f, 2f));
	}

	private static void Permit(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || rpc != ZNet.instance.GetServerPeer()?.m_rpc || !NetworkProtocol.TryReadHeader(packet) ||
			packet.Size() != 9) return;
		var id = packet.ReadInt();
		if (!Waiting.TryTake(id, out var pending)) return;
		if (!packet.ReadBool() || !pending.Player || pending.Player != Player.m_localPlayer ||
			pending.Player.IsDead() || pending.Until < Time.unscaledTime) { Denied(); return; }
		try { activeGrant = id; replay = true; pending.Resume(); }
		finally { activeGrant = 0; replay = false; }
	}
}
