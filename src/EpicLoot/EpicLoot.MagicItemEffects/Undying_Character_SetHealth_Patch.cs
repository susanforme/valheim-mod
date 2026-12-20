using EpicLoot.Abilities;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "SetHealth")]
public class Undying_Character_SetHealth_Patch
{
	[HarmonyPriority(200)]
	private static bool Prefix(Character __instance, float health)
	{
		if (__instance == Player.m_localPlayer && health <= 0f)
		{
			UndyingAbility ability = Player.m_localPlayer.GetAbility<UndyingAbility>("Undying");
			if (ability != null && ability.CanActivate())
			{
				ability.Trigger();
				__instance.Heal(__instance.GetMaxHealth());
				return false;
			}
		}
		return true;
	}
}
