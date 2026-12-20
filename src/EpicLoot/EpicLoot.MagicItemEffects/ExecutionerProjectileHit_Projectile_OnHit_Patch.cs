using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public class ExecutionerProjectileHit_Projectile_OnHit_Patch
{
	[UsedImplicitly]
	private static void Prefix(Projectile __instance)
	{
		if (__instance.m_nview != null)
		{
			ZDO zDO = __instance.m_nview.GetZDO();
			if (zDO != null)
			{
				ExecutionerCheckDamage_Character_Damage_Patch.ExecutionerMultiplier = zDO.GetFloat("epic loot executioner multiplier", 1f);
			}
		}
	}

	[UsedImplicitly]
	private static void Finalizer()
	{
		ExecutionerCheckDamage_Character_Damage_Patch.ExecutionerMultiplier = null;
	}
}
