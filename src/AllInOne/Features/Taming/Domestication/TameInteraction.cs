using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Domestication;

// A server grant reserves just one animal and hands ownership to the inventory owner.
// Recheck the exact creature, state and stacks together on the Unity thread before spending.
[HarmonyPatch(typeof(Tameable), nameof(Tameable.UseItem))]
internal static class TameInteraction
{
	private sealed class Intent
	{
		internal int Token, Count;
		internal string Item;
		internal Tameable Target;
		internal Player Player;
		internal float Deadline;
		internal bool Feed, Approved;
	}
	private static Intent pending;
	private static int next;
	private static readonly Dictionary<ZRpc,int> connections = new();
	private static readonly Dictionary<ZDOID,float> reserved = new();
	private static float nextCheck;

	internal static bool TryReserve(ZDOID id)
	{
		if (reserved.TryGetValue(id, out var until) && until > Time.unscaledTime) return false;
		reserved[id] = Time.unscaledTime + 5;
		return true;
	}

	internal static void Reset()
	{
		nextCheck = 0;
		pending = null;
		connections.Clear();
		reserved.Clear();
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (Time.unscaledTime >= nextCheck)
		{
			nextCheck = Time.unscaledTime + .5f;
			foreach (var key in reserved.Where(x => x.Value <= Time.unscaledTime).Select(x => x.Key).ToList())
				reserved.Remove(key);
			foreach (var key in connections.Keys.Where(rpc => !rpc.IsConnected()).ToList()) connections.Remove(key);
			foreach (var peer in net.GetPeers())
			{
				var rpc = peer.m_rpc;
				if (rpc == null || !peer.IsReady() || connections.ContainsKey(rpc)) continue;
				connections.Add(rpc,0);
				if (net.IsServer()) rpc.Register<ZPackage>(NetworkProtocol.TameRequest, Request);
				else if (peer.m_server) rpc.Register<ZPackage>(NetworkProtocol.TameReply, Reply);
			}
		}
		if (pending == null) return;
		if (Time.unscaledTime >= pending.Deadline)
		{
			if (pending.Player) pending.Player.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.Taming_timed_out_No_items_consumed"));
			pending = null;
		}
		else if (pending.Approved) Commit();
	}

