using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class Warmth
{
	[HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
	public static class Warmth_Player_UpdateEnvStatusEffects_Patch
	{
		public static void Prefix()
		{
			AddingStatusFromEnv = true;
		}

		public static void Finalizer()
		{
			AddingStatusFromEnv = false;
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
	public static class Warmth_SEMan_AddStatusEffect_Patch
	{
		public static bool Prefix(SEMan __instance, int nameHash)
		{
			if (AddingStatusFromEnv && __instance.m_character is Player player && (nameHash == SEMan.s_statusEffectFreezing || nameHash == SEMan.s_statusEffectCold) && player.HasActiveMagicEffect(MagicEffectType.Warmth, out var _))
			{
				return false;
			}
			return true;
		}
	}

	public static bool AddingStatusFromEnv;
}
