using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Aoe), "OnHit")]
internal static class HitSource_Aoe_OnHit_Patch
{
	[HarmonyPrefix]
	private static void Prefix(Aoe __instance, out HitSource.Scope __state)
	{
		__state = HitSource.Enter(__instance, __instance.m_owner, __instance.m_itemData);
	}

	[HarmonyFinalizer]
	private static void Finalizer(HitSource.Scope __state)
	{
		HitSource.Exit(__state);
	}
}
