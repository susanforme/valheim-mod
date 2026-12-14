using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Player), "UpdateCrouch")]
public static class Player_UpdateCrouch_Patch
{
	private static void Postfix(Player __instance)
	{
		if (ArcheryModule.ConfigCrouchBowDrawEnabled.Value && __instance.m_crouchToggled)
		{
			ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
			if (currentWeapon != null && currentWeapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow && (__instance.IsDrawingBow() || __instance.InAttack()))
			{
				__instance.m_zanim.SetBool(Player.s_crouching, value: true);
			}
		}
	}
}
