using System;
using System.Collections.Generic;

namespace AllInOne.MultiUser;

// Only cleanup is retried. Neither the inventory change nor delivery may run twice.
// Each endpoint has its own queue, including when the host plays locally.
internal sealed class ReceiptQueue(float interval)
{
	private readonly Queue<(string Token, float At)> due = new();
	private readonly Dictionary<string, (ZDOID Chest, ZRpc Peer)> waiting = new();

	internal void Clear()
	{
		due.Clear();
		waiting.Clear();
	}

	internal bool Add(ZDOID chest, string token, ZRpc peer, float now)
	{
		if (waiting.TryGetValue(token, out var prior))
		{
			// The character may be reconnecting with a different RPC.
			if (prior.Chest == chest) waiting[token] = (chest, peer);
			return false;
		}
		waiting.Add(token, (chest, peer));
		due.Enqueue((token, now + interval));
		return true;
	}

	internal bool Complete(ZDOID chest, string token)
	{
		if (!waiting.TryGetValue(token, out var item) || item.Chest != chest) return false;
		waiting.Remove(token);
		if (waiting.Count == 0) due.Clear();
		return true;
	}

	internal void Tick(float now, Action<ZDOID, string, ZRpc> retry)
	{
		// Bound a reconnect burst, even for a full warehouse batch.
		for (int i = 0; i < 16 && due.Count > 0 && due.Peek().At <= now; i++)
		{
			var token = due.Dequeue().Token;
			if (!waiting.TryGetValue(token, out var item)) continue;
			// A loopback confirmation can remove the entry inside the callback.
			due.Enqueue((token, now + interval));
			retry(item.Chest, token, item.Peer);
		}
	}
}

internal static partial class ChestAuthority
{
	private static readonly ReceiptQueue Cleanup = new(1f);

	// Once the original peer has been removed its ZDO updates cannot arrive.
	// A replicated receipt still wins, even after an ownership change.
	private static bool? PendingResult(ZDO chest, string token, int revision, ZRpc owner)
	{
		if (Committed(chest, token)) return true;
		if (chest == null || !chest.IsValid() || chest.OwnerRevision != revision ||
			ZNet.instance.GetPeer(chest.GetOwner())?.m_rpc != owner) return false;
		return null;
	}

	private static void BeginCleanup(ZDOID id, string token, ZRpc rpc, float now)
	{
		var zdo = ZDOMan.instance.GetZDO(id);
		if (!Committed(zdo, token)) Confirm(id, token, rpc);
		else if (Cleanup.Add(id, token, rpc, now)) Retire(id, token, rpc);
	}

	private static bool Committed(ZDO chest, string token)
	{
		if (chest == null || !chest.IsValid()) return false;
		string receipts = chest.GetString(SaveKeys.ChestReceipts);
		for (int i = 0; i + 48 <= receipts.Length; i += 48)
			if (string.CompareOrdinal(receipts, i, token, 0, 48) == 0) return true;
		return false;
	}

	// The owner can receive Forget before the transaction ZDO or lose ownership
	// before it processes the request. Only the replicated record proves cleanup.
	private static void Retire(ZDOID id, string token, ZRpc requester)
	{
		var zdo = ZDOMan.instance.GetZDO(id);
		if (Committed(zdo, token))
		{
			if (ChestRequests.Blocked(zdo) || InFlight(id)) return;
			if (!zdo.HasOwner() || ChestRequests.OwnerGone(zdo)) zdo.SetOwner(ZNet.GetUID());
			if (!zdo.IsOwner())
			{
				Send(ZNet.instance.GetPeer(zdo.GetOwner())?.m_rpc, Packet(Message.Forget, id, token));
				return;
			}
			Forget(zdo, token);
		}
		Confirm(id, token, requester);
	}

	private static void Confirm(ZDOID id, string token, ZRpc requester)
	{
		Cleanup.Complete(id, token);
		if (requester == null) Client.ChestTransfers.Confirmed(id, token);
		else Send(requester, Packet(Message.Acknowledge, id, token));
	}
}
