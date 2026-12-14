// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Projectile), "Setup")]
internal static class ProjectileSetup
{
	private static void Prefix(Projectile __instance, Character owner, ref Vector3 velocity, ItemDrop.ItemData item,
		ItemDrop.ItemData ammo, out float __state)
	{
		__state = 1f;
		if (!Settings.Ready || !__instance || !owner || owner != Player.m_localPlayer) return;
		bool enhanced = ArcheryModule.ConfigArrowImprovementsEnabled.Value;
		if (ProjectilePolicy.ApplyGeneral(Settings.Ready, AllInOnePlugin.ArcheryTweaks.Value, enhanced))
		{
			velocity *= AllInOnePlugin.ProjectileVelocity.Value;
			__state = AllInOnePlugin.ProjectileGravity.Value;
		}
		if (item?.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow) return;
		if (enhanced && RetrieveArrows.IsVanillaArrowProjectile(__instance))
			__instance.m_gravity = ArcheryModule.ArrowGravity.Value;
		if (ArcheryModule.ConfigRetrievableArrowsEnabled.Value)
			RetrieveArrows.Prepare(__instance, Player.m_localPlayer, ammo);
	}

	private static void Postfix(Projectile __instance, float __state, bool __runOriginal)
	{
		if (__runOriginal && __instance && !Mathf.Approximately(__state, 1f)) __instance.m_gravity *= __state;
	}
}
