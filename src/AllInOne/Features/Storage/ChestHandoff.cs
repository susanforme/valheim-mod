// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class ChestHandoff
{
	private const float AskTimeout = 3f;

	private const float Settle = 0.4f;

	private const float Retry = 5f;

	private static readonly Dictionary<Container, float> Asked = new Dictionary<Container, float>();

	private static readonly Dictionary<Container, float> Granted = new Dictionary<Container, float>();

	private static readonly Dictionary<Container, float> Denied = new Dictionary<Container, float>();

	private static readonly Dictionary<Container, float> FirstFail = new Dictionary<Container, float>();

	private static float _lastPrune;

	private static readonly List<Container> Dead = new List<Container>();

	internal static void Reset()
	{
		Asked.Clear();
		Granted.Clear();
		Denied.Clear();
		FirstFail.Clear();
		Dead.Clear();
		_lastPrune = 0;
	}

	internal static bool Acquire(Container c)
	{
		bool num = TryAcquire(c);
		if (num)
		{
			FirstFail.Remove(c);
			return num;
		}
		if (c != null && !FirstFail.ContainsKey(c))
		{
			FirstFail[c] = Time.time;
		}
		return num;
	}

	internal static float BusyFor(Container c)
	{
		if (!(c != null) || !FirstFail.TryGetValue(c, out var value))
		{
			return 0f;
		}
		return Time.time - value;
	}

	internal static void Prefetch(Container c)
	{
		ZNetView nView = ContainerScanner.GetNView(c);
		if (!(nView == null) && nView.IsValid() && !nView.IsOwner() && nView.GetZDO().HasOwner() &&
			!MultiUser.ChestRequests.Blocked(nView.GetZDO()))
		{
			Ask(c, nView);
		}
	}

	private static bool TryAcquire(Container c)
	{
		if (c == null)
		{
			return false;
		}
		ZNetView nView = ContainerScanner.GetNView(c);
		if (nView == null || !nView.IsValid() || MultiUser.ChestRequests.Blocked(nView.GetZDO()))
		{
			return false;
		}
		if (Granted.TryGetValue(c, out var value))
		{
			if (Time.time - value < 0.4f)
			{
				return false;
			}
			if (!nView.IsOwner() && Time.time - value < 3f)
			{
				return false;
			}
			Granted.Remove(c);
		}
		if (nView.IsOwner() || MultiUser.ChestRequests.CanClaim(nView.GetZDO()))
		{
			if (!nView.IsOwner()) nView.ClaimOwnership();
			if (!nView.IsOwner()) return false;
			Asked.Remove(c);
			ContainerScanner.Refresh(c);
			return c && nView && nView.IsValid() && nView.IsOwner() &&
				!MultiUser.ChestRequests.Blocked(nView.GetZDO());
		}
		if (Denied.TryGetValue(c, out value))
		{
			if (Time.time - value < 5f)
			{
				return false;
			}
			Denied.Remove(c);
		}
		if (Asked.TryGetValue(c, out value))
		{
			if (Time.time - value < 3f)
			{
				return false;
			}
			Asked.Remove(c);
			// Silence is not a grant. Never seize an occupied peer's object on timeout.
			Denied[c] = Time.time;
			return false;
		}
		Ask(c, nView);
		return false;
	}

	private static void Ask(Container c, ZNetView nview)
	{
		if ((!Asked.TryGetValue(c, out var value) || !(Time.time - value < 3f)) && !Granted.ContainsKey(c) && (!Denied.TryGetValue(c, out value) || !(Time.time - value < 5f)) && !(Game.instance == null))
		{
			Prune();
			Asked[c] = Time.time;
			nview.InvokeRPC("RPC_RequestStack", Game.instance.GetPlayerProfile().GetPlayerID());
		}
	}

	internal static bool OnStackResponse(Container c, bool granted)
	{
		if (c == null || !Asked.Remove(c))
		{
			return false;
		}
		if (granted)
		{
			Granted[c] = Time.time;
		}
		else
		{
			Denied[c] = Time.time;
		}
		return true;
	}

	private static void Prune()
	{
		if (!(Time.time - _lastPrune < 30f))
		{
			_lastPrune = Time.time;
			Clean(Asked, 60f);
			Clean(Granted, 60f);
			Clean(Denied, 60f);
			Clean(FirstFail, float.MaxValue);
		}
	}

	private static void Clean(Dictionary<Container, float> d, float maxAge)
	{
		Dead.Clear();
		foreach (KeyValuePair<Container, float> item in d)
		{
			if (item.Key == null || Time.time - item.Value > maxAge)
			{
				Dead.Add(item.Key);
			}
		}
		for (int i = 0; i < Dead.Count; i++)
		{
			d.Remove(Dead[i]);
		}
	}
}
