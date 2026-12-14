using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

[HarmonyPatch(typeof(Attack), "GetProjectileSpawnPoint")]
public static class Attack_GetProjectileSpawnPoint_Patch
{
	public static void Postfix(ref Attack __instance, ref Vector3 spawnPoint, ref Vector3 aimDir)
	{
		if (!AllInOne.Settings.Ready || !Player.m_localPlayer || __instance.m_character != Player.m_localPlayer || !BetterArchery.ConfigArrowImprovementsEnabled.Value)
		{
			return;
		}
		ItemDrop.ItemData leftItem = Player.m_localPlayer.GetLeftItem();
		if (leftItem == null || leftItem.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			return;
		}
		Transform leftHand = __instance.m_character.m_visEquipment.m_leftHand;
		Transform transform = __instance.m_character.transform;
		spawnPoint = leftHand.position;
		aimDir = __instance.m_character.GetAimDir(spawnPoint);
		if (aimDir.y <= -0.8f)
		{
			leftHand = __instance.GetAttackOrigin();
			spawnPoint = leftHand.position + transform.up * __instance.m_attackHeight + transform.forward * 0.7f + transform.right * __instance.m_attackOffset;
			aimDir = __instance.m_character.GetAimDir(spawnPoint);
		}
		if (__instance.m_useCharacterFacing)
		{
			Vector3 forward = Vector3.forward;
			if (__instance.m_useCharacterFacingYAim)
			{
				forward.y = aimDir.y;
			}
			aimDir = transform.TransformDirection(forward);
		}
		ItemDrop.ItemData ammoItem = Player.m_localPlayer.m_ammoItem;
		if (ammoItem != null && (bool)ammoItem.m_shared.m_attack.m_attackProjectile)
		{
			aimDir += BetterArchery.ArrowAimDir.Value;
		}
	}
}