	private static bool Prefix(Tameable __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
	{
		if (!TameModule.Active || Settings.Dedicated || !user || user != Player.m_localPlayer ||
			!__instance.m_nview || !__instance.m_nview.IsValid() || !item?.m_dropPrefab) return true;
		string id = item.m_dropPrefab.name;
		bool feed = __instance.IsTamed();
		int count = Cost(__instance.gameObject,id,feed);
		if (count == 0) return true;
		__result = true;
		if (pending != null) return false;
		if (feed && !__instance.IsHungry())
		{
			user.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.This_creature_is_not_hungry"));
			return false;
		}
		if (Stacks(user,id).Sum(s => s.m_stack) < count)
		{
			user.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.Not_enough_Need", item.m_shared.m_name, count));
			return false;
		}
		var request = new Intent {
			Token = ++next, Count = count, Item = id, Target = __instance, Player = (Player)user,
			Deadline = Time.unscaledTime + 4, Feed = feed
		};
		var animal = __instance.m_nview.GetZDO();
		if (ZNet.instance.IsServer())
		{
			if (!Grant(ZNet.GetUID(),user.m_nview.GetZDO(),animal,id,feed,count))
			{
				user.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.Conditions_unmet_or_another_player_is_interacting"));
				return false;
			}
			pending = request;
			request.Approved = true;
			Commit();
		}
		else
		{
			var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
			if (rpc == null || !connections.ContainsKey(rpc))
			{
				user.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.Waiting_for_server_taming_rules"));
				return false;
			}
			pending = request;
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(request.Token);
			packet.Write(animal.m_uid);
			packet.Write(id);
			packet.Write(feed);
			packet.Write(count);
			rpc.Invoke(NetworkProtocol.TameRequest,packet);
		}
		return false;
	}

	private static IEnumerable<ItemDrop.ItemData> Stacks(Humanoid user, string id) =>
		user.GetInventory().GetAllItems().Where(s => s.m_dropPrefab && s.m_dropPrefab.name == id && s.m_stack > 0 && !s.m_equipped);

	private static int Cost(GameObject target, string item, bool feed)
	{
		if (!target || !TameModule.Rules.TryGetValue(Utils.GetPrefabName(target.name),out var rule) || rule.removeTameable) return 0;
		if (!feed) return rule.Trades.TryGetValue(item,out int count) ? count : 0;
		return TameModule.canHandFeed.Value && rule.Foods.Contains(item) && target.TryGetComponent<MonsterAI>(out var ai) &&
			ai.m_consumeItems.Any(i => i && i.name == item) ? 1 : 0;
	}

	private static bool InReach(ZDO player, ZDO animal)
	{
		float distance = TameModule.useTamingTool.Value && player.GetInt(ZDOVars.s_rightItem) == "LMTY_TamingTool".GetStableHashCode()
			? TameModule.increasedInteractDistance.Value : 3.5f;
		return Vector3.Distance(player.GetPosition(),animal.GetPosition()) <= distance + 1 &&
			WardAccess.Allows(animal.GetPosition(),player.GetLong(ZDOVars.s_playerID));
	}

	private static bool Grant(long sender, ZDO player, ZDO animal, string item, bool feed, int count)
	{
		if (player == null || player.GetOwner() != sender || !player.IsValid() || !TameModule.CanEat(animal) ||
			animal.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
			animal.GetBool(ZDOVars.s_tamed) != feed || !InReach(player,animal) || count < 1 ||
			!PortalList.PortalPermissions.PlayerFor(sender, out var id, out _, out _) ||
			!PortalList.PortalPermissions.CanChange(animal, id)) return false;
		var prefab = ZNetScene.instance.GetPrefab(animal.GetPrefab());
		if (Cost(prefab,item,feed) != count) return false;
		if (feed && (ZNet.instance.GetTime().Ticks - animal.GetLong(ZDOVars.s_tameLastFeeding)) /
			(double)TimeSpan.TicksPerSecond < TameModule.FedDuration(prefab,true)) return false;
		if (!TryReserve(animal.m_uid)) return false;
		if (animal.GetOwner() != sender) animal.SetOwner(sender);
		if (sender != ZNet.GetUID()) ZDOMan.instance.ForceSendZDO(sender,animal.m_uid);
		return true;
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (!TameModule.Active || !ZNet.instance.IsServer() || packet == null || packet.Size() > 256 ||
			!connections.TryGetValue(rpc,out int last)) return;
		try
		{
			var peer = ZNet.instance.GetPeer(rpc);
			if (peer == null || !peer.IsReady() || !NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			if (token <= last) return;
			connections[rpc] = token;
			var target = ZDOMan.instance.GetZDO(packet.ReadZDOID());
			string item = packet.ReadString();
			bool feed = packet.ReadBool();
			int count = packet.ReadInt();
			var response = NetworkProtocol.CreatePacket();
			response.Write(token);
			response.Write(packet.Size() == packet.GetPos() && Grant(peer.m_uid,ZDOMan.instance.GetZDO(peer.m_characterID),target,item,feed,count));
			rpc.Invoke(NetworkProtocol.TameReply,response);
		}
		catch (Exception e) { DBG.blogWarning(Loc.T("TameInteraction.Invalid_taming_request") + e.Message); }
	}

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		if (!TameModule.Active || ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			pending == null || packet == null || packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet) ||
			packet.ReadInt() != pending.Token) return;
		if (packet.ReadBool()) pending.Approved = true;
		else
		{
			if (pending.Player) pending.Player.Message(MessageHud.MessageType.Center,Loc.T("TameInteraction.Server_denied_taming_Check_permissions_distance_and"));
			pending = null;
		}
	}

	private static void Commit()
	{
		var op = pending;
		var target = op.Target;
		var user = op.Player;
		if (!target || !target.m_nview || !target.m_nview.IsValid() || !user || user != Player.m_localPlayer ||
			user.IsDead() || !user.m_nview.IsValid() || !user.m_nview.IsOwner()) { pending = null; return; }
		if (!target.m_nview.IsOwner()) return;
		pending = null;
		var animal = target.m_nview.GetZDO();
		if (!TameModule.CanEat(animal) || !InReach(user.m_nview.GetZDO(),animal) ||
			target.m_character.IsDead() || target.IsTamed() != op.Feed || (op.Feed && !target.IsHungry()) ||
			Cost(target.gameObject,op.Item,op.Feed) != op.Count) return;
		var stacks = Stacks(user,op.Item).ToList();
		if (stacks.Sum(s => s.m_stack) < op.Count) return;
		if (op.Feed)
		{
			if (!target.TryGetComponent<MonsterAI>(out var ai) || ai.m_onConsumedItem == null) return;
			ai.m_onConsumedItem(null);
		}
		else target.Tame();
		if (op.Feed ? target.IsHungry() : !target.IsTamed()) return;
		int needed = op.Count;
		foreach (var stack in stacks)
		{
			int take = Math.Min(needed,stack.m_stack);
			user.GetInventory().RemoveItem(stack,take);
			needed -= take;
			if (needed == 0) break;
		}
		user.Message(MessageHud.MessageType.Center, op.Feed ? Loc.T("TameInteraction.Fed") : Loc.T("TameInteraction.Recruited"));
	}
}
