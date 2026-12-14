using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Linq;
using AllInOne;
using AllInOne.PortalList;
using HarmonyLib;
using UnityEngine;

namespace MyLittleUI.Network;

// The server authorizes one held interaction. Inventory mutations stay in the
// game's native methods. Only the current container owner may edit a name.
[HarmonyPatch]
internal static class InteractionAuthority
{
	internal enum Operation : byte { Rename, Repair, Fuel }

	private sealed class Connection { internal int Sequence; }
	private static readonly ConditionalWeakTable<ZRpc, Connection> Sequences = new();
	private static int serial, waiting, lastPermit;
	private static bool granted;

	[HarmonyPatch(typeof(ZNet), "OnNewConnection"), HarmonyPostfix]
	private static void Connect(ZNet __instance, ZNetPeer peer)
	{
		var rpc = peer.m_rpc;
		if (__instance.IsServer())
		{
			Sequences.Add(rpc, new Connection());
			rpc.Register<ZPackage>(NetworkProtocol.LittleAction, Receive);
		}
		else
		{
			rpc.Register<ZPackage>(NetworkProtocol.LittleReply, Reply);
			rpc.Register<ZPackage>(NetworkProtocol.LittleRename, ApplyName);
		}
	}

	[HarmonyPatch(typeof(ZNet), "Shutdown"), HarmonyPrefix]
	private static void Clear()
	{
		waiting = lastPermit = 0;
		granted = false;
		if (AllInOne.Settings.Dedicated) return;
		MyLittleUI.ZInput_GetBoundKeyString_NonlocalizedButtons.OnChange();
		StationRepair.StopWorker();
		HoldToFuel.StopWorker();
		ChestHoverText.textInputForContainer = null;
		ChestHoverText.ResetHoverCache();
		ChatItemLinks.ResetLinks();
	}

