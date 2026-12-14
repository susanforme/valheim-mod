using HarmonyLib;

namespace AllInOne;

// The native Skills table still uses the original numeric IDs. Only migrate the
// additional progress records. A reset after the import must not resurrect an old peak.
[HarmonyPatch(typeof(Player), nameof(Player.Load))]
internal static class Upgrade46
{
	[HarmonyPriority(Priority.First)]
	[HarmonyBefore("balrond.astafaraios.BalrondExtraSkills")]
	private static void Postfix(Player __instance, bool __runOriginal)
	{
		if (!__runOriginal) return;
		SaveProgress.ImportUnbound(__instance.m_customData,
			key => __instance.TryGetUniqueKeyValue(key, out var value) ? value : null,
			(key, value) => __instance.AddUniqueKeyValue(key, value));
		if (!SaveProgress.Import(__instance.m_customData))
			AllInOnePlugin.Log.LogWarning(Loc.T("extensions.invalidSkills"));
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
}
