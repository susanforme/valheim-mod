using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class PlayerCheck
{
	private sealed record Online(long PlayerId, string Name);

	internal static readonly string[] ResetKinds = new string[4] { "task", "cargo", "contract", "dungeon" };

	internal const string ResetUsage = "Usage: it reset task|cargo|contract|dungeon <name or playerId | all>";

	internal const string CooldownUsage = "Usage: it clear cooldown <name or playerId | all>  - ends the purchase cooldowns of contracts and cargo at every trader";

	private static List<Online> OnlinePlayers()
	{
		List<Online> list = new List<Online>();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && !MultiplayerNetwork.IsDedicatedServer)
		{
			list.Add(new Online(localPlayer.GetPlayerID(), localPlayer.GetPlayerName() ?? string.Empty));
		}
		if (ZNet.instance == null || ZDOMan.instance == null)
		{
			return list;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && !peer.m_characterID.IsNone())
			{
				long id = ZDOMan.instance.GetZDO(peer.m_characterID)?.GetLong("playerID", 0L) ?? 0;
				if (id != 0L && list.All((Online x) => x.PlayerId != id))
				{
					list.Add(new Online(id, peer.m_playerName ?? string.Empty));
				}
			}
		}
		return list;
	}

	private static bool TryResolve(string query, List<string> lines, out long id, out string name, out bool isOnline)
	{
		List<Online> list = OnlinePlayers();
		id = 0L;
		name = string.Empty;
		isOnline = false;
		if (long.TryParse(query, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric))
		{
			id = numeric;
			Online online = list.FirstOrDefault((Online x) => x.PlayerId == numeric);
			isOnline = online != null;
			name = online?.Name ?? Tr.T("(not online)");
		}
		else
		{
			List<Online> list2 = list.Where((Online x) => x.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
			if (list2.Count == 0)
			{
				lines.Add("No player named '" + query + "' is online. Use the playerId instead (column 3 of ImmersiveTrader-issued-ledger.txt on the server). Online now: " + ((list.Count == 0) ? "nobody" : string.Join(", ", list.Select((Online x) => $"{x.Name} ({x.PlayerId})"))));
				return false;
			}
			if (list2.Count > 1)
			{
				lines.Add("'" + query + "' fits several players: " + string.Join(", ", list2.Select((Online x) => $"{x.Name} ({x.PlayerId})")) + ". Use the playerId.");
				return false;
			}
			id = list2[0].PlayerId;
			name = list2[0].Name;
			isOnline = true;
		}
		return true;
	}

	internal static List<string> Reset(string kind, string query)
	{
		List<string> list = new List<string>();
		query = (query ?? string.Empty).Trim();
		if (!Enumerable.Contains(ResetKinds, kind) || query.Length == 0)
		{
			list.Add("Usage: it reset task|cargo|contract|dungeon <name or playerId | all>");
			return list;
		}
		long? playerId = null;
		string text = "everybody";
		if (!query.Equals("all", StringComparison.OrdinalIgnoreCase))
		{
			if (!TryResolve(query, list, out long id, out string name, out bool _))
			{
				return list;
			}
			playerId = id;
			text = $"{name} (playerId {id})";
		}
		if (kind == "task" || kind == "cargo")
		{
			List<(long, string)> list2 = ItemPurchaseCooldown.End(playerId, (kind == "task") ? "contract" : "cargo");
			MultiplayerNetwork.BroadcastCooldownsCleared();
			list.Add(string.Format("Cooldowns of {0} reset for {1}: {2} ended.", (kind == "task") ? "hunting tasks" : "cargo", text, list2.Count));
		}
		else
		{
			CooldownResets.Mark(playerId, kind);
			if (kind == "dungeon")
			{
				DungeonCooldownMirror.Forget(playerId);
			}
			MultiplayerNetwork.BroadcastCooldownResets();
			list.Add("Cooldowns of " + ((kind == "dungeon") ? "dungeons" : "sea Contracts") + " reset for " + text + ". Whoever is not in the game gets it on joining.");
		}
		Plugin.Log.LogInfo("Administrator reset: " + string.Join(" ", list));
		return list;
	}

	private static List<string> ClearCooldowns(string query, string trader)
	{
		List<string> list = new List<string>();
		if (query.Length == 0 || trader.Length > 0)
		{
			list.Add("Usage: it clear cooldown <name or playerId | all>  - ends the purchase cooldowns of contracts and cargo at every trader");
			return list;
		}
		long? playerId = null;
		string text = "everybody";
		if (!query.Equals("all", StringComparison.OrdinalIgnoreCase))
		{
			if (!TryResolve(query, list, out long id, out string name, out bool _))
			{
				return list;
			}
			playerId = id;
			text = $"{name} (playerId {id})";
		}
		List<(long, string)> list2 = ItemPurchaseCooldown.End(playerId);
		MultiplayerNetwork.BroadcastCooldownsCleared();
		int num = Enumerable.Count(list2, ((long PlayerId, string Kind) x) => x.Kind == "contract");
		int num2 = list2.Count - num;
		list.Add(string.Format("Cooldowns of {0} ended: {1} contract(s), {2} shipment(s){3}. Open orders and scroll and dungeon cooldowns are untouched.", text, num, num2, playerId.HasValue ? "" : $", {list2.Select(((long PlayerId, string Kind) x) => x.PlayerId).Distinct().Count()} character(s)"));
		return list;
	}

	internal static List<string> Clear(string kind, string query, string trader)
	{
		List<string> list = new List<string>();
		if (kind == "cooldown")
		{
			return ClearCooldowns((query ?? string.Empty).Trim(), trader);
		}
		if (kind != "cargo" && kind != "contract")
		{
			list.Add("Usage: it clear cargo|contract <name or playerId> [traderId]");
			return list;
		}
		if (!TryResolve((query ?? string.Empty).Trim(), list, out long id, out string name, out bool isOnline))
		{
			return list;
		}
		if (trader.Length > 0 && !TraderRegistry.Traders.Any((TraderDefinition t) => t.Id == trader))
		{
			list.Add("Unknown trader '" + trader + "'. Use 'it list'.");
			return list;
		}
		int num = MultiplayerIssuedLedger.ClearActive(id, kind, (trader.Length > 0) ? trader : null);
		list.Add(string.Format("{0} (playerId {1}): {2} open {3}(s){4} closed, the slots are free. Cooldowns are untouched.", name, id, num, (kind == "cargo") ? "shipment" : "contract", (trader.Length > 0) ? (" of " + trader) : ""));
		if ((kind == "contract" && num > 0) & isOnline)
		{
			list.Add("The client takes the dead scrolls out of the backpack within about a minute.");
		}
		return list;
	}

	internal static List<string> Rep(string action, string trader, int points, string query, long self)
	{
		List<string> list = new List<string>();
		query = (query ?? string.Empty).Trim();
		if (action != "show" && action != "add" && action != "reset")
		{
			list.Add("Usage: it rep <traderId|all> [add <points> | reset] [name or playerId]");
			return list;
		}
		if (action == "add" && points <= 0)
		{
			list.Add("Usage: it rep <traderId|all> add <points> [name or playerId]");
			return list;
		}
		List<string> list2;
		if (trader == "all")
		{
			list2 = (from t in TraderRegistry.Traders
				where !t.IsLegendary
				select t.Id).ToList();
		}
		else
		{
			if (!TraderRegistry.Traders.Any((TraderDefinition t) => t.Id == trader))
			{
				list.Add("Unknown trader '" + trader + "'. Use 'it list'.");
				return list;
			}
			list2 = new List<string> { trader };
		}
		long id;
		string name;
		bool isOnline;
		if (query.Length == 0)
		{
			if (self == 0L)
			{
				list.Add("Name the player: it rep <traderId|all> [add <points> | reset] <name or playerId>");
				return list;
			}
			id = self;
			name = OnlinePlayers().FirstOrDefault((Online x) => x.PlayerId == self)?.Name ?? "you";
			isOnline = true;
		}
		else if (!TryResolve(query, list, out id, out name, out isOnline))
		{
			return list;
		}
		list.Add(string.Format("== {0} (playerId {1}) {2} ==", name, id, isOnline ? "online" : "offline"));
		foreach (string id2 in list2)
		{
			string name2 = TraderRegistry.Traders.First((TraderDefinition t) => t.Id == id2).Name;
			int authoritative = TraderReputation.GetAuthoritative(id, id2);
			int num = authoritative;
			if (action == "add")
			{
				num = TraderReputation.Add(id, id2, points);
			}
			else if (action == "reset")
			{
				TraderReputation.Reset(id, id2);
				num = 0;
			}
			int num2 = TraderReputation.LevelOf(num);
			list.Add($"{name2}: {num}/{64} (level {num2}/5: {TraderReputation.NameOf(num2)})" + ((num != authoritative) ? $", was {authoritative}" : ""));
			if (action != "show" && num != authoritative)
			{
				Plugin.Log.LogWarning($"Reputation by an administrator: {name} (playerId {id}), {name2} {authoritative} -> {num}.");
			}
		}
		if (action != "show")
		{
			list.Add(isOnline ? "The player sees the new reputation within about a minute (or after a relog)." : "The player is not online: the reputation is there when he joins.");
		}
		return list;
	}

	internal static List<string> Build(string query)
	{
		List<string> list = new List<string>();
		query = (query ?? string.Empty).Trim();
		if (query.Length == 0)
		{
			list.Add("Usage: it checkplayer <name or playerId>");
			return list;
		}
		if (!TryResolve(query, list, out long id, out string name, out bool isOnline))
		{
			return list;
		}
		double now = ((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : 0.0);
		list.Add(string.Format("== {0} (playerId {1}) {2}, world {3} ==", name, id, isOnline ? "online" : "offline", MultiplayerPlayerState.WorldId()));
		string[] array = MultiplayerProgressionLedger.KeysOf(id);
		list.Add("Boss kills the server holds for this character: " + ((array.Length == 0) ? "none" : string.Join(", ", array.Select((string k) => k.Replace("ImmersiveTrader_personal_", "personal:")))));
		IEnumerable<string> values = from k in new int[6] { 1, 2, 3, 4, 5, 6 }.Select(ProgressionGate.RequiredBossKey)
			where k != null
			select k.Replace("defeated_", "") + "=" + (ProgressionGate.WorldKill(k) ? "down" : "alive");
		list.Add("Bosses in this world: " + string.Join(", ", values));
		foreach (TraderDefinition trader in TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary))
		{
			int authoritative = TraderReputation.GetAuthoritative(id, trader.Id);
			string text = RefusalReason.ProgressForAdmin(id, trader);
			string text2 = ((text.Length == 0) ? "open" : Tr.F("LOCKED ({0})", text));
			IReadOnlyList<MultiplayerIssuedLedger.Detail> source = MultiplayerIssuedLedger.Details(id, trader.Id);
			List<MultiplayerIssuedLedger.Detail> list2 = source.Where((MultiplayerIssuedLedger.Detail j) => j.Kind == "cargo").ToList();
			List<MultiplayerIssuedLedger.Detail> list3 = source.Where((MultiplayerIssuedLedger.Detail j) => j.Kind == "contract").ToList();
			List<(string, string, int)> list4 = ItemPurchaseCooldown.Pending(id, trader.Id);
			list.Add($"{trader.Name} (tier {trader.BiomeTier}, {trader.Biome}): {text2}; reputation {TraderReputation.LevelOf(authoritative)} ({authoritative} points)");
			list.Add($"    shipments {list2.Count}/{ActivitySettings.CargoMaxCarried.Value}" + ((list2.Count == 0) ? "" : (": " + string.Join(", ", list2.Select((MultiplayerIssuedLedger.Detail c) => c.Subject)))) + ((list2.Count >= ActivitySettings.CargoMaxCarried.Value) ? "  <- limit reached (free with 'Cancel active shipment' at the caravan)" : ""));
			list.Add($"    contracts {list3.Count}/{ActivitySettings.HuntingTaskMaxCarried.Value}" + ((list3.Count == 0) ? "" : (": " + string.Join(", ", list3.Select((MultiplayerIssuedLedger.Detail c) => Describe(c, trader.Id, now))))) + ((list3.Count >= ActivitySettings.HuntingTaskMaxCarried.Value) ? "  <- limit reached (free with 'Cancel active contract' at the notice board)" : ""));
			if (list4.Count > 0)
			{
				list.Add("    cooldown: " + string.Join(", ", list4.Select(((string Kind, string Item, int Days) c) => $"{c.Item} {c.Days} d")));
			}
		}
		return list;
	}

	private static string Describe(MultiplayerIssuedLedger.Detail contract, string trader, double now)
	{
		string text = ((contract.Required > 0) ? $"{contract.Progress}/{contract.Required}" : contract.Progress.ToString(CultureInfo.InvariantCulture));
		if (contract.Required > 0 && contract.Progress >= contract.Required)
		{
			return Tr.F("{0} {1} finished, waiting for turn-in", contract.Subject, text);
		}
		if (!ContractExpiry.Limited(trader))
		{
			return contract.Subject + " " + text;
		}
		if (contract.IssuedAt <= 0.0)
		{
			return Tr.F("{0} {1} (time not recorded yet)", contract.Subject, text);
		}
		return Tr.F("{0} {1}, {2} left", contract.Subject, text, ContractExpiry.Format(ContractExpiry.LifetimeSeconds - (now - contract.IssuedAt)));
	}
}