	private static void Notify(string text)
	{
		if (!AllInOne.Settings.Dedicated && Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	internal static void Rename(Container box, string before, string after)
	{
		if (!box || before == after) return;
		if (!ValidName(after)) { Notify(Loc.T("InteractionAuthority.Chest_names_allow_up_to_32_characters")); return; }
		Request(box.m_nview, Operation.Rename, before, after);
	}

	internal static IEnumerator Authorize(Component target, Operation operation, Action<bool> complete)
	{
		var view = target ? target.GetComponentInParent<ZNetView>() : null;
		int token = Request(view, operation, "", "");
		float until = Time.unscaledTime + 4f;
		while (token != 0 && token == waiting && !granted && Time.unscaledTime < until)
			yield return null;
		bool ok = token != 0 && token == waiting && granted && view && view.IsValid();
		if (waiting == token) waiting = 0;
		if (Time.unscaledTime >= until) Notify(Loc.T("InteractionAuthority.Authorization_timed_out_Check_the_connection"));
		complete(ok);
	}

	private static int Request(ZNetView view, Operation operation, string before, string after)
	{
		var net = ZNet.instance;
		if (!MyLittleUI.Enabled || !view || !view.IsValid() || !net || !Player.m_localPlayer ||
			Player.m_localPlayer.IsDead() || !Player.m_localPlayer.IsOwner())
		{
			Notify(Loc.T("InteractionAuthority.Action_skipped_Check_server_rules_and_target"));
			return 0;
		}
		var zdo = view.GetZDO();
		int token = waiting = ++serial;
		granted = false;
		if (net.IsServer())
		{
			Result(token, Approve(ZNet.GetUID(), operation, zdo, before, after));
			return token;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected())
		{
			Notify(Loc.T("InteractionAuthority.Server_connection_not_ready"));
			return 0;
		}
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(token);
		packet.Write((byte)operation);
		packet.Write(zdo.m_uid);
		packet.Write(before);
		packet.Write(after);
		rpc.Invoke(NetworkProtocol.LittleAction, packet);
		return token;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !net.IsServer() || packet == null || packet.Size() > 512 ||
			!Sequences.TryGetValue(rpc, out var connection)) return;
		var peer = net.GetPeer(rpc);
		if (peer == null || !peer.IsReady()) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			if (token <= connection.Sequence) return;
			connection.Sequence = token;
			var operation = (Operation)packet.ReadByte();
			var target = ZDOMan.instance?.GetZDO(packet.ReadZDOID());
			string before = packet.ReadString(), after = packet.ReadString();
			bool allowed = packet.GetPos() == packet.Size() && Approve(peer.m_uid, operation, target, before, after);
			var answer = NetworkProtocol.CreatePacket();
			answer.Write(token);
			answer.Write(allowed);
			rpc.Invoke(NetworkProtocol.LittleReply, answer);
		}
		catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("InteractionAuthority.Invalid_Little_UI_request") + e.Message); }
	}

	private static bool Approve(long sender, Operation operation, ZDO target, string before, string after)
	{
		if (!MyLittleUI.Enabled || !ZNetScene.instance || target == null || !target.IsValid() ||
			!PortalPermissions.PlayerFor(sender, out long player, out var pos, out _)) return false;
		var prefab = ZNetScene.instance.GetPrefab(target.GetPrefab());
		if (!prefab || prefab.GetComponent<Player>()) return false;
		var point = target.GetPosition();
		if (operation == Operation.Rename)
		{
			var chest = prefab.GetComponentInChildren<Container>(true);
			if (!MyLittleUI.chestCustomName.Value || !chest || prefab.name == "piece_plan_totem" ||
				!ValidName(after) || before != target.GetString(ZDOVars.s_text) ||
				chest.m_privacy != Container.PrivacySetting.Public &&
					(chest.m_privacy != Container.PrivacySetting.Private || target.GetLong(ZDOVars.s_creator) != player))
				return false;
			point += target.GetRotation() * (chest.transform.position - prefab.transform.position);
			if (!(Vector3.Distance(pos, point) <= 6f + Mathf.Max(0, chest.m_hoverOffset)) ||
				chest.m_checkGuardStone && !PortalPermissions.CanChange(point, player)) return false;
			if (target.IsOwner()) return Commit(target, player, before, after);
			var owner = ZNet.instance.GetPeer(target.GetOwner());
			if (owner == null || !owner.IsReady() || owner.m_rpc == null) return false;
			var edit = NetworkProtocol.CreatePacket();
			edit.Write(++serial);
			edit.Write(target.m_uid);
			edit.Write((int)target.OwnerRevision);
			edit.Write(player);
			edit.Write(before);
			edit.Write(after);
			owner.m_rpc.Invoke(NetworkProtocol.LittleRename, edit);
			return true;
		}
		if (!(Vector3.Distance(pos, point) <= 6f) || !PortalPermissions.CanChange(point, player)) return false;
		if (operation == Operation.Repair)
			return MyLittleUI.inventoryEnableRepairOnHold.Value && MyLittleUI.hoverHoldToMassRepair.Value &&
				prefab.GetComponentInChildren<CraftingStation>(true)?.m_canRepair == true;
		return operation == Operation.Fuel && MyLittleUI.hoverSmelterHoldToAddSeveral.Value &&
			prefab.GetComponentInChildren<Smelter>(true);
	}

	private static bool ValidName(string name) => name != null && name.Length <= 32 &&
		!name.Any(char.IsControl) && name.IndexOf('<') < 0 && name.IndexOf('>') < 0;

	private static bool Commit(ZDO target, long player, string before, string after)
	{
		if (!MyLittleUI.Enabled || !MyLittleUI.chestCustomName.Value || !target.IsValid() ||
			!target.IsOwner() || before != target.GetString(ZDOVars.s_text) || !ValidName(after)) return false;
		var instance = ZNetScene.instance.FindInstance(target.m_uid);
		var box = instance ? instance.GetComponentInChildren<Container>(true) : null;
		if (box && (!box.m_nview || box.m_nview.GetZDO() != target || !box.CheckAccess(player) ||
			box.m_checkGuardStone && !WardAccess.Allows(box.transform.position, player))) return false;
		target.Set(ZDOVars.s_text, after);
		ZDOMan.instance.ForceSendZDO(target.m_uid);
		return true;
	}

	private static void ApplyName(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || packet == null ||
			packet.Size() > 512 || !NetworkProtocol.TryReadHeader(packet)) return;
		int token = packet.ReadInt();
		if (token <= lastPermit) return;
		lastPermit = token;
		var record = ZDOMan.instance?.GetZDO(packet.ReadZDOID());
		if (record == null || record.OwnerRevision != packet.ReadInt()) return;
		Commit(record, packet.ReadLong(), packet.ReadString(), packet.ReadString());
	}

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (net && !net.IsServer() && net.GetServerPeer()?.m_rpc == rpc &&
			packet?.Size() == 9 && NetworkProtocol.TryReadHeader(packet))
			Result(packet.ReadInt(), packet.ReadBool());
	}

	private static void Result(int token, bool allowed)
	{
		if (token != waiting) return;
		if (allowed) granted = true;
		else
		{
			waiting = 0;
			Notify(Loc.T("InteractionAuthority.Server_denied_the_action_Check_distance_permissions"));
		}
	}
}
