// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Projectile), "Setup")]
internal static class Patch_Projectile_Setup
{
	private static bool AppliesTo(Character owner)
	{
		if (!Settings.Ready || !AllInOnePlugin.ArcheryTweaks.Value || BetterArchery.BetterArchery.ConfigArrowImprovementsEnabled.Value)
		{
			return false;
		}
		if (owner == null)
		{
			return false;
		}
		return (object)owner == Player.m_localPlayer;
	}

	private static void Prefix(Character owner, ref Vector3 velocity)
	{
		if (AppliesTo(owner))
		{
			float value = AllInOnePlugin.ProjectileVelocity.Value;
			if (!Mathf.Approximately(value, 1f))
			{
				velocity *= value;
			}
		}
	}

	private static void Postfix(Projectile __instance, Character owner)
	{
		if (AppliesTo(owner) && !(__instance == null))
		{
			float value = AllInOnePlugin.ProjectileGravity.Value;
			if (!Mathf.Approximately(value, 1f))
			{
				__instance.m_gravity *= value;
			}
		}
	}
}
