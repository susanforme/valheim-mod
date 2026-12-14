using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
public static class ZNetScene_Awake_Patch
{
	public static bool Prefix(ZNetScene __instance)
	{
		ArcheryModule.TryRegisterPrefabs(__instance);
		return true;
	}

	public static void Postfix(ZNetScene __instance)
	{
		ArcheryModule.TryCreateCustomSlot(__instance);
		ArcheryModule.TryCreateCustomSFX();
	}
}
