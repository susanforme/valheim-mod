using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class Waterproof
{
	[HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
	public static class Waterproof_Player_UpdateEnvStatusEffects_Patch
	{
		public static void Prefix()
		{
			AddingStatusFromEnv++;
		}

		public static void Finalizer()
		{
			AddingStatusFromEnv--;
		}
	}

	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(int),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	public static class Waterproof_SEMan_AddStatusEffect_Patch
	{
		public static bool Prefix(SEMan __instance, int nameHash)
		{
			if (AddingStatusFromEnv > 0 && __instance.m_character.IsPlayer() && nameHash == SEMan.s_statusEffectWet && ((Player)__instance.m_character).HasActiveMagicEffect(MagicEffectType.Waterproof, out var _))
			{
				return false;
			}
			return true;
		}
	}

	public static int AddingStatusFromEnv;
}
