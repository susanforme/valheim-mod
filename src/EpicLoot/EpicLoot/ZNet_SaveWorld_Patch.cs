using EpicLoot.Adventure;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ZNet), "SaveWorld")]
public static class ZNet_SaveWorld_Patch
{
	public static void Prefix(ZNet __instance)
	{
		AdventureDataManager.OnWorldSave();
	}
}
