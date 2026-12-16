using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestKillRange
{
	internal const float Range = 100f;

	private static readonly Dictionary<string, float> last = new Dictionary<string, float>();

	internal static void Watch(Player player, QuestDef q, string key)
	{
		Vector3? vector = QuestObjectives.PositionOf(q, key);
		if (vector.HasValue)
		{
			last[q.Id + "." + key] = QuestObjectives.Flat(vector.Value, player.transform.position);
		}
	}

	internal static bool Missed(QuestDef q, string key)
	{
		if (!last.TryGetValue(q.Id + "." + key, out var value) || !(value > 100f))
		{
			return QuestProgress.Var(q, key + ".stolen") != null;
		}
		return true;
	}

	internal static void Forget(QuestDef q, string key)
	{
		last.Remove(q.Id + "." + key);
	}

	internal static void Tell(Player player)
	{
		if ((bool)player)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("It died without you (too far from you, or to another monster). Another one comes."));
		}
	}
}
