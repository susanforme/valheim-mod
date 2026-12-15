using System;
using HarmonyLib;
[HarmonyPatch(typeof(Player), "PlayerAttackInput")]
internal static class SSU_PlayerAttackInput_Patch
{
	private static bool Prefix(Player __instance, float dt)
	{
		try
		{
			if (__instance != Player.m_localPlayer)
			{
				return true;
			}
			ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
			if (currentWeapon == null || currentWeapon.m_shared == null)
			{
				return true;
			}
			if (currentWeapon.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
			{
				return true;
			}
			if (!SSU_Whitelist.Match(SSU_Util.GetPrefabName(currentWeapon)))
			{
				return true;
			}
			SSU_Util.HandleSlingshotAttackInput(__instance, dt);
			return false;
		}
		catch (Exception ex)
		{
			SSU_Log.Err("SlingshotSecondaryUnlock.PlayerAttackInput error: " + ex.GetType().Name + ": " + ex.Message);
			return true;
		}
	}
}
