using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestLoot
{
	internal const string Key = "it_quest";

	internal const string NoLoot = "it_noloot";

	internal static void Tag(GameObject go, string questId)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if ((bool)zNetView && zNetView.IsValid() && !string.IsNullOrEmpty(questId))
		{
			zNetView.GetZDO().Set("it_quest", questId);
			ItemDrop component = go.GetComponent<ItemDrop>();
			if ((bool)component)
			{
				component.m_autoPickup = Mine(questId);
			}
		}
	}

	internal static void NoDrops(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if ((bool)zNetView && zNetView.IsValid())
		{
			zNetView.GetZDO().Set("it_noloot", value: true);
		}
	}

	internal static bool Dropless(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if ((bool)zNetView && zNetView.IsValid())
		{
			return zNetView.GetZDO().GetBool("it_noloot");
		}
		return false;
	}

	internal static string TagOf(GameObject go)
	{
		ZNetView zNetView = (go ? go.GetComponent<ZNetView>() : null);
		if (!zNetView || !zNetView.IsValid())
		{
			return null;
		}
		string text = zNetView.GetZDO().GetString("it_quest");
		if (text.Length != 0)
		{
			return text;
		}
		return null;
	}

	internal static bool Mine(string questId)
	{
		if (!Player.m_localPlayer)
		{
			return false;
		}
		QuestDef questDef = QuestCatalog.Get(questId);
		if (questDef == null)
		{
			return true;
		}
		QuestState state = QuestProgress.GetState(questDef);
		if (state != QuestState.Active)
		{
			return state == QuestState.Done;
		}
		return true;
	}
}
