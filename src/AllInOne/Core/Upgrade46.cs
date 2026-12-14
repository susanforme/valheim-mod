using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;

namespace AllInOne;

// The native Skills table still uses the original numeric IDs. Only migrate the
// additional progress records. A reset after the import must not resurrect an old peak.
[HarmonyPatch(typeof(Player), nameof(Player.Load))]
internal static class Upgrade46
{
	[HarmonyPriority(Priority.First)]
	[HarmonyBefore("balrond.astafaraios.BalrondExtraSkills")]
	private static void Postfix(Player __instance)
	{
		if (!ImportProgress(__instance.m_customData))
			AllInOnePlugin.Log.LogWarning(Loc.T("extensions.invalidSkills"));
	}

	internal static bool ImportProgress(Dictionary<string, string> data)
	{
		if (data == null || data.ContainsKey(SaveKeys.SkillsImported)) return true;
		var changes = new Dictionary<string, string>();
		if (!data.ContainsKey(SaveKeys.FirstCatch) && data.TryGetValue(SaveKeys.LegacyFirstCatch, out var caught))
			changes.Add(SaveKeys.FirstCatch, caught);
		if (!data.ContainsKey(SaveKeys.Locations) && data.TryGetValue(SaveKeys.LegacyLocations, out var locations))
			changes.Add(SaveKeys.Locations, locations);
		bool complete = true;
		foreach (var pair in data)
		{
			string key = pair.Key;
			string prefix, target;
			if (key.StartsWith("BES_SKILL_STATE_V1_", StringComparison.Ordinal))
				(prefix, target) = ("BES_SKILL_STATE_V1_", SaveKeys.SkillState);
			else if (key.StartsWith("BES_FLOOR_", StringComparison.Ordinal))
				(prefix, target) = ("BES_FLOOR_", SaveKeys.SkillFloor);
			else if (key.StartsWith("BES_CATCHUP_PEAK_V1_", StringComparison.Ordinal))
				(prefix, target) = ("BES_CATCHUP_PEAK_V1_", SaveKeys.SkillPeak);
			else continue;
			string id = key.Substring(prefix.Length);
			if (data.ContainsKey(target + id)) continue;
			string[] parts = pair.Value?.Split('|');
			if (!int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ||
				parts == null || parts.Length != (target == SaveKeys.SkillState ? 2 : 1) ||
				!Array.TrueForAll(parts, IsNumber))
			{
				complete = false;
				continue;
			}
			changes.Add(target + id, pair.Value);
		}
		foreach (var pair in changes) data.Add(pair.Key, pair.Value);
		if (complete) data[SaveKeys.SkillsImported] = "1";
		return complete;
	}

	// Only the current owner may migrate networked flags. Store a negative result
	// once as well, so routine growth and production ticks stop reading the old key.
	internal static bool Flag(ZNetView view, string key, string legacy)
	{
		var record = view.GetZDO();
		int value = record.GetInt(key, -1);
		if (value >= 0) return value != 0;
		if (!view.IsOwner()) return false;
		bool old = record.GetBool(legacy);
		record.Set(key, old);
		return old;
	}

	private static bool IsNumber(string value) =>
		float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float n)
		&& n >= 0 && !float.IsInfinity(n);
}
