using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
public static class ModifyBackstab_Attack_FireProjectileBurst_Patch
{
	private static void Prefix(Attack __instance, ref float __state)
	{
		__state = ModifyBackstabPatchHelper.DoPrefix(__instance);
	}

	private static void Finalizer(Attack __instance, float __state)
	{
		ModifyBackstabPatchHelper.Restore(__instance, __state);
	}
}
