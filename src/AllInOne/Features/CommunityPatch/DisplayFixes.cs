using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetIcon")]
internal static class MissingIcon
{
	private static bool Prefix(ItemDrop.ItemData __instance, ref Sprite __result)
	{
		var icons = __instance.m_shared?.m_icons;
		if (icons != null && (uint)__instance.m_variant < (uint)icons.Length || !Rules.Icons.Value) return true;
		// Don't change the stored variant. Its original asset may be reinstalled later.
		__result = icons is { Length: > 0 } ? icons[0] : null;
		return false;
	}
}

[HarmonyPatch(typeof(PlayerClothWindShelter), "Awake")]
internal static class MissingCloth
{
	private static readonly System.Type Cloth = AccessTools.Field(typeof(PlayerClothWindShelter), "m_cloth")?.FieldType;
	private static bool Prefix(PlayerClothWindShelter __instance)
	{
		if (!Rules.Cloth.Value || Cloth == null || __instance.TryGetComponent(Cloth, out _)) return true;
		__instance.enabled = false;
		return false;
	}
}

[HarmonyPatch(typeof(MessageHud), "UpdateUnlockMsg")]
internal static class PendingUnlock
{
	private static bool Prefix(MessageHud __instance) => __instance.m_unlockMsgCount <= 0 ||
		__instance.m_unlockMsgQueue.Count > 0 || Player.m_localPlayer || !Rules.Unlock.Value;
}

[HarmonyPatch(typeof(InventoryGui), "Show")]
internal static class ContainerLayout
{
	private static void Prefix(InventoryGui __instance, Container container)
	{
		if (container && container != __instance.m_currentContainer && Rules.Grid.Value)
			__instance.m_firstContainerUpdate = true;
	}
}

[HarmonyPatch(typeof(BuildUi), nameof(BuildUi.Close))]
internal static class TabNavigation
{
	private static void Postfix(BuildUi __instance)
	{
		var tabs = __instance.m_tabHandler;
		if (!tabs || tabs.m_keybaordInput || !Rules.Tabs.Value) return;
		tabs.m_keybaordInput = true;
		var input = UnityEngine.EventSystems.EventSystem.current;
		if (input && !input.alreadySelecting && __instance.m_searchField &&
			input.currentSelectedGameObject == __instance.m_searchField.gameObject) input.SetSelectedGameObject(null);
	}
}
