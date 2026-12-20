using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public class ModifyStaggerDamageProjectileHit_Projectile_OnHit_Patch
{
	[UsedImplicitly]
	private static void Prefix(Projectile __instance)
	{
		if (__instance.m_nview == null)
		{
			ModifyStaggerDamage_Character_Damage_Patch.HandlingProjectileDamage = null;
		}
		else
		{
			ModifyStaggerDamage_Character_Damage_Patch.HandlingProjectileDamage = __instance.m_nview.GetZDO()?.GetFloat("epic loot modify stagger damage", 1f);
		}
	}

	[UsedImplicitly]
	private static void Finalizer()
	{
		ModifyStaggerDamage_Character_Damage_Patch.HandlingProjectileDamage = null;
	}
}
