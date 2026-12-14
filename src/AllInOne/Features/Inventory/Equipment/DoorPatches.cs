using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Equipment;

public static class DoorPatches
{
	[HarmonyPatch(typeof(Door), "HaveKey")]
	private static class HaveDoorKeyPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Door __instance, Humanoid player, bool matchWorldLevel, ref bool __result)
		{
			if ((__instance == null) | __result)
			{
				return;
			}
			Player player2 = (player as Player) ?? Player.m_localPlayer;
			if (player2 == null || !player2.IsBackpackEquipped())
			{
				return;
			}
			if (__instance.m_keyItem == null)
			{
				__result = true;
				return;
			}
			string text = __instance.m_keyItem.m_itemData?.m_shared?.m_name;
			if (!string.IsNullOrEmpty(text))
			{
				Inventory inventory = player2.GetEquippedBackpack()?.GetInventory();
				if (inventory != null && inventory.HaveItem(text, matchWorldLevel))
				{
					__result = true;
				}
			}
		}
	}
}
