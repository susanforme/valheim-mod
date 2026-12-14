// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Inventory), "IsTeleportable")]
internal static class Patch_Inventory_IsTeleportable
{
	private static void Postfix(ref bool __result)
	{
		if (!PortalMap.NativeInventoryCheck && AllInOnePlugin.UnrestrictedPortals.Value)
		{
			__result = true;
		}
	}
}
