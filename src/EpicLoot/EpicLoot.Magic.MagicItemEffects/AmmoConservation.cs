using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Magic.MagicItemEffects;

public class AmmoConservation
{
	[HarmonyPatch(typeof(Attack), "UseAmmo")]
	public static class AmmoConservation_Attack_UseAmmo_Patch
	{
		public static void Postfix(Attack __instance, ref bool __result, ItemDrop.ItemData ammoItem)
		{
			if (!__result || ammoItem == null || ammoItem.m_dropPrefab == null)
			{
				return;
			}
			Player player = __instance.m_character as Player;
			if (player == null || player != Player.m_localPlayer)
			{
				return;
			}
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.AmmoConservation, 0.01f);
			if (totalActiveMagicEffectValue != 0f && Random.value < totalActiveMagicEffectValue)
			{
				player.GetInventory().AddItem(ammoItem.m_dropPrefab, 1);
				ItemDrop.ItemData weapon = __instance.GetWeapon();
				if (weapon != null && weapon.m_shared.m_attack.m_requiresReload)
				{
					skipReload = true;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateWeaponLoading")]
	public static class AmmoConservation_Player_UpdateWeaponLoading_Patch
	{
		public static void Prefix(Player __instance)
		{
			if (skipReload)
			{
				skipReload = false;
				ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
				if (currentWeapon != null && currentWeapon.m_shared.m_attack.m_requiresReload)
				{
					__instance.SetWeaponLoaded(currentWeapon);
				}
			}
		}
	}

	private static bool skipReload;
}
