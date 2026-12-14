// The original recipe panel can grant a material when an administrator is crafting without cost.
// Bind requests to the actual connection, never to a claimed player ID or an arbitrary item name.
using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class BatchGrant
{
	private sealed class Connection
	{
		internal int LastSerial;
		internal float LastTime = -1f;
	}

	private static readonly ConditionalWeakTable<ZRpc, Connection> Connections = new();
	private static ConfigEntry<bool> allowed;
	private static ZNet network;
	private static int serial;
	private static int awaiting;
	private static long playerId;
	private static float nextPoll;
	private static float deadline;

	internal static void Bind()
	{
		allowed = Settings.Module("BatchCraft - 2 - Game", "Allow Admin Material Grant", true,
			Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchGrant.Allow_administrator_ingredient_grants"), Loc.T("BatchGrant.In_no_cost_mode_hosts_and_administrators"));
	}

	internal static void Poll()
	{
		if (!ReferenceEquals(network, ZNet.instance))
		{
			network = ZNet.instance;
			awaiting = 0;
			nextPoll = 0;
		}
		if (!network || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + 0.5f;
		foreach (var peer in network.GetPeers())
		{
			if (peer.m_rpc == null || !peer.IsReady() || Connections.TryGetValue(peer.m_rpc, out _)) continue;
			Connections.Add(peer.m_rpc, new Connection());
			if (network.IsServer())
				peer.m_rpc.Register<ZPackage>(NetworkProtocol.BatchGrantRequest, OnRequest);
			else if (peer.m_server)
				peer.m_rpc.Register<ZPackage>(NetworkProtocol.BatchGrantReply, OnReply);
		}
	}

	private static bool CanRequest(Player player) =>
		Settings.Ready && allowed.Value && player && network && !player.IsDead() &&
		network.LocalPlayerIsAdminOrHost() &&
		(player.NoCostCheat() || (ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost)));

	internal static void Request(Piece.Requirement requirement, int amount)
	{
		Poll();
		var player = Player.m_localPlayer;
		if (!CanRequest(player) || requirement?.m_resItem == null || !InventoryGui.instance) return;
		var recipe = InventoryGui.instance.m_selectedRecipe.Recipe;
		if (!recipe || !recipe.m_item || recipe.m_resources == null) return;
		int index = Array.IndexOf(recipe.m_resources, requirement);
		if (index < 0 || amount < 1 || amount > 100) return;
		if (network.IsServer())
		{
			Grant(player, requirement, amount);
			return;
		}
		var server = network.GetServerPeer();
		if (server?.m_rpc == null || !Connections.TryGetValue(server.m_rpc, out _) ||
			(awaiting != 0 && Time.unscaledTime < deadline)) return;
		deadline = Time.unscaledTime + 2f;
		var packet = NetworkProtocol.CreatePacket();
		awaiting = ++serial;
		playerId = player.GetPlayerID();
		packet.Write(awaiting);
		packet.Write(recipe.m_item.gameObject.name.GetStableHashCode());
		packet.Write(index);
		packet.Write(requirement.m_resItem.gameObject.name.GetStableHashCode());
		packet.Write(amount);
		server.m_rpc.Invoke(NetworkProtocol.BatchGrantRequest, packet);
	}

	private static void OnRequest(ZRpc rpc, ZPackage packet)
	{
		if (!network || !network.IsServer() || !allowed.Value || !Settings.Ready ||
			!Connections.TryGetValue(rpc, out var connection) || packet == null ||
			packet.Size() != 24 || !NetworkProtocol.TryReadHeader(packet)) return;
		var peer = network.GetPeer(rpc);
		if (peer == null || !peer.IsReady() || !network.IsAdmin(rpc.GetSocket().GetHostName())) return;
		int id = packet.ReadInt();
		if (id <= connection.LastSerial || Time.unscaledTime - connection.LastTime < 0.1f) return;
		connection.LastSerial = id;
		connection.LastTime = Time.unscaledTime;
		int product = packet.ReadInt();
		int index = packet.ReadInt();
		int material = packet.ReadInt();
		int amount = packet.ReadInt();
		if (amount < 1 || amount > 100 || Find(product, index, material) == null) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(product);
		reply.Write(index);
		reply.Write(material);
		reply.Write(amount);
		rpc.Invoke(NetworkProtocol.BatchGrantReply, reply);
	}

	private static Piece.Requirement Find(int product, int index, int material)
	{
		if (index < 0 || !ObjectDB.instance || ObjectDB.instance.m_recipes == null) return null;
		foreach (var recipe in ObjectDB.instance.m_recipes)
		{
			if (!recipe || !recipe.m_enabled || !recipe.m_item || recipe.m_resources == null ||
				recipe.m_resources.Length <= index || recipe.m_item.gameObject.name.GetStableHashCode() != product) continue;
			var req = recipe.m_resources[index];
			if (req?.m_resItem != null && req.m_amount > 0 && req.m_resItem.gameObject.name.GetStableHashCode() == material)
				return req;
		}
		return null;
	}

	private static void OnReply(ZRpc rpc, ZPackage packet)
	{
		var player = Player.m_localPlayer;
		if (!CanRequest(player) || network.IsServer() || network.GetServerPeer()?.m_rpc != rpc ||
			player.GetPlayerID() != playerId || awaiting == 0 || Time.unscaledTime >= deadline || packet == null || packet.Size() != 24 ||
			!NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != awaiting) return;
		awaiting = 0;
		Grant(player, Find(packet.ReadInt(), packet.ReadInt(), packet.ReadInt()), packet.ReadInt());
	}

	private static void Grant(Player player, Piece.Requirement requirement, int amount)
	{
		if (requirement?.m_resItem == null || requirement.m_amount <= 0 || amount < 1 || amount > 100 ||
			requirement.m_amount > int.MaxValue / amount) return;
		var item = requirement.m_resItem;
		player.GetInventory().AddItem(item.gameObject.name, requirement.m_amount * amount,
			item.m_itemData.m_quality, item.m_itemData.m_variant, player.GetPlayerID(),
			player.GetPlayerName(), new Vector2i(-1, -1), false, false, true);
	}
}
