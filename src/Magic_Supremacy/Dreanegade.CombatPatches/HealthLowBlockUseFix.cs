using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dreanegade.CombatPatches;

public static class HealthLowBlockUseFix
{
	[HarmonyPatch(typeof(Attack), "Start")]
	public static class Attack_Start_HealthLowBlockUse_Patch
	{
		private static bool Prefix(Attack __instance, Humanoid character, Rigidbody body, ZSyncAnimation zanim, CharacterAnimEvent animEvent, VisEquipment visEquipment, ItemDrop.ItemData weapon, Attack previousAttack, float timeSinceLastAttack, float attackDrawPercentage, ref bool __result)
		{
			try
			{
				if (!(character is Player player))
				{
					return true;
				}
				if (weapon == null || weapon.m_dropPrefab == null)
				{
					return true;
				}
				string prefabName = Utils.GetPrefabName(weapon.m_dropPrefab);
				if (!PatchedWeapons.Contains(prefabName))
				{
					return true;
				}
				if (AttackGetAttackHealthMethod == null || AttackHealthLowBlockUseField == null || AttackCharacterField == null || AttackWeaponField == null)
				{
					return true;
				}
				if (!(bool)AttackHealthLowBlockUseField.GetValue(__instance))
				{
					return true;
				}
				AttackCharacterField.SetValue(__instance, character);
				AttackWeaponField.SetValue(__instance, weapon);
				float num = (float)AttackGetAttackHealthMethod.Invoke(__instance, null);
				if (num <= 0f)
				{
					return true;
				}
				if (!player.HaveHealth(num + 0.1f))
				{
					Hud.instance.FlashHealthBar();
					__result = false;
					return false;
				}
				return true;
			}
			catch (Exception arg)
			{
				Debug.LogError($"[HealthLowBlockUseFix] Error in Attack.Start prefix: {arg}");
				return true;
			}
		}
	}

	public static readonly HashSet<string> PatchedWeapons = new HashSet<string> { "StaffBloodcallerHeal_DO", "StaffBloodcallerShotgun_DO" };
	private static readonly MethodInfo AttackGetAttackHealthMethod = AccessTools.Method(typeof(Attack), "GetAttackHealth");
	private static readonly FieldInfo AttackHealthLowBlockUseField = AccessTools.Field(typeof(Attack), "m_attackHealthLowBlockUse");
	private static readonly FieldInfo AttackCharacterField = AccessTools.Field(typeof(Attack), "m_character");
	private static readonly FieldInfo AttackWeaponField = AccessTools.Field(typeof(Attack), "m_weapon");
}
