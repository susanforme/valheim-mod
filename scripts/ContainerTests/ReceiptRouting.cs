using System;
using AllInOne.Logistics;

namespace AllInOne.MultiUser
{
	internal static partial class ChestAuthority
	{
		private enum Message { Acknowledge, Forget }
		private static Message Packet(Message message, int id, string token) => message;
		private static bool InFlight(int id) => false;
		private static void Forget(ZDO chest, string token)
		{
			if (!chest.IsOwner()) throw new Exception("A non-owner mutated a receipt");
			chest.Receipts = chest.Receipts.Replace(token, "");
		}

		private static void Send(ZRpc rpc, Message kind)
		{
			if (rpc == null) return;
			if (kind == Message.Forget) ++rpc.Forget;
			else ++rpc.Confirmed;
		}

		internal static void VerifyCleanup(Action<bool, string> check)
		{
			VehicleAccess.Moving = LogisticsModule.Lease = false;
			var token = new string('a', 48);
			var other = new string('b', 48);
			var chest = ZDOMan.instance.Chest = new ZDO { Owned = true, Sender = 42, Receipts = token + other };
			var requester = new ZRpc();
			var reconnect = new ZRpc();
			var first = new ZRpc();
			var second = new ZRpc();
			ZNet.instance.Peers[42] = new(first);
			ZNet.instance.Peers[43] = new(second);
			var missing = new string('c', 48);
			check(!ChestRequests.OwnerGone(chest) && PendingResult(chest, missing, 0, first) == null,
				"A delayed receipt was treated as a rejection");
			ZNet.instance.Peers.Remove(42);
			check(ChestRequests.OwnerGone(chest) && !ChestRequests.CanClaim(chest) &&
				PendingResult(chest, token, 0, first) == true && PendingResult(chest, missing, 0, first) == false,
				"A departed owner blocked settlement or lost its committed receipt");
			var abandoned = new LogisticsLease(chest, abandoned: true);
			check(abandoned.Current(99) && !abandoned.NeedsHandoff, "Material lease waited on a departed peer");
			ZNet.instance.Peers[42] = new(reconnect);
			check(!abandoned.Current(99) && PendingResult(chest, missing, 0, first) == false &&
				new LogisticsLease(chest).NeedsHandoff, "Reconnected owner inherited an obsolete permit");
			ZNet.instance.Peers[42] = new(first);
			check(!Committed(chest, token.Substring(16) + other.Substring(0, 16)), "Matched across receipts");
			BeginCleanup(1, token, requester, 1);
			BeginCleanup(1, token, requester, 1);
			Cleanup.Tick(1.9f, Retire);
			check(first.Forget == 1 && requester.Confirmed == 0, "Premature or duplicate receipt acknowledgement");
			// The previous owner could not see the receipt. Retry against the new owner.
			chest.Sender = 43;
			BeginCleanup(1, token, reconnect, 1.95f);
			Cleanup.Tick(2, Retire);
			check(first.Forget == 1 && second.Forget == 1 && reconnect.Confirmed == 0, "Wrong peer after handoff");
			chest.Receipts = other;
			Cleanup.Tick(3, Retire);
			check(reconnect.Confirmed == 1 && requester.Confirmed == 0, "Missing confirmation for reconnected requester");
			Cleanup.Tick(4, Retire);
			check(second.Forget == 1 && reconnect.Confirmed == 1, "Kept retrying after success");
			BeginCleanup(1, token, reconnect, 5);
			check(reconnect.Confirmed == 2 && chest.Receipts == other, "Lost confirmation should only echo success");

			chest.Receipts = other + token;
			BeginCleanup(1, token, null, 6);
			chest.Owned = false;
			LogisticsModule.Lease = true;
			Cleanup.Tick(7, Retire);
			check(!chest.Owned && chest.Receipts == other + token, "Claimed an active lease");
			LogisticsModule.Lease = false;
			Cleanup.Tick(8, Retire);
			check(chest.IsOwner() && chest.Receipts == other && Client.ChestTransfers.Count == 1,
				"Host failed to retire only the delivered receipt");
			chest.SetOwner(44);
			chest.Receipts += token;
			BeginCleanup(1, token, requester, 6);
			check(chest.IsOwner() && chest.Receipts == other && requester.Confirmed == 1,
				"Cleanup stalled on a departed owner outside the active area");

			var client = new ReceiptQueue(4);
			for (int i = 0; i < 20; i++) client.Add(1, i.ToString(), null, 0);
			int calls = 0;
			void Confirm(int id, string key, ZRpc rpc)
			{
				check(!client.Complete(2, key) && client.Complete(id, key), "Wrong chest confirmed");
				calls++;
			}
			client.Tick(4, Confirm);
			check(calls == 16, "Unbounded receipt retries");
			client.Tick(4, Confirm);
			client.Tick(9, Confirm);
			check(calls == 20, "Loopback removed a different retry");
			client.Add(1, token, null, 10);
			client.Clear();
			client.Tick(15, Confirm);
			check(calls == 20, "Leftover receipt crossed sessions");
			Console.WriteLine("Chest receipt ownership changes, retries, reconnect, host, lock and session cleanup passed.");
		}
	}
}

namespace AllInOne.MultiUser.Client
{
	internal static class ChestTransfers
	{
		internal static int Count;
		internal static void Confirmed(int id, string token) => Count++;
	}
}
