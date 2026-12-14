using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using VNEI;

namespace AllInOne.Encyclopedia;

// The server derives all material amounts from its own recipe. Only the owner changes the
// player's inventory. Creatures are network objects, instantiated once on the server.
internal static class EncyclopediaGrant
{
	private sealed class Connection
	{
		internal int LastSerial;
		internal float LastTime = -1f;
	}

	private readonly struct Grant(ItemDrop item, int amount, int quality)
	{
		internal readonly int Hash = item.gameObject.name.GetStableHashCode();
		internal readonly int Amount = amount;
		internal readonly int Quality = quality;
	}

	private static readonly ConditionalWeakTable<ZRpc, Connection> Connections = new();
	private static float nextPoll, deadline;
	private static int serial, pending;
	private static ZDOID recipient;
	private static bool Allowed => EncyclopediaModule.RulesReady && Plugin.cheating.Value && ObjectDB.instance;
	internal static bool FreeWorld => ZoneSystem.instance &&
		(ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost) || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoBuildCost));

	internal static void Reset()
	{
		nextPoll = 0;
		pending = 0;
	}

	internal static void Poll()
	{
		if (!Allowed || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + 0.5f;
		var network = ZNet.instance;
		foreach (var peer in network.GetPeers())
		{
			if (peer.m_rpc == null || !peer.IsReady() || Connections.TryGetValue(peer.m_rpc, out _)) continue;
			Connections.Add(peer.m_rpc, new Connection());
			if (network.IsServer()) peer.m_rpc.Register<ZPackage>(NetworkProtocol.EncyclopediaRequest, OnRequest);
			else if (peer.m_server) peer.m_rpc.Register<ZPackage>(NetworkProtocol.EncyclopediaReply, OnReply);
		}
	}

	internal static void Request(GameObject prefab, int quality, bool full, bool materials)
	{
		var player = Player.m_localPlayer;
		if (!Plugin.Active || !Allowed || !player || player.IsDead() || !prefab) return;
		var network = ZNet.instance;
		int product = prefab.name.GetStableHashCode();
		if (network.IsServer())
		{
			var grants = Resolve(product, quality, full, materials, player.transform.position, player.transform.forward);
			if (grants != null) Apply(player, grants);
			return;
		}
		var rpc = network.GetServerPeer()?.m_rpc;
		if (rpc == null || !Connections.TryGetValue(rpc, out _) || (pending != 0 && Time.unscaledTime < deadline)) return;
		pending = ++serial;
		recipient = player.GetZDOID();
		deadline = Time.unscaledTime + 4f;
		var intent = NetworkProtocol.CreatePacket();
		intent.Write(pending);
		intent.Write(product);
		intent.Write(quality);
		intent.Write(full);
		intent.Write(materials);
		rpc.Invoke(NetworkProtocol.EncyclopediaRequest, intent);
	}

	private static void OnRequest(ZRpc rpc, ZPackage intent)
	{
		var network = ZNet.instance;
		if (!Allowed || !network.IsServer() || !Connections.TryGetValue(rpc, out var connection) ||
			intent == null || intent.Size() != 18 || !NetworkProtocol.TryReadHeader(intent)) return;
		var peer = network.GetPeer(rpc);
		if (peer == null || !peer.IsReady() || peer.m_characterID.IsNone() ||
			(!FreeWorld && !network.IsAdmin(rpc.GetSocket().GetHostName()))) return;
		var character = ZDOMan.instance.GetZDO(peer.m_characterID);
		if (character == null || !character.IsValid() || character.GetOwner() != peer.m_uid ||
			character.GetFloat(ZDOVars.s_health, 1f) <= 0) return;
		int id = intent.ReadInt();
		if (id <= connection.LastSerial) return;
		connection.LastSerial = id;
		var grants = Time.unscaledTime - connection.LastTime < 0.1f ? null :
			Resolve(intent.ReadInt(), intent.ReadInt(), intent.ReadBool(), intent.ReadBool(),
				character.GetPosition(), character.GetRotation() * Vector3.forward);
		connection.LastTime = Time.unscaledTime;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(grants?.Count ?? 0);
		if (grants != null)
			foreach (var grant in grants)
			{
				reply.Write(grant.Hash);
				reply.Write(grant.Amount);
				reply.Write(grant.Quality);
			}
		rpc.Invoke(NetworkProtocol.EncyclopediaReply, reply);
	}

	private static List<Grant> Resolve(int hash, int quality, bool full, bool materials, Vector3 position, Vector3 forward)
	{
		var prefab = ZNetScene.instance.GetPrefab(hash);
		if (!prefab || prefab.GetComponent<Player>() || Plugin.IsBlacklisted(prefab.name) || quality < 1) return null;
		var grants = new List<Grant>();
		void Add(ItemDrop item, int amount, int level = 1)
		{
			if (!item || Plugin.IsBlacklisted(item.gameObject.name)) return;
			if (full) amount = item.m_itemData.m_shared.m_maxStackSize;
			if (amount > 0) grants.Add(new Grant(item, amount, level));
		}
		if (prefab.TryGetComponent<ItemDrop>(out var drop))
		{
			if (quality > drop.m_itemData.m_shared.m_maxQuality) return null;
			var recipe = ObjectDB.instance.GetRecipe(drop.m_itemData);
			if (materials && recipe)
			{
				foreach (var requirement in recipe.m_resources)
					Add(requirement.m_resItem, requirement.GetAmount(quality));
				if (quality > 1) Add(drop, 1, quality - 1);
			}
			else Add(drop, 1, quality);
		}
		else if (prefab.TryGetComponent<Piece>(out var piece))
		{
			foreach (var requirement in piece.m_resources)
				Add(requirement.m_resItem, requirement.GetAmount(1));
		}
		else if (Plugin.cheatCreatures.Value && prefab.GetComponent<Character>() && prefab.GetComponent<ZNetView>())
			Object.Instantiate(prefab, position + forward * 2f, Quaternion.identity);
		return grants;
	}

	private static void OnReply(ZRpc rpc, ZPackage reply)
	{
		var player = Player.m_localPlayer;
		if (!Allowed || !Plugin.Active || !player || player.IsDead() || player.GetZDOID() != recipient ||
			ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc || pending == 0 ||
			Time.unscaledTime >= deadline || reply == null || reply.Size() < 12 || !NetworkProtocol.TryReadHeader(reply) ||
			reply.ReadInt() != pending) return;
		pending = 0;
		int count = reply.ReadInt();
		if (count <= 0 || reply.Size() != 12L + count * 12L) return;
		var grants = new List<Grant>();
		for (int i = 0; i < count; ++i)
		{
			var prefab = ZNetScene.instance.GetPrefab(reply.ReadInt());
			int amount = reply.ReadInt(), quality = reply.ReadInt();
			if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var item) || amount < 1 || quality < 1 ||
				quality > item.m_itemData.m_shared.m_maxQuality) return;
			grants.Add(new Grant(item, amount, quality));
		}
		Apply(player, grants);
	}

	private static void Apply(Player player, List<Grant> grants)
	{
		foreach (var grant in grants)
		{
			var prefab = ZNetScene.instance.GetPrefab(grant.Hash);
			if (!prefab) continue;
			var item = player.PickupPrefab(prefab, grant.Amount);
			if (item == null) continue;
			item.m_quality = grant.Quality;
			item.m_durability = item.GetMaxDurability();
		}
	}
}
