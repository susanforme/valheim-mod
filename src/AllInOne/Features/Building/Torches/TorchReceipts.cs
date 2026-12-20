using System;
using System.Collections.Generic;

namespace AllInOne;

// One outstanding click per character. Keep the decision across a connection
// change, independently of the lifetime of the torch or of the peer's RPC.
internal sealed class TorchReceipts
{
	internal enum Result : byte { Unknown, Granted, Placed, Rejected }
	private readonly Dictionary<long, (long Ticket, Result State)> latest = new();

	internal long Grant(long player)
	{
		long ticket;
		do ticket = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0); while (ticket == 0);
		latest[player] = (ticket, Result.Granted);
		return ticket;
	}

	internal Result Resolve(long player, long ticket, bool commit, Func<bool> trySpawn)
	{
		if (!latest.TryGetValue(player, out var entry) || entry.Ticket != ticket) return Result.Unknown;
		if (entry.State != Result.Granted) return entry.State;
		// A query is ordered after the commit, or comes from a new connection.
		// Seal an unused ticket before refunding so no late commit can use it.
		latest[player] = (ticket, Result.Rejected);
		if (!commit || !trySpawn()) return Result.Rejected;
		latest[player] = (ticket, Result.Placed);
		return Result.Placed;
	}

	internal void Acknowledge(long player, long ticket)
	{
		if (latest.TryGetValue(player, out var entry) && entry.Ticket == ticket && entry.State != Result.Granted)
			latest.Remove(player);
	}

	internal void Clear() => latest.Clear();
}
