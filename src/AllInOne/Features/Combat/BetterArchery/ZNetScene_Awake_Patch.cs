using HarmonyLib;

namespace BetterArchery;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
public static class ZNetScene_Awake_Patch
{
	public static bool Prefix(ZNetScene __instance)
	{
		BetterArchery.TryRegisterPrefabs(__instance);
		return true;
	}

	public static void Postfix(ZNetScene __instance)
	{
		BetterArchery.TryCreateCustomSlot(__instance);
		BetterArchery.TryCreateCustomSFX();
	}
}
