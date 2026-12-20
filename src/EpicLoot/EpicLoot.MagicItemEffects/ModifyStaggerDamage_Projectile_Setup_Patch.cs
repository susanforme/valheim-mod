using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "Setup")]
public class ModifyStaggerDamage_Projectile_Setup_Patch
{
	[UsedImplicitly]
	private static void Prefix(Character owner, Projectile __instance)
	{
		if (owner != null && owner.IsPlayer() && __instance.m_nview != null)
		{
			__instance.m_nview.GetZDO()?.Set("epic loot modify stagger damage", ModifyStaggerDamage_Character_Damage_Patch.ReadStaggerDamageValue((Player)owner));
		}
	}
}
