using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

public static class BowKick
{
	[HarmonyPatch(typeof(Player), "UpdateAttackBowDraw")]
	public static class Player_UpdateAttackBowDraw_Patch
	{
		private static bool Prefix(Player __instance)
		{
			return !ArcheryModule.BowKickEnabled.Value || !IsKicking(__instance);
		}
	}

	[HarmonyPatch(typeof(Player), "PlayerAttackInput")]
	public static class Player_PlayerAttackInput_Patch
	{
		private static void Prefix(Player __instance)
		{
			_useUnarmed = ShouldKick(__instance);
			if (_useUnarmed)
			{
				_kickStartTime = Time.time;
			}
		}

		private static void Finalizer()
		{
			_useUnarmed = false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetCurrentWeapon")]
	public static class Humanoid_GetCurrentWeapon_Patch
	{
		private static void Postfix(Humanoid __instance, ref ItemDrop.ItemData __result)
		{
			if (_useUnarmed && !(__instance == null) && !(__instance.m_unarmedWeapon == null) && !(Player.m_localPlayer != __instance))
			{
				__result = __instance.m_unarmedWeapon.m_itemData;
			}
		}
	}

	private const float MaxKickDuration = 2f;

	private static bool _useUnarmed;

	private static float _kickStartTime;

	private static bool ShouldKick(Player player)
	{
		if (!ArcheryModule.BowKickEnabled.Value || player == null)
		{
			return false;
		}
		if (Player.m_localPlayer != player)
		{
			return false;
		}
		if (!player.m_secondaryAttack && !player.m_secondaryAttackHold)
		{
			return false;
		}
		if (player.m_attack || player.m_attackHold || player.IsDrawingBow())
		{
			return false;
		}
		ItemDrop unarmedWeapon = player.m_unarmedWeapon;
		if (unarmedWeapon == null || unarmedWeapon.m_itemData == null || !unarmedWeapon.m_itemData.HaveSecondaryAttack())
		{
			return false;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		return currentWeapon != null && currentWeapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow && !currentWeapon.HaveSecondaryAttack();
	}

	private static bool IsKicking(Player player)
	{
		if (player == null || player.m_currentAttack == null || !player.m_currentAttackIsSecondary)
		{
			return false;
		}
		if (player.m_currentAttack.IsDone())
		{
			return false;
		}
		if (Time.time - _kickStartTime > 2f)
		{
			return false;
		}
		ItemDrop unarmedWeapon = player.m_unarmedWeapon;
		return unarmedWeapon != null && player.m_currentAttack.m_weapon == unarmedWeapon.m_itemData;
	}
}
