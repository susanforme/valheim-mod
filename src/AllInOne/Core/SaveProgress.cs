using System;
using System.Collections.Generic;
using System.Globalization;

namespace AllInOne;

internal static class SaveProgress
{
	// Unbound stored powers in Player's unique keys, not in m_customData.
	// A separate marker also covers characters that already imported 46.x skills.
	internal static void ImportUnbound(Dictionary<string, string> data, Func<string, string> unique,
		Action<string, string> addUnique)
	{
		if (data == null || data.ContainsKey(SaveKeys.UnboundImported)) return;
		string powers = unique(SaveKeys.LegacyGuardianPowers);
		bool found = powers != null;
		if (!string.IsNullOrWhiteSpace(powers) && unique(SaveKeys.GuardianPowers) == null)
			addUnique(SaveKeys.GuardianPowers, powers);

		if (data.TryGetValue(SaveKeys.LegacyLockedSlots, out var slots))
		{
			found = true;
			// SlotLock also skips malformed coordinates when reading a mixed list.
			if (!data.ContainsKey(SaveKeys.LockedSlots) && !string.IsNullOrEmpty(slots) &&
				Array.Exists(slots.Split(';'), ValidSlot))
				data.Add(SaveKeys.LockedSlots, slots);
		}
		CopyTime(SaveKeys.LegacyHomeCooldown, SaveKeys.HomeCooldown);
		CopyTime(SaveKeys.LegacyPlayerCooldown, SaveKeys.PlayerCooldown);
		CopyTime(SaveKeys.LegacyMapCooldown, SaveKeys.MapCooldown);
		// Unlocking the last slot removes the new key. Never revive that lock.
		if (found) data.Add(SaveKeys.UnboundImported, "1");

		void CopyTime(string source, string destination)
		{
			if (!data.TryGetValue(source, out string value)) return;
			found = true;
			if (!data.ContainsKey(destination) &&
				double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) &&
				seconds >= 0 && !double.IsInfinity(seconds)) data.Add(destination, value);
		}

		static bool ValidSlot(string text)
		{
			var xy = text.Split(',');
			return xy.Length == 2 && int.TryParse(xy[0], out int x) && x >= 0 && int.TryParse(xy[1], out int y) && y >= 0;
		}
	}

	internal static bool Import(Dictionary<string, string> data)
	{
		if (data == null || data.ContainsKey(SaveKeys.SkillsImported)) return true;

		// ResetSkill removes a peak. Retrying an unrelated corrupt record must
		// never re-create that peak, even if its old key is still in the save.
		var retry = data.TryGetValue(SaveKeys.SkillsPending, out var previous)
			? new HashSet<string>((previous ?? "").Split('|'), StringComparer.Ordinal) : null;
		var changes = new Dictionary<string, string>();
		var pending = new List<string>();
		bool complete = true;
		foreach (var pair in data)
		{
			string key = pair.Key;
			if (retry != null && !retry.Contains(key)) continue;
			string destination;
			if (key == SaveKeys.LegacyFirstCatch) destination = SaveKeys.FirstCatch;
			else if (key == SaveKeys.LegacyLocations) destination = SaveKeys.Locations;
			else
			{
				string prefix, target;
				if (key.StartsWith(SaveKeys.LegacySkillState, StringComparison.Ordinal))
					(prefix, target) = (SaveKeys.LegacySkillState, SaveKeys.SkillState);
				else if (key.StartsWith(SaveKeys.LegacySkillFloor, StringComparison.Ordinal))
					(prefix, target) = (SaveKeys.LegacySkillFloor, SaveKeys.SkillFloor);
				else if (key.StartsWith(SaveKeys.LegacySkillPeak, StringComparison.Ordinal))
					(prefix, target) = (SaveKeys.LegacySkillPeak, SaveKeys.SkillPeak);
				else continue;
				string id = key.Substring(prefix.Length);
				if (!int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ||
					id != number.ToString(CultureInfo.InvariantCulture))
				{
					// Keep unknown keys verbatim. Only canonical keys belong in the retry list.
					complete = false;
					continue;
				}
				destination = target + id;
			}
			if (data.ContainsKey(destination)) continue;
			if (!Valid(destination, pair.Value))
			{
				complete = false;
				pending.Add(key);
				continue;
			}
			changes.Add(destination, pair.Value);
		}
		foreach (var pair in changes) data.Add(pair.Key, pair.Value);
		if (pending.Count != 0) data[SaveKeys.SkillsPending] = string.Join("|", pending);
		else
		{
			data.Remove(SaveKeys.SkillsPending);
			data[SaveKeys.SkillsImported] = "1";
		}
		return complete;
	}

	private static bool Valid(string key, string value)
	{
		if (value == null) return false;
		if (key == SaveKeys.FirstCatch) return true; // presence is the flag
		if (key == SaveKeys.Locations)
			return value.Length == 0 || Array.TrueForAll(value.Split('|'), hash => hash.Length == 8 &&
				uint.TryParse(hash, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _));
		if (key.StartsWith(SaveKeys.SkillFloor, StringComparison.Ordinal))
			return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int floor) && floor is >= 0 and <= 100;
		if (key.StartsWith(SaveKeys.SkillPeak, StringComparison.Ordinal))
			return InRange(value, 0, 100);

		string[] parts = value.Split('|');
		// NegativeSkills supports negative levels, never negative experience.
		return parts.Length == 2 && InRange(parts[0], -100, 100) && InRange(parts[1], 0, float.MaxValue);
	}

	private static bool InRange(string value, float min, float max) =>
		float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) && n >= min && n <= max;
}
