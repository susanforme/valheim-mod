using HarmonyLib;

namespace AllInOne;

[HarmonyPatch]
internal static class InstantLoot
{
	private static bool Enabled => Settings.Ready && AllInOnePlugin.InstantLootDrop.Value;

	private static bool Owns(Character character) =>
		character && !character.IsPlayer() && character.m_nview && character.m_nview.IsValid() && character.m_nview.IsOwner();

	[HarmonyPostfix, HarmonyPatch(typeof(Character), nameof(Character.OnDeathAnim))]
	internal static void AllInOne_DropOnAnimation(Character __instance, bool __runOriginal)
	{
		if (!__runOriginal || !Enabled || !Owns(__instance) || !__instance.IsDead() || __instance.IsTamed()) return;
		var drop = __instance.GetComponent<CharacterDrop>();
		if (!drop || drop.m_character != __instance || !drop.m_dropsEnabled) return;

		var zdo = __instance.m_nview.GetZDO();
		if (zdo.GetBool(SaveKeys.EarlyLoot)) return;
		zdo.Set(SaveKeys.EarlyLoot, true);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		drop.m_cheated = zdo.IsCheated();
		drop.OnDeath();
	}

	// The animation may finish on a different owner or after a config reload.
	// Keep all other death listeners, including kill progression, at their usual time.
	[HarmonyPrefix, HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
	internal static void AllInOne_SkipPaidDrop(Character __instance, bool __runOriginal)
	{
		if (!__runOriginal || !Owns(__instance) || !__instance.m_nview.GetZDO().GetBool(SaveKeys.EarlyLoot)) return;
		var drop = __instance.GetComponent<CharacterDrop>();
		if (drop) __instance.m_onDeath -= drop.OnDeath;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Ragdoll), nameof(Ragdoll.Setup))]
	internal static void AllInOne_KeepLootOffCorpse(Ragdoll __instance, ref CharacterDrop characterDrop, bool __runOriginal)
	{
		if (!__runOriginal || !characterDrop || !Owns(characterDrop.m_character)) return;
		var character = characterDrop.m_character;
		if (!character.m_nview.GetZDO().GetBool(SaveKeys.EarlyLoot) &&
			(!Enabled || character.IsTamed() || !characterDrop.m_dropsEnabled)) return;

		// Normal deaths still use CharacterDrop.OnDeath. Epic Loot also checks
		// the argument itself when deciding whether to store a second roll.
		__instance.m_dropItems = false;
		characterDrop = null;
	}
}
