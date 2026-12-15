using System;
using HarmonyLib;
[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
internal static class SAP_Attack_OnAttackTrigger_Patch
{
	private static void Postfix(Attack __instance)
	{
		try
		{
			if (__instance == null || __instance.m_attackType != Attack.AttackType.Projectile)
			{
				return;
			}
			int projectiles = __instance.m_projectiles;
			if (projectiles <= 1)
			{
				return;
			}
			ItemDrop.ItemData weapon = SAP_Util.GetWeapon(__instance);
			if (weapon == null || weapon.m_shared == null || string.IsNullOrEmpty(weapon.m_shared.m_ammoType) || !SSU_Whitelist.Match(SAP_Util.GetPrefabName(weapon)))
			{
				return;
			}
			Player player = SAP_Util.GetCharacter(__instance) as Player;
			if (player == null)
			{
				return;
			}
			ItemDrop.ItemData ammoItem = SAP_Util.GetAmmoItem(__instance);
			if (ammoItem != null)
			{
				int num = projectiles - 1;
				if (num > 0)
				{
					player.GetInventory()?.RemoveItem(ammoItem, num);
				}
			}
		}
		catch (Exception ex)
		{
			SAP_Log.Err("SlingshotAmmoPatch.OnAttackTrigger error: " + ex.GetType().Name + ": " + ex.Message);
		}
	}
}
