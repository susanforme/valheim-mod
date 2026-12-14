using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AllInOne.Domestication;
using AllInOne.PortalList;
using UnityEngine;

namespace AllInOne.Pantry;

// Requests arrive on the connected peer's ZRpc. No player ID, item count or permission
// flag from the client is used. A reply only permits the corresponding pending meal.
internal static class PantryAuthority
{
	private sealed class Connection { internal int Last; }
	private static readonly ConditionalWeakTable<ZRpc, Connection> Connections = new();
	private static readonly Dictionary<ZDOID, float> LastGrant = new();
	private static readonly List<ZDOID> Expired = new();
	private static float registerAt, cleanupAt;

	internal static void Tick()
	{
		if (Time.unscaledTime < registerAt) return;
		registerAt = Time.unscaledTime + 0.5f;
		var net = ZNet.instance;
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || (!net.IsServer() && !peer.m_server) ||
				Connections.TryGetValue(rpc, out _)) continue;
			Connections.Add(rpc, new Connection());
			rpc.Register<ZPackage>(NetworkProtocol.PantryFeed, Receive);
		}
		if (Time.unscaledTime < cleanupAt) return;
		cleanupAt = Time.unscaledTime + 30f;
		foreach (var pair in LastGrant) if (!Reserved(pair.Value)) Expired.Add(pair.Key);
		foreach (var id in Expired) LastGrant.Remove(id);
		Expired.Clear();
	}

	internal static void Clear()
	{
		LastGrant.Clear();
		Expired.Clear();
		registerAt = cleanupAt = 0;
	}

	internal static bool Request(ZDOID animal, ZDOID chest, int food, int token)
	{
		var net = ZNet.instance;
		if (net.IsServer())
		{
			PantryModule.Reply(animal, token, Grant(ZNet.GetUID(), animal, chest, food));
			return false;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !Connections.TryGetValue(rpc, out _)) return false;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(token);
		packet.Write(animal);
		packet.Write(chest);
		packet.Write(food);
		rpc.Invoke(NetworkProtocol.PantryFeed, packet);
		return true;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !PantryModule.Ready || !Connections.TryGetValue(rpc, out var connection) ||
			packet == null || packet.Size() > 64) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			var animal = packet.ReadZDOID();
			if (!net.IsServer())
			{
				if (net.GetServerPeer()?.m_rpc != rpc) return;
				bool approved = packet.ReadBool();
				if (packet.GetPos() == packet.Size()) PantryModule.Reply(animal, token, approved);
				return;
			}
			var peer = net.GetPeer(rpc);
			if (peer == null || !peer.IsReady() || token <= connection.Last) return;
			var chest = packet.ReadZDOID();
			int food = packet.ReadInt();
			if (packet.GetPos() != packet.Size()) return;
			connection.Last = token;
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(token);
			reply.Write(animal);
			reply.Write(Grant(peer.m_uid, animal, chest, food));
			rpc.Invoke(NetworkProtocol.PantryFeed, reply);
		}
		catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("PantryAuthority.Automatic_feeding_request_failed") + e.Message); }
	}

	// A pending permit is valid for four seconds. Keep a short guard across ownership
	// changes even when an administrator reduces the configured interval mid-flight.
	private static bool Reserved(float last) =>
		Time.unscaledTime - last < Mathf.Max(5f, PantryModule.Cooldown.Value);

	private static bool Grant(long sender, ZDOID animalId, ZDOID chestId, int food)
	{
		if (!PantryModule.Ready || !ZNet.instance.IsServer() || animalId.IsNone() || chestId.IsNone() ||
			LastGrant.TryGetValue(animalId, out float previous) && Reserved(previous)) return false;
		var animal = ZDOMan.instance.GetZDO(animalId);
		var chest = ZDOMan.instance.GetZDO(chestId);
		if (animal == null || !animal.IsValid() || animal.GetOwner() != sender ||
			chest == null || !chest.IsValid() || chest.GetOwner() != sender ||
			animal.GetFloat(ZDOVars.s_health, 1f) <= 0 || !PantryModule.Allowed(animal) ||
			chest.GetLong(ZDOVars.s_creator) == 0 || chest.GetInt(ZDOVars.s_inUse) != 0 ||
			!(Vector3.Distance(chest.GetPosition(), animal.GetPosition()) <= PantryModule.Radius.Value)) return false;

		var species = ZNetScene.instance.GetPrefab(animal.GetPrefab());
		var prefab = ZNetScene.instance.GetPrefab(chest.GetPrefab());
		if (!species || !species.TryGetComponent(out MonsterAI ai) ||
			!prefab || !prefab.TryGetComponent(out Container box) || !PantryModule.ChestType(box)) return false;
		float duration = TameModule.FedDuration(species, animal.GetBool(ZDOVars.s_tamed));
		long last = animal.GetLong(ZDOVars.s_tameLastFeeding);
		if (duration <= 0 || last < 0 || last > DateTime.MaxValue.Ticks ||
			!((ZNet.instance.GetTime() - new DateTime(last)).TotalSeconds > duration)) return false;

		// Server-owned AI has no player identity and may only use public, unwarded chests.
		long player = 0;
		if (!(Settings.Dedicated && sender == ZNet.GetUID()) &&
			!PortalPermissions.PlayerFor(sender, out player, out _, out _)) return false;
		if (box.m_privacy != Container.PrivacySetting.Public &&
			(box.m_privacy != Container.PrivacySetting.Private || chest.GetLong(ZDOVars.s_creator) != player)) return false;
		if (!PortalPermissions.CanChange(chest, player) || !PortalPermissions.CanChange(animal, player)) return false;

		// Dedicated servers don't necessarily have live objects for the sender's zone.
		// Read the serialized inventory directly, never save this copy to the world.
		var bytes = chest.GetByteArray(ZDOVars.s_items);
		if (bytes == null || bytes.Length == 0) return false;
		// Temporary inventories resolve the item prefabs without spawning every item in
		// the box. Supply their shared data for the same food and reserve checks as the AI.
		var inventory = new Inventory(true);
		inventory.Load(new ZPackage(bytes));
		foreach (var stack in inventory.GetAllItems())
		{
			if (!stack.m_dropPrefab || !stack.m_dropPrefab.TryGetComponent(out ItemDrop drop)) return false;
			stack.m_shared = drop.m_itemData.m_shared;
		}
		var item = PantryModule.SelectFood(ai, inventory);
		if (item == null || item.m_dropPrefab.name.GetStableHashCode() != food ||
			!TameInteraction.TryReserve(animalId)) return false;
		LastGrant[animalId] = Time.unscaledTime;
		return true;
	}
}
