using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
internal static class QuestMoveDropPatch
{
	private static readonly FieldInfo CurrentContainer = AccessTools.Field(typeof(InventoryGui), "m_currentContainer");

	private static void Prefix(InventoryGui __instance, ItemDrop.ItemData item, InventoryGrid.Modifier mod, out bool __state)
	{
		__state = false;
		if (mod == InventoryGrid.Modifier.Move && item?.m_shared != null && item.m_shared.m_questItem)
		{
			string text = (item.m_dropPrefab ? item.m_dropPrefab.name : null);
			if (text != null && ItemKit.RoleOf(text, item.m_shared) == ItemRole.Quest && (!(CurrentContainer != null) || CurrentContainer.GetValue(__instance) == null))
			{
				item.m_shared.m_questItem = false;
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
