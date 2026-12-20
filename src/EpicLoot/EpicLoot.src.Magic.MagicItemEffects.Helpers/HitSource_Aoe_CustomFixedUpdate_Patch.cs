using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Aoe), "CustomFixedUpdate")]
internal static class HitSource_Aoe_CustomFixedUpdate_Patch
{
	[HarmonyPrefix]
	private static void Prefix(Aoe __instance, out HitSource.Scope __state)
	{
		__state = ((__instance.m_chainStartChance > 0f) ? HitSource.Enter(__instance, null, null) : new HitSource.Scope
		{
			PreviousWeapon = HitSource.FiringWeapon
		});
	}

	[HarmonyFinalizer]
	private static void Finalizer(HitSource.Scope __state)
	{
		HitSource.Exit(__state);
	}
}
