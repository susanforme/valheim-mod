// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;

namespace AllInOne;

internal static class KeepWeaponsInWater
{
	[ThreadStatic]
	internal static bool InUpdateEquipment;

	internal static bool Active(Humanoid h)
	{
		if (InUpdateEquipment && AllInOnePlugin.KeepWeaponsInWater != null && AllInOnePlugin.KeepWeaponsInWater.Value)
		{
			return (object)h == Player.m_localPlayer;
		}
		return false;
	}
}

[HarmonyPatch(typeof(Humanoid), "UpdateEquipment")]
internal static class Patch_Humanoid_UpdateEquipment_Water
{
	private static void Prefix()
	{
		KeepWeaponsInWater.InUpdateEquipment = true;
	}

	private static void Finalizer()
	{
		KeepWeaponsInWater.InUpdateEquipment = false;
	}
}

[HarmonyPatch(typeof(Humanoid), "HideHandItems")]
internal static class Patch_Humanoid_HideHandItems_Water
{
	private static bool Prefix(Humanoid __instance, ref bool __result)
	{
		if (!KeepWeaponsInWater.Active(__instance))
		{
			return true;
		}
		__result = false;
		return false;
	}
}
