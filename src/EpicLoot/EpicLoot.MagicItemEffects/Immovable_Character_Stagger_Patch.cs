using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "Stagger")]
public class Immovable_Character_Stagger_Patch
{
	[UsedImplicitly]
	private static bool Prefix(Character __instance)
	{
		if (__instance is Player player && player.HasActiveMagicEffect(MagicEffectType.Immovable, out var _))
		{
			return !player.IsBlocking();
		}
		return true;
	}
}
