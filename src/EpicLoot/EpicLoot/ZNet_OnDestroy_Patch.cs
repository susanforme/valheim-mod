using EpicLoot.Adventure;
using EpicLoot.Config;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ZNet), "OnDestroy")]
public static class ZNet_OnDestroy_Patch
{
	[HarmonyPostfix]
	public static void EpicLoot_EndSession()
	{
		AdventureDataManager.OnZNetDestroyed();
		ServerConfigSession.End();
	}
}
