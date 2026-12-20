// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal enum HandoffUse : byte { Craft, Stack, Restock, Automation, Feed }

internal static class ChestHandoff
{
	private const float AskTimeout = 3f, Settle = .4f, Retry = 5f;
	private static readonly Dictionary<Container, (int Serial, long Owner, float Until)> Requests = new();
	private static readonly List<Container> Dead = new();
	private static int serial;
	private static float lastPrune;

	internal static void Reset()
	{
		Requests.Clear();
		Dead.Clear();
		lastPrune = 0;
	}

	internal static bool Waiting(Container box) => box && Requests.TryGetValue(box, out var request) &&
		request.Serial != 0 && Time.time < request.Until;

	internal static bool Acquire(Container box, HandoffUse use = HandoffUse.Craft)
	{
		if (!box) return false;
		var view = ContainerScanner.GetNView(box);
		if (!view || !view.IsValid() || MultiUser.ChestRequests.Blocked(view.GetZDO())) return false;
		if (Requests.TryGetValue(box, out var request) && request.Serial == -1 && Time.time < request.Until)
			return false;
		if (!view.IsOwner() && MultiUser.ChestRequests.CanClaim(view.GetZDO())) view.ClaimOwnership();
		if (!view.IsOwner())
		{
			Ask(box, view, null, use);
			return false;
		}
		Requests.Remove(box);
		ContainerScanner.Refresh(box);
		return box && view && view.IsValid() && view.IsOwner() && !MultiUser.ChestRequests.Blocked(view.GetZDO());
	}

	internal static void Prefetch(Container box, ZNetView actor) =>
		Prefetch(box, HandoffUse.Automation, actor);

	internal static void Prefetch(Container box, HandoffUse use = HandoffUse.Stack, ZNetView actor = null)
	{
		var view = ContainerScanner.GetNView(box);
		if (view && view.IsValid() && !view.IsOwner() && !MultiUser.ChestRequests.Blocked(view.GetZDO()))
			Ask(box, view, actor, use);
	}

	private static void Ask(Container box, ZNetView view, ZNetView actor, HandoffUse use)
	{
		if (!view.GetZDO().HasOwner() || Game.instance == null) return;
		if (Requests.TryGetValue(box, out var previous))
		{
			if (Time.time < previous.Until) return;
			if (previous.Serial > 0)
			{
				Requests[box] = (0, 0, Time.time + Retry);
				return;
			}
		}
		Prune();
		int token = serial = serial == int.MaxValue ? 1 : serial + 1;
		Requests[box] = (token, view.GetZDO().GetOwner(), Time.time + AskTimeout);
		HandoffProtocol.Request(view, token, actor, use);
	}

	internal static bool Reply(Container box, long sender, int token, bool granted)
	{
		if (!box || token <= 0 || !Requests.TryGetValue(box, out var pending) ||
			pending.Serial != token || pending.Owner != sender || Time.time >= pending.Until) return false;
		Requests[box] = granted ? (-1, 0, Time.time + Settle) : (0, 0, Time.time + Retry);
		return true;
	}

	private static void Prune()
	{
		if (Time.time - lastPrune < 30f) return;
		lastPrune = Time.time;
		foreach (var pair in Requests)
			if (!pair.Key || Time.time > pair.Value.Until + 60f) Dead.Add(pair.Key);
		foreach (var box in Dead) Requests.Remove(box);
		Dead.Clear();
	}
}
