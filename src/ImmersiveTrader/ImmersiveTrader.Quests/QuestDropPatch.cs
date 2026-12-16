using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Humanoid), "DropItem")]
internal static class QuestDropPatch
{
	private static void Prefix(ItemDrop.ItemData item, out bool __state)
	{
		__state = false;
		ItemDrop.ItemData.SharedData sharedData = item?.m_shared;
		if (sharedData != null && sharedData.m_questItem)
		{
			string text = (item.m_dropPrefab ? item.m_dropPrefab.name : null);
			if (text != null && ItemKit.RoleOf(text, sharedData) == ItemRole.Quest)
			{
				sharedData.m_questItem = false;
				__state = true;
			}
		}
	}

	private static void Finalizer(ItemDrop.ItemData item, bool __state)
	{
		if (__state && item?.m_shared != null)
		{
			item.m_shared.m_questItem = true;
		}
	}
}
