using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmersiveTrader;

internal static class MultiplayerTransactionLedger
{
	private sealed record Ticket(long Sender, long PlayerId, string Kind, string Subject, DateTime ExpiresUtc);

	private static readonly object Sync = new object();

	private static readonly Dictionary<string, Ticket> Tickets = new Dictionary<string, Ticket>();

	private static readonly Dictionary<string, string> ActiveSubjects = new Dictionary<string, string>();

	private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30.0);

	internal static string Authorize(long sender, long playerId, string kind, string subject)
	{
		MultiplayerAuthority.RequireServer("transaction authorization");
		lock (Sync)
		{
			Prune();
			string key = sender + "|" + kind + "|" + subject;
			if (ActiveSubjects.ContainsKey(key))
			{
				return string.Empty;
			}
			string text = Guid.NewGuid().ToString("N");
			Tickets[text] = new Ticket(sender, playerId, kind, subject, DateTime.UtcNow + Lifetime);
			ActiveSubjects[key] = text;
			return text;
		}
	}

	internal static bool Consume(long sender, long playerId, string id, string kind, string subject)
	{
		MultiplayerAuthority.RequireServer("transaction authorization consume");
		lock (Sync)
		{
			Prune();
			if (string.IsNullOrEmpty(id) || !Tickets.TryGetValue(id, out Ticket value))
			{
				return false;
			}
			if (value.Sender != sender || value.PlayerId != playerId || value.Kind != kind ||
				value.Subject != subject || value.ExpiresUtc < DateTime.UtcNow) return false;
			Tickets.Remove(id);
			ActiveSubjects.Remove(value.Sender + "|" + value.Kind + "|" + value.Subject);
			return true;
		}
	}

	internal static string Authorize(long sender, Player player, string kind, string subject)
	{
		return Authorize(sender, player.GetPlayerID(), kind, subject);
	}

	internal static bool Consume(long sender, Player player, string id, string kind, string subject)
	{
		return Consume(sender, player.GetPlayerID(), id, kind, subject);
	}

	internal static bool HasPendingIssuedItem(long playerId, string token)
	{
		lock (Sync)
		{
			Prune();
			return Tickets.Values.Any((Ticket t) => t.PlayerId == playerId && (t.Kind == "contract-turnin" || t.Kind == "cargo-delivery" || t.Kind == "mieteg-delivery") && (t.Subject == token || t.Subject.EndsWith("|" + token, StringComparison.Ordinal)));
		}
	}

	internal static void ResetSession()
	{
		lock (Sync)
		{
			Tickets.Clear();
			ActiveSubjects.Clear();
		}
	}

	private static void Prune()
	{
		DateTime utcNow = DateTime.UtcNow;
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, Ticket> ticket in Tickets)
		{
			if (ticket.Value.ExpiresUtc < utcNow)
			{
				list.Add(ticket.Key);
			}
		}
		foreach (string item in list)
		{
			if (Tickets.TryGetValue(item, out Ticket value))
			{
				ActiveSubjects.Remove(value.Sender + "|" + value.Kind + "|" + value.Subject);
			}
			Tickets.Remove(item);
		}
	}
}
