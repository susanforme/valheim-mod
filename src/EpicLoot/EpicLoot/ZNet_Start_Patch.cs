using EpicLoot.Adventure;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ZNet), "Start")]
public static class ZNet_Start_Patch
{
	public static void Postfix(ZNet __instance)
	{
		AdventureDataManager.OnZNetStart();
	}
}
