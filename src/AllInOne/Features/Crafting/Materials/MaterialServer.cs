using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private const int MaxDebits = 128, MaxPacket = 59000, PlantLevel = -1, MaxPlants = 32;
	private const float RequestInterval = .02f;
	private sealed class Connection
	{
		internal int LastSerial;
		internal float Next;
	}
	private static readonly Connection Host = new();
	private static readonly PeerChannel<Connection> Channel =
		new(NetworkProtocol.CraftIntent, OnIntent, NetworkProtocol.CraftReply, OnReply);

	private static void OnIntent(ZRpc rpc, ZPackage packet)
	{
		if (!Enabled || !session || !session.IsServer() || packet == null || packet.Size() < 25 ||
			packet.Size() > MaxPacket || !NetworkProtocol.TryReadHeader(packet)) return;
		var state = Host;
		var peer = PeerSession.GetClient(rpc);
		if (rpc != null && (peer == null || !Channel.TryGetValue(rpc, out state))) return;
		long sender = peer?.m_uid ?? ZNet.GetUID();
		int id = packet.ReadInt();
		if (id <= state.LastSerial) return;
		state.LastSerial = id;
		void Reply(bool ok)
		{
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(id);
			reply.Write(ok);
			if (rpc == null) { reply.SetPos(0); OnReply(null, reply); }
			else if (rpc.IsConnected()) rpc.Invoke(NetworkProtocol.CraftReply, reply);
		}
		if (Time.unscaledTime >= state.Next)
		{
			state.Next = Time.unscaledTime + RequestInterval;
			try
			{
				if (ReadIntent(sender, rpc, packet, Reply)) return;
			}
			catch (Exception error) { AllInOnePlugin.Log.LogDebug("Rejected material intent: " + error.Message); }
		}
		Reply(false);
	}

	private static bool RecipeCosts(int product, int level, int multiple, out MaterialCosts costs, out bool alternative)
	{
		costs = new MaterialCosts();
		alternative = false;
		Piece.Requirement[] requirements = null;
		if (multiple < 1 || multiple > 100 || level < PlantLevel || level > 100) return false;
		if (level <= 0)
		{
			var prefab = ZNetScene.instance.GetPrefab(product);
			if (!prefab || !prefab.TryGetComponent<Piece>(out var piece)) return false;
			if (level == PlantLevel)
			{
				if (multiple > MaxPlants || !Planting.ModUtils.IsPlantOrPickable(prefab) ||
					!(Planting.ModContext.config.ModActive || SkillFeatures.PerkConfig.EnableFarmingMultiPlant.Value)) return false;
				level = 0;
			}
			else if (multiple != 1) return false;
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
		foreach (var req in requirements)
		{
			if (req == null || !req.m_resItem) continue;
			var item = req.m_resItem.m_itemData.m_shared;
			long amount = (long)req.GetAmount(level) * multiple;
			if (amount > int.MaxValue) return false;
			if (amount > 0) costs.Add(item.m_name, (int)amount, item.m_maxQuality, alternative);
		}
		return !costs.Invalid;
	}

	private static bool ReadIntent(long sender, ZRpc rpc, ZPackage packet, Action<bool> reply)
	{
		if (!WorldAccess.PlayerFor(sender, out var user, out var position)) return false;
		int product = packet.ReadInt(), level = packet.ReadInt(), multiple = packet.ReadInt();
		bool pullOnly = packet.ReadBool();
		int count = packet.ReadInt();
		if (count < 1 || count > MaxDebits || !RecipeCosts(product, level, multiple, out var costs, out bool alternative)) return false;
		var rows = new List<Withdrawal>(count);
		var boxes = new Dictionary<ZDOID, LogisticsWorld.Box>();
		var tokens = new HashSet<string>();
		var slots = new HashSet<(ZDOID, Vector2i)>();
		var area = BaseDetection.At(position);
		if (!area.Inside) return false;
		string prefix = user.ToString("X16");
		for (int i = 0; i < count; ++i)
		{
			var row = new Withdrawal { Id = packet.ReadZDOID(), Owner = packet.ReadInt(), Quality = packet.ReadInt(),
				Token = packet.ReadString() };
			int amount = packet.ReadInt();
			var item = ChestOrder.ReadItem(packet);
			if (item == null || item.m_shared.m_questItem || item.m_worldLevel < Game.m_worldLevel ||
				amount < 1 || amount > item.m_stack || !slots.Add((row.Id, item.m_gridPos)) ||
				row.Token.Length != 48 || !row.Token.StartsWith(prefix, StringComparison.Ordinal) ||
				!Guid.TryParseExact(row.Token.Substring(16), "N", out _) || !tokens.Add(row.Token)) return false;
			row.Order = new ChestOrder { Kind = ActionKind.Take, Expected = item, Amount = amount, Slot = item.m_gridPos };
			if (!boxes.TryGetValue(row.Id, out var box))
			{
				box = LogisticsWorld.FindBox(row.Id);
				if (!Eligible(box, area, user) || !box.AllowsTransfer) return false;
				boxes.Add(row.Id, box);
			}
			if (box.Record.OwnerRevision != row.Owner) return false;
			rows.Add(row);
		}
		if (packet.GetPos() != packet.Size() || !WithinCosts(rows, costs, level, alternative && !pullOnly)) return false;

		bool Commit()
		{
			if (!Enabled || rpc != null && PeerSession.GetClient(rpc)?.m_uid != sender ||
				!WorldAccess.PlayerFor(sender, out var now, out var point) || now != user ||
				!RecipeCosts(product, level, multiple, out var current, out var one) ||
				!WithinCosts(rows, current, level, one && !pullOnly)) return false;
			return CommitMaterials(boxes, rows, BaseDetection.At(point), user, level <= 0);
		}
		return LogisticsAuthority.ScheduleMaterials(sender, boxes.Values.ToArray(), Commit, reply);
	}

	private static bool Eligible(LogisticsWorld.Box box, BaseCoverage area, long user) =>
		box != null && area.Contains(box.Position) && box.Available && box.CanAccess(user) &&
		AllowContainerType(box.Prefab) && !VehicleAccess.Busy(box.Record.m_uid) &&
		!(box.Cargo && box.Record.GetBool(ZDOVars.s_attachJointHash));

	private static bool WithinCosts(List<Withdrawal> rows, MaterialCosts costs, int level, bool alternative)
	{
		var totals = new Dictionary<string, (int Amount, int Quality)>();
		foreach (var row in rows)
		{
			string name = row.Item.m_shared.m_name;
			totals.TryGetValue(name, out var previous);
			if (!costs.Items.TryGetValue(name, out var cost) || row.Order.Amount > cost.Amount - previous.Amount ||
				!MaterialBudget.ValidTier(level, cost.MaxQuality, row.Quality, previous.Quality) ||
				row.Quality > 0 && row.Quality != row.Item.m_quality) return false;
			totals[name] = (previous.Amount + row.Order.Amount, row.Quality);
		}
		return !alternative || totals.Count == 1;
	}

	// All unique boxes are leased to the server. Stage every removal and
	// serialization before publishing anything. No yield or callback in between.
	private static bool CommitMaterials(Dictionary<ZDOID, LogisticsWorld.Box> boxes, List<Withdrawal> rows,
		BaseCoverage area, long user, bool building)
	{
		var staged = new List<(LogisticsWorld.Box Box, Inventory Copy, byte[] Data, string Receipts)>();
		foreach (var group in rows.GroupBy(row => row.Id))
		{
			var box = boxes[group.Key];
			if (!box.Record.IsOwner() || !Eligible(box, area, user)) return false;
			var copy = LogisticsWorld.ReadInventory(box, out _, material: true);
			if (copy == null) return false;
			string receipts = box.Record.GetString(SaveKeys.ChestReceipts);
			if (receipts.Length + group.Count() * 48 > 512 * 48) return false;
			foreach (var row in group)
			{
				if (receipts.Contains(row.Token) || GetPullAmount(copy, row.Item.m_shared.m_name, row.Order.Amount, row.Quality, building) != row.Order.Amount ||
					!row.Order.Apply(copy)) return false;
				receipts += row.Token;
			}
			var packed = new ZPackage();
			copy.Save(packed);
			staged.Add((box, copy, packed.GetArray(), receipts));
		}
		foreach (var part in staged)
			if (!part.Box.Record.IsValid() || !part.Box.Record.IsOwner() || !part.Box.Available) return false;
		foreach (var part in staged)
		{
			part.Box.Record.Set(ZDOVars.s_items, part.Data);
			part.Box.Record.Set(SaveKeys.ChestReceipts, part.Receipts);
		}
		foreach (var part in staged) LogisticsWorld.UpdateLive(part.Box, part.Copy);
		foreach (var part in staged) LogisticsWorld.NotifyInventory(part.Box);
		return true;
	}
}
