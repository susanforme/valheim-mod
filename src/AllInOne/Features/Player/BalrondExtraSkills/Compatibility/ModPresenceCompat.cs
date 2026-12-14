using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;

namespace BalrondExtraSkills.Compatibility;

internal static class ModPresenceCompat
{
	internal static bool IsBaoActive => Has("BalrondAbsoluteOverhaul", "AbsoluteOverhaul");

	internal static bool IsMonsterMayhemActive => Has("BalrondMonsterMayhem", "MonsterMayhem");

	internal static bool IsDualMasteryActive => Has("balrond.astafaraios.BalrondDualMastery", "BalrondDualMastery");

	internal static bool IsBetterArcheryActive => Has("ishid4.mods.betterarchery", "Better Archery");

	internal static bool IsOdinHorseActive => OdinHorseCompat.IsActive;

	internal static bool IsWindstrideBowAnimationsActive => Has("windstride.bowanimations", "Windstride");

	private static bool Has(params string[] needles)
	{
		foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
		{
			string text = pluginInfo.Key ?? string.Empty;
			string text2 = ((pluginInfo.Value != null && pluginInfo.Value.Metadata != null) ? (pluginInfo.Value.Metadata.Name ?? string.Empty) : string.Empty);
			for (int i = 0; i < needles.Length; i++)
			{
				string value = needles[i] ?? string.Empty;
				if (text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		return false;
	}
}
