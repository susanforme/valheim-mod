using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Blueprints;

// Keep Jötunn's shared queue ordering. Authorize the exact history entry before
// moving the queue cursor, including when another mod calls the same queue.
internal static class BlueprintUndo
{
	private sealed class Policy
	{
		internal PlanAction Action;
		internal Vector3 Point;
		internal float Radius;
	}

	private static readonly ConditionalWeakTable<UndoManager.IUndoAction, Policy> Policies = new();
	private static readonly AccessTools.FieldRef<UndoManager.UndoQueue, List<UndoManager.IUndoAction>> History =
		AccessTools.FieldRefAccess<UndoManager.UndoQueue, List<UndoManager.IUndoAction>>("History");
	private static UndoManager.IUndoAction approved;

	internal static void Add(UndoManager.IUndoAction action, PlanAction permission, Vector3 point, float radius = 0)
	{
		Policies.Add(action, new Policy { Action = PlanAction.Rune | permission, Point = point, Radius = radius });
		UndoManager.Instance.Add(Config.BlueprintUndoQueueNameConfig.Value, action);
	}

	[HarmonyPatch(typeof(UndoManager.UndoQueue), nameof(UndoManager.UndoQueue.Undo)), HarmonyPrefix]
	private static bool Undo(UndoManager.UndoQueue __instance) => Check(__instance, false);

	[HarmonyPatch(typeof(UndoManager.UndoQueue), nameof(UndoManager.UndoQueue.Redo)), HarmonyPrefix]
	private static bool Redo(UndoManager.UndoQueue __instance) => Check(__instance, true);

	private static bool Check(UndoManager.UndoQueue queue, bool redo)
	{
		int index = queue.GetIndex() + (redo ? 1 : 0);
		var history = History(queue);
		if (index < 0 || index >= history.Count) return true;
		var entry = history[index];
		if (entry == approved || !Policies.TryGetValue(entry, out var policy)) return true;
		PlanAuthority.Run(policy.Action, policy.Point, () =>
		{
			if (queue.GetIndex() + (redo ? 1 : 0) != index || History(queue).Count <= index ||
				History(queue)[index] != entry || !PlanAuthority.Rune) return;
			approved = entry;
			try
			{
				if (redo) queue.Redo();
				else queue.Undo();
			}
			finally { approved = null; }
		}, policy.Radius);
		return false;
	}
}
