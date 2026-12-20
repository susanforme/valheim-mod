using System;
using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StormRider
{
	[HarmonyPatch(typeof(SEMan), "ApplyStatusEffectSpeedMods")]
	private static class ApplyStatusEffectSpeedMods_Patch
	{
		[UsedImplicitly]
		private static void Postfix(SEMan __instance, ref float speed)
		{
			if (!(__instance.m_character != Player.m_localPlayer) && IsStorm())
			{
				float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StormRider, 0.01f);
				if (totalActiveMagicEffectValue != 0f)
				{
					speed *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}

	private static readonly HashSet<string> StormEnvironments = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ThunderStorm", "SnowStorm", "Twilight_SnowStorm" };

	public static bool IsStorm()
	{
		EnvSetup envSetup = EnvMan.instance?.GetCurrentEnvironment();
		if (envSetup != null)
		{
			return StormEnvironments.Contains(envSetup.m_name);
		}
		return false;
	}
}
