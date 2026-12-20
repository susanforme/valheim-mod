using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "Setup")]
public class ExecutionerSpawnedProjectile_Projectile_Setup_Patch
{
	[UsedImplicitly]
	private static void Postfix(Projectile __instance, Character owner, HitData hitData, ItemDrop.ItemData item)
	{
		if (StaffRoles.CarriesOwnDamage(owner, hitData, item))
		{
			(__instance.m_nview?.GetZDO())?.Set("epic loot executioner multiplier", 1f + MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(Player.m_localPlayer, item, MagicEffectType.Executioner, 0.01f));
		}
	}
}
