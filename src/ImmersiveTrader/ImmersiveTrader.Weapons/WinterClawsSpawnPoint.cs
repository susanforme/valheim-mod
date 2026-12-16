using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Attack), "GetProjectileSpawnPoint")]
internal static class WinterClawsSpawnPoint
{
	private static readonly AccessTools.FieldRef<Attack, ItemDrop.ItemData> Weapon = AccessTools.FieldRefAccess<Attack, ItemDrop.ItemData>("m_weapon");

	private static readonly AccessTools.FieldRef<Attack, Humanoid> Owner = AccessTools.FieldRefAccess<Attack, Humanoid>("m_character");

	private static void Postfix(Attack __instance, ref Vector3 spawnPoint, ref Vector3 aimDir)
	{
		ItemDrop.ItemData itemData = Weapon(__instance);
		Humanoid humanoid = Owner(__instance);
		if (itemData != null && !(humanoid == null) && !(humanoid != Player.m_localPlayer) && !(itemData.m_shared.m_name != WinterClaws.ItemName) && __instance.m_attackType == Attack.AttackType.Projectile)
		{
			int num = WinterClaws.Count();
			RaycastHit hitInfo = default;
			if (((ScrollFx.PlateShard(num, out var position, out var shown) && !(shown < 0.02f)) || ScrollFx.PlateShard(num - 1, out position, out shown)) && !Physics.Linecast(humanoid.GetCenterPoint(), position, out hitInfo, LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small")))
			{
				spawnPoint = position;
				aimDir = humanoid.GetAimDir(position);
			}
		}
	}
}
