// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Game), "UpdateWorldRates")]
internal static class Patch_Game_UpdateWorldRates
{
	// Strip only our own modifiers before vanilla or another patch updates the base.
	private static void Prefix()
	{
		Durability.RestoreRate();
		SkillGain.Reset();
	}

	private static void Postfix()
	{
		if (!Settings.Ready) return;
		Durability.CaptureVanillaRate();
		Durability.Enforce();
		SkillGain.CaptureVanillaRate();
		SkillGain.Enforce();
	}
}
