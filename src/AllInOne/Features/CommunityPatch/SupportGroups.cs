using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Keep membership attached to the actual tile. A moved piece can belong to
// a different tile by the time OnDestroy runs. Never infer how it subscribed
// from the current setting, which may have changed during play.
[HarmonyPatch(typeof(WearNTear))]
internal static class SupportGroups
{
	private sealed class Group
	{
		internal readonly Dictionary<WearNTear, Action> Members = new();
		private List<Action> pending;

		internal void ClearSupport()
		{
			// Preserve multicast snapshot semantics, including reentrant callbacks.
			var calls = pending ?? new List<Action>(Members.Count);
			pending = null;
			try
			{
				foreach (var call in Members.Values) calls.Add(call);
				foreach (var call in calls) call();
			}
			finally { calls.Clear(); pending = calls; }
		}
	}

	private static readonly ConditionalWeakTable<Heightmap, Group> Tiles = new();
	private static bool addPatched, removePatched, compatible;

	internal static void Check()
	{
		compatible = addPatched && removePatched && QueryHooks.Compatible(typeof(WearNTear), "Start", "OnDestroy");
		if (!compatible)
		{
			QueryHooks.Warn(typeof(WearNTear), "Start");
			QueryHooks.Warn(typeof(WearNTear), "OnDestroy");
		}
	}

	internal static void Add(Heightmap map, Action callback)
	{
		if (!compatible || !Rules.SupportGroups.Active() || callback.Target is not WearNTear piece ||
			callback.Method.Name != "ClearCachedSupport")
		{
			map.m_clearConnectedWearNTearCache += callback;
			return;
		}
		if (!Tiles.TryGetValue(map, out var group))
		{
			group = new Group();
			Tiles.Add(map, group);
			map.m_clearConnectedWearNTearCache += group.ClearSupport;
		}
		group.Members[piece] = callback;
	}

	internal static void Remove(Heightmap map, Action callback)
	{
		if (callback.Target is WearNTear piece && Tiles.TryGetValue(map, out var group) &&
			group.Members.TryGetValue(piece, out var member) && member == callback)
		{
			group.Members.Remove(piece);
			if (group.Members.Count == 0)
			{
				map.m_clearConnectedWearNTearCache -= group.ClearSupport;
				Tiles.Remove(map);
			}
			return;
		}
		map.m_clearConnectedWearNTearCache -= callback;
	}

	[HarmonyTranspiler, HarmonyPatch("Start")]
	private static IEnumerable<CodeInstruction> Attach(IEnumerable<CodeInstruction> instructions) =>
		Redirect(instructions, true);

	[HarmonyTranspiler, HarmonyPatch("OnDestroy")]
	private static IEnumerable<CodeInstruction> Detach(IEnumerable<CodeInstruction> instructions) =>
		Redirect(instructions, false);

	private static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions, bool add)
	{
		var code = new List<CodeInstruction>(instructions);
		var evt = typeof(Heightmap).GetEvent(nameof(Heightmap.m_clearConnectedWearNTearCache));
		var method = add ? evt?.GetAddMethod() : evt?.GetRemoveMethod();
		bool found = method != null && QueryHooks.Replace(code, method, typeof(SupportGroups), add ? nameof(Add) : nameof(Remove));
		if (add) addPatched = found;
		else removePatched = found;
		return code;
	}
}
