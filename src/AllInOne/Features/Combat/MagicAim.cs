// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class MagicAim
{
	private static AccessTools.FieldRef<Attack, Humanoid> _characterRef;

	internal static Humanoid Owner(Attack attack)
	{
		if (_characterRef == null)
		{
			_characterRef = AccessTools.FieldRefAccess<Attack, Humanoid>("m_character");
		}
		return _characterRef(attack);
	}

	internal static bool Mine(Attack attack)
	{
		Humanoid humanoid = Owner(attack);
		if (humanoid != null)
		{
			return (object)humanoid == Player.m_localPlayer;
		}
		return false;
	}

	internal static bool FliesStraight()
	{
		if (AllInOnePlugin.ArcheryTweaks != null && AllInOnePlugin.ArcheryTweaks.Value && AllInOnePlugin.ProjectileGravity != null)
		{
			return AllInOnePlugin.ProjectileGravity.Value <= 0.001f;
		}
		return false;
	}
}

[HarmonyPatch(typeof(Attack), "GetProjectileSpawnPoint")]
internal static class Patch_Attack_GetProjectileSpawnPoint
{
	private static void Postfix(Attack __instance, ref Vector3 spawnPoint, ref Vector3 aimDir)
	{
		if (AllInOnePlugin.ConvergeAim != null && AllInOnePlugin.ConvergeAim.Value && __instance.m_useCharacterFacing && MagicAim.Mine(__instance))
		{
			aimDir = MagicAim.Owner(__instance).GetAimDir(spawnPoint);
		}
	}
}

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
internal static class Patch_Attack_FireProjectileBurst
{
	private static void Prefix(Attack __instance)
	{
		if (MagicAim.Mine(__instance))
		{
			if (AllInOnePlugin.ConvergeAim != null && AllInOnePlugin.ConvergeAim.Value && MagicAim.FliesStraight())
			{
				__instance.m_launchAngle = 0f;
			}
			if (AllInOnePlugin.NoProjectileSpread != null && AllInOnePlugin.NoProjectileSpread.Value)
			{
				__instance.m_projectileAccuracy = 0f;
				__instance.m_projectileAccuracyMin = 0f;
			}
		}
	}
}
