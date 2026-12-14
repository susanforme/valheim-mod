using System;
using System.IO;

namespace AllInOne;

internal static class WorldSave
{
	// The owner records a receipt before the held items can be deposited or
	// dropped. A later empty queue must never re-open the old snapshot.
	internal static void ImportHold(ZDO state)
	{
		if (state == null || !state.IsValid() || !state.IsOwner() || state.GetBool(SaveKeys.SmelterImported)) return;
		var legacy = state.GetString(SaveKeys.LegacySmelterPrefab);
		if (string.IsNullOrEmpty(legacy)) return;
		int quantity = state.GetInt(SaveKeys.LegacySmelterCount);
		if (quantity <= 0) return;
		if (state.GetInt(SaveKeys.SmelterCount, -1) == -1 && string.IsNullOrEmpty(state.GetString(SaveKeys.SmelterPrefab)))
		{
			state.Set(SaveKeys.SmelterPrefab, legacy);
			state.Set(SaveKeys.SmelterCount, quantity);
		}
		state.Set(SaveKeys.SmelterImported, true);
	}

	internal static bool IsLegacyBlueprint(string path, string header) =>
		header == "vtbp 2" && string.Equals(Path.GetExtension(path), ".vtbp", StringComparison.OrdinalIgnoreCase);
}
