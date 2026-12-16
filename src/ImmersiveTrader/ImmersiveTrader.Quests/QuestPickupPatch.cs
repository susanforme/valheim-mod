using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Humanoid), "Pickup", new Type[]
{
	typeof(GameObject),
	typeof(bool),
	typeof(bool)
})]
internal static class QuestPickupPatch
{
	internal static bool IsQuestPrefab(string name)
	{
		return ItemKit.BelongsToQuests(name);
	}

	private static bool Prefix(Humanoid __instance, GameObject go)
	{
		Player player = __instance as Player;
		if (player == null || go == null)
		{
			return true;
		}
		ItemDrop component = go.GetComponent<ItemDrop>();
		if (component == null || component.m_itemData == null || component.m_itemData.m_shared == null)
		{
			return true;
		}
		ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
		if (!IsQuestPrefab(Utils.GetPrefabName(go)))
		{
			return true;
		}
		long num = QuestMarkers.OwnerOf(go);
		if (num != 0L && num != player.GetPlayerID())
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("This belongs to someone else's quest."));
			return false;
		}
		if (shared.m_questItem)
		{
			player.RemoveUniqueKey(shared.m_name);
		}
		return true;
	}
}
