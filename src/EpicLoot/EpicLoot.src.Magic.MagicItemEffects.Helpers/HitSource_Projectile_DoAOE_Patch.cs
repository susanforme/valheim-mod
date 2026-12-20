using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Projectile), "DoAOE")]
internal static class HitSource_Projectile_DoAOE_Patch
{
	[HarmonyPrefix]
	private static void Prefix(Projectile __instance, out HitSource.Scope __state)
	{
		__state = HitSource.Enter(__instance, __instance.m_owner, __instance.m_weapon);
	}

	[HarmonyFinalizer]
	private static void Finalizer(HitSource.Scope __state)
	{
		HitSource.Exit(__state);
	}
}
