using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestGuards
{
	internal const string Flag = "it_guard";

	internal static void Mark(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		(zNetView ? zNetView.GetZDO() : null)?.Set("it_guard", value: true);
	}

	internal static bool IsGuard(Character c)
	{
		ZNetView zNetView = (c ? c.GetComponent<ZNetView>() : null);
		return (zNetView ? zNetView.GetZDO() : null)?.GetBool("it_guard") ?? false;
	}
}
