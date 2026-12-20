using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
public class Immovable_Character_AddStaggerDamage_Patch
{
	[UsedImplicitly]
	private static bool Prefix(Character __instance, ref bool __result)
	{
		if (__instance is Player player && player.IsBlocking() && player.HasActiveMagicEffect(MagicEffectType.Immovable, out var _))
		{
			__result = false;
			return false;
		}
		return true;
	}
}
