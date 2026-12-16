using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

internal static class OrderBook
{
	private static readonly Dictionary<string, MultiplayerIssuedLedger.Order> Orders = new Dictionary<string, MultiplayerIssuedLedger.Order>();

	internal static double ReceivedAt;

	private static float nextAsk;

	private static ZNet? listFor;

	private static bool received;

	private static string listTag = string.Empty;

	internal static bool Fresh
	{
		get
		{
			if (received && listFor == ZNet.instance && ZNet.instance != null)
			{
				return listTag == WorldTag.Current;
			}
			return false;
		}
	}

	internal static IReadOnlyCollection<MultiplayerIssuedLedger.Order> All => Orders.Values;

	internal static void Replace(IEnumerable<MultiplayerIssuedLedger.Order> list, double now)
	{
		Orders.Clear();
		foreach (MultiplayerIssuedLedger.Order item in list)
		{
			Orders[item.Token] = item;
		}
		ReceivedAt = now;
		listFor = ZNet.instance;
		listTag = WorldTag.Current;
		received = true;
	}

	internal static bool TryGet(string token, out MultiplayerIssuedLedger.Order order)
	{
		order = null;
		if (!string.IsNullOrEmpty(token))
		{
			return Orders.TryGetValue(token, out order);
		}
		return false;
	}

	internal static void Tick(Player player)
	{
		if (ZNet.instance == null)
		{
			return;
		}
		if (listFor != ZNet.instance)
		{
			Orders.Clear();
			ReceivedAt = 0.0;
			received = false;
			listFor = ZNet.instance;
			listTag = string.Empty;
			nextAsk = 0f;
		}
		if (received && listTag != WorldTag.Current)
		{
			nextAsk = 0f;
		}
		if (!(Time.unscaledTime < nextAsk))
		{
			nextAsk = Time.unscaledTime + (received ? 45f : 1f);
			if (MultiplayerAuthority.CanMutatePersistentState())
			{
				Replace(MultiplayerIssuedLedger.ActiveOrders(player.GetPlayerID()), ZNet.instance.GetTimeSeconds());
			}
			else
			{
				MultiplayerNetwork.RequestOrders(player);
			}
		}
	}

	internal static void AskSoon()
	{
		nextAsk = 0f;
	}
}
