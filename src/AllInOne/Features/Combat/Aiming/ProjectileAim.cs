using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Attack), "GetProjectileSpawnPoint")]
internal static class ProjectileAim
{
	internal static bool Local(Attack attack) =>
		Settings.Ready && Player.m_localPlayer && attack.m_character == Player.m_localPlayer;

	internal static bool EnhancedBow() => ArcheryModule.ConfigArrowImprovementsEnabled.Value &&
		Player.m_localPlayer.GetLeftItem()?.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow;

	private static void Postfix(Attack __instance, ref Vector3 spawnPoint, ref Vector3 aimDir)
	{
		if (!Local(__instance)) return;
		bool converge = AllInOnePlugin.ConvergeAim.Value;
		if (!EnhancedBow())
		{
			if (converge && __instance.m_useCharacterFacing)
				aimDir = __instance.m_character.GetAimDir(spawnPoint);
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
		if (__instance.m_useCharacterFacing && !converge)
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
			aimDir += ArcheryModule.ArrowAimDir.Value;
		}
	}
}

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
internal static class ProjectileBurst
{
	private static void Prefix(Attack __instance, out (bool Applied, float Velocity, float Accuracy, float Min, float Angle) __state)
	{
		__state = default;
		if (!ProjectileAim.Local(__instance)) return;
		bool enhanced = ProjectileAim.EnhancedBow() && Player.m_localPlayer.m_ammoItem != null;
		bool noSpread = AllInOnePlugin.NoProjectileSpread.Value;
		bool straight = ProjectilePolicy.ApplyGeneral(Settings.Ready, AllInOnePlugin.ArcheryTweaks.Value,
			ArcheryModule.ConfigArrowImprovementsEnabled.Value) && AllInOnePlugin.ConvergeAim.Value && AllInOnePlugin.ProjectileGravity.Value <= 0.001f;
		if (!enhanced && !noSpread && !straight) return;
		__state = (true, __instance.m_projectileVel, __instance.m_projectileAccuracy,
			__instance.m_projectileAccuracyMin, __instance.m_launchAngle);
		if (enhanced) __instance.m_projectileVel = ArcheryModule.ArrowVelocity.Value;
		__instance.m_projectileAccuracy = ProjectilePolicy.Accuracy(__state.Accuracy,
			enhanced ? ArcheryModule.ArrowAccuracy.Value : -1f, noSpread);
		if (noSpread) __instance.m_projectileAccuracyMin = 0f;
		if (straight) __instance.m_launchAngle = 0f;
	}

	private static void Finalizer(Attack __instance, (bool Applied, float Velocity, float Accuracy, float Min, float Angle) __state)
	{
		if (!__state.Applied) return;
		__instance.m_projectileVel = __state.Velocity;
		__instance.m_projectileAccuracy = __state.Accuracy;
		__instance.m_projectileAccuracyMin = __state.Min;
		__instance.m_launchAngle = __state.Angle;
	}
}
