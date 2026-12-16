using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(ZNet), "ServerLoadWorld")]
internal static class WorldStoreLoadedPatch
{
	private static void Postfix(ZNet __instance)
	{
		WorldStore.LoadedFor = __instance;
		WorldStore.ReloadModules();
	}
}
