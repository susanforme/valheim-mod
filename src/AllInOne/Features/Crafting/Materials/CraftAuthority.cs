using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private const int MaxDebits = 128;
	private sealed class Connection
	{
		internal int LastSerial;
		internal float Next, NextPlant;
	}

	private sealed class Order(int serial, Player player, Piece piece, byte[] packet)
	{
		internal readonly int Id = serial;
		internal readonly Player Actor = player;
		internal readonly Piece Piece = piece;
		internal readonly GameObject Ghost = piece ? player.m_placementGhost : null;
		internal readonly Vector3 Position = piece ? player.m_placementGhost.transform.position : default;
		internal readonly Quaternion Rotation = piece ? player.m_placementGhost.transform.rotation : default;
		internal readonly byte[] Packet = packet;
		internal readonly CraftPermit Permit = new(serial, Time.unscaledTime + 3f);
		internal bool SameGhost => Actor && Ghost && Actor.m_placementGhost == Ghost && Actor.GetSelectedPiece() == Piece &&
			Ghost.transform.position == Position && Ghost.transform.rotation == Rotation;
	}

	private static readonly PeerChannel<Connection> Channel =
		new(NetworkProtocol.CraftIntent, OnIntent, NetworkProtocol.CraftReply, OnReply);
	private static ZNet session;
	private static int nextSerial;
	private static Order crafting, placing, handoff;
	private static float nextAttempt;
	private static bool holdTimer;
	private static float transferDeadline, retryTransfer;

	internal static void PollAuthority()
	{
		var net = ZNet.instance;
		if (!net || net.HaveStopped || !Enabled)
		{
			if (!ReferenceEquals(session, null)) ResetAuthority();
			return;
		}
		if (!ReferenceEquals(session, net)) ResetAuthority();
		session = net;
		Channel.Activate();
		if (planting != null && !planting.Current) planting = null;
		if (handoff != null && (!handoff.SameGhost || !handoff.Permit.Waiting(Time.unscaledTime)))
			handoff = null;
		if (handoff != null && nextAttempt > 0f && Time.unscaledTime >= nextAttempt)
		{
			nextAttempt = 0f;
			if (UsesContainers(handoff.Actor) &&
				!handoff.Actor.IsDead() && handoff.Actor.TakeInput()) handoff.Actor.m_placePressedTime = Time.time;
			else handoff = null;
		}
		if (net.IsServer() || crafting == null && placing == null) return;
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Channel.ContainsKey(rpc))
			crafting = placing = null;
		if (placing != null && !placing.Permit.Answered && !placing.Permit.Waiting(Time.unscaledTime))
		{
			if (placing.Actor) placing.Actor.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			placing = null;
		}
	}

	private static void ResetAuthority()
	{
		session = null;
		handoff = null;
		nextAttempt = 0f;
		planting = null;
		Channel.Clear();
		crafting = placing = null;
		pending = placement = null;
		pendingRequirements = placementRequirements = null;
		transferDeadline = retryTransfer = 0;
		holdTimer = false;
	}

	// Wait at the end of the vanilla timer. A response never crafts anything
	// itself: the original operation still checks DLC, capacity, skills and costs.
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe))]
	private static class WaitForPermit
	{
		[HarmonyPriority(Priority.First + 100)]
		private static void Prefix(InventoryGui __instance, out float __state)
		{
			__state = __instance.m_craftTimer;
			holdTimer = false;
			if (__instance.m_craftTimer < 0) crafting = null;
		}

		[HarmonyPriority(Priority.First + 100)]
		private static void Postfix(InventoryGui __instance, float __state)
		{
			if (holdTimer) __instance.m_craftTimer = __state;
			holdTimer = false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnCraftPressed))]
	private static class NewCraft
	{
		private static void Prefix()
		{
			crafting = null;
			transferDeadline = retryTransfer = 0;
		}
	}

	private static bool Authorize(Player player, MaterialPlan<Source> plan, Recipe recipe, Piece piece, int level, int multiplier)
	{
		if (!Settings.Remote) return true;
		int count = 0;
		foreach (var debit in plan.Debits)
			if (debit.Source.Box) ++count;
		if (count == 0) return true;
		var server = session ? session.GetServerPeer()?.m_rpc : null;
		if (count > MaxDebits || server == null || !Channel.ContainsKey(server) || piece && !player.m_placementGhost) return false;
		ref var current = ref (piece ? ref placing : ref crafting);
		if (piece && current != null && !current.SameGhost)
		{
			current = null;
			return false;
		}
		int id = current?.Id ?? ++nextSerial;
		int product = piece ? Utils.GetPrefabName(piece.gameObject).GetStableHashCode() : recipe.name.GetStableHashCode();
		var packet = Intent(plan, id, product, level, multiplier, count);
		var bytes = packet.GetArray();
		if (current != null)
		{
			if (current.Permit.Waiting(Time.unscaledTime)) return false;
			var order = current;
			current = null;
			return order.Actor == player && order.Permit.Use(Time.unscaledTime) &&
				System.Linq.Enumerable.SequenceEqual(order.Packet, bytes);
		}
		current = new Order(id, player, piece, bytes);
		server.Invoke(NetworkProtocol.CraftIntent, packet);
		return false;
	}

	private static ZPackage Intent(MaterialPlan<Source> plan, int id, int product, int level, int multiplier, int count)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(id);
		packet.Write(product);
		packet.Write(level);
		packet.Write(multiplier);
		packet.Write(count);
		foreach (var debit in plan.Debits)
		{
			if (!debit.Source.Box) continue;
			var record = debit.Source.Box.m_nview.GetZDO();
			packet.Write(record.m_uid);
			packet.Write((int)record.OwnerRevision);
			packet.Write(debit.Name.GetStableHashCode());
			packet.Write(debit.Quality);
			packet.Write(debit.Amount);
		}
		return packet;
	}

	private static void OnReply(ZRpc rpc, ZPackage packet)
	{
		if (!Enabled || !session || session.IsServer() || session.GetServerPeer()?.m_rpc != rpc || packet == null ||
			packet.Size() != 12 || !NetworkProtocol.TryReadHeader(packet)) return;
		int id = packet.ReadInt();
		bool granted = packet.ReadInt() == 1;
		if (planting?.Budget != null && planting.Current && planting.Budget.Reply(id, granted, Time.unscaledTime)) return;
		var order = crafting?.Id == id ? crafting : placing;
		if (order == null || !order.Permit.Reply(id, granted, Time.unscaledTime) || order != placing) return;
		// Restore the original input only while the exact build preview still exists.
		// UpdatePlacement will repeat its usual tool, stamina and collision checks.
		if (granted && order.SameGhost && UsesContainers(order.Actor) && !order.Actor.IsDead())
			order.Actor.m_placePressedTime = Time.time;
		else
		{
			placing = null;
			if (!granted && order.Actor) order.Actor.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
		}
	}

	private static void OnIntent(ZRpc rpc, ZPackage packet)
	{
		if (!session || !session.IsServer() || !Channel.TryGetValue(rpc, out var state) ||
			packet == null || packet.Size() < 24 || packet.Size() > 24 + 32 * MaxDebits ||
			!NetworkProtocol.TryReadHeader(packet)) return;
		var peer = PeerSession.GetClient(rpc);
		int id = packet.ReadInt();
		if (peer == null || id <= state.LastSerial) return;
		state.LastSerial = id;
		bool accepted = false;
		int product = packet.ReadInt(), level = packet.ReadInt();
		ref float next = ref (level == PlantLevel ? ref state.NextPlant : ref state.Next);
		if (Time.unscaledTime >= next)
		{
			next = Time.unscaledTime + .02f;
			try { accepted = CheckIntent(peer.m_uid, packet, product, level); }
			catch (Exception) { accepted = false; } // malformed or stale packet
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(accepted ? 1 : 0);
		rpc.Invoke(NetworkProtocol.CraftReply, reply);
	}

	private static bool CheckIntent(long sender, ZPackage packet, int product, int level)
	{
		if (!Enabled || !ZNetScene.instance || ZDOMan.instance == null || !ObjectDB.instance ||
			!WorldAccess.PlayerFor(sender, out var user, out var position)) return false;
		int multiple = packet.ReadInt(), count = packet.ReadInt();
		if (level < PlantLevel || level > 100 || multiple < 1 || multiple > 100 || count < 1 || count > MaxDebits) return false;
		Piece.Requirement[] requirements = null;
		bool alternative = false;
		var use = MaterialUse.Craft;
		if (level <= 0)
		{
			var prefab = ZNetScene.instance.GetPrefab(product);
			if (!prefab || !prefab.TryGetComponent<Piece>(out var piece)) return false;
			if (level == PlantLevel)
			{
				if (multiple > MaxPlants || !Planting.ModUtils.IsPlantOrPickable(prefab) ||
					!(Planting.ModContext.config.ModActive || AllInOne.SkillFeatures.PerkConfig.EnableFarmingMultiPlant.Value)) return false;
				level = 0;
			}
			else if (multiple != 1) return false;
			use = PlacementUse(piece);
			requirements = piece.m_resources;
		}
		else
		{
			foreach (var recipe in ObjectDB.instance.m_recipes)
			{
				if (!recipe || !recipe.m_enabled || recipe.name.GetStableHashCode() != product) continue;
				requirements = recipe.m_resources;
				alternative = recipe.m_requireOnlyOneIngredient;
				break;
			}
		}
		if (requirements == null) return false;
		var costs = new Dictionary<int, (ItemDrop.ItemData.SharedData Item, long Remaining, int Tier)>();
		foreach (var req in requirements)
		{
			if (req == null || !req.m_resItem) continue;
			var item = req.m_resItem.m_itemData.m_shared;
			int key = item.m_name.GetStableHashCode();
			costs.TryGetValue(key, out var previous);
			costs[key] = (item, previous.Remaining + (long)req.GetAmount(level) * multiple, 0);
		}
		var stocks = new Dictionary<ZDOID, Inventory>();
		var seen = new HashSet<(ZDOID, int)>();
		int? chosen = null;
		var search = new MaterialSearch(position, use);
		if (!(search.Reach > 0)) return false;
		for (int i = 0; i < count; ++i)
		{
			var id = packet.ReadZDOID();
			int revision = packet.ReadInt(), key = packet.ReadInt(), quality = packet.ReadInt(), amount = packet.ReadInt();
			if (!costs.TryGetValue(key, out var cost) || amount <= 0 || cost.Remaining < amount ||
				!MaterialBudget.ValidTier(level, cost.Item.m_maxQuality, quality, cost.Tier) || !seen.Add((id, key)) ||
				alternative && chosen.HasValue && chosen.Value != key) return false;
			chosen = key;
			costs[key] = (cost.Item, cost.Remaining - amount, quality);
			var record = ZDOMan.instance.GetZDO(id);
			if (record == null || !record.IsValid() || record.GetOwner() != sender || record.OwnerRevision != revision) return false;
			if (!stocks.TryGetValue(id, out var inventory))
			{
				var box = LogisticsWorld.FindBox(record);
				if (box == null || !box.Idle || !AllowContainerType(box.Prefab) || !box.CanAccess(user) ||
					!search.Contains(box.Position) || MultiUser.ChestRequests.Blocked(record)) return false;
				inventory = LogisticsWorld.ReadInventory(box);
				if (inventory == null) return false;
				stocks.Add(id, inventory);
			}
			if (GetPullAmount(inventory, cost.Item.m_name, amount, quality, building: level == 0) != amount) return false;
		}
		if (packet.GetPos() != packet.Size()) return false;
		foreach (var id in stocks.Keys) ResourceTurn.Manual(ZDOMan.instance.GetZDO(id));
		return true;
	}
}
