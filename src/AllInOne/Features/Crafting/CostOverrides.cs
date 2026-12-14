// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(ZoneSystem), "GetGlobalKey", new Type[] { typeof(GlobalKeys) })]
internal static class Patch_ZoneSystem_GetGlobalKey_NoCost
{
	private static bool Prefix(GlobalKeys key, ref bool __result)
	{
		switch (key)
		{
		case GlobalKeys.NoBuildCost:
			if (AllInOnePlugin.NoBuildCost == null || !AllInOnePlugin.NoBuildCost.Value)
			{
				return true;
			}
			break;
		case GlobalKeys.NoCraftCost:
			if (AllInOnePlugin.NoCraftCost == null || !AllInOnePlugin.NoCraftCost.Value)
			{
				return true;
			}
			break;
		default:
			return true;
		}
		__result = true;
		return false;
	}
}
