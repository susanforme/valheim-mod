// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(TeleportWorld), "Teleport")]
internal static class Patch_TeleportWorld_PortalMap
{
	[HarmonyPriority(Priority.Last)]
	internal static bool Prefix(TeleportWorld __instance, Player player, bool __runOriginal)
	{
		if (!__runOriginal) return false;
		if (!PortalMap.Available || player != Player.m_localPlayer)
		{
			return true;
		}
		PortalMap.Open(__instance, player);
		return !PortalMap.Available;
	}
}

[HarmonyPatch(typeof(Minimap), "OnMapLeftClick")]
internal static class Patch_Minimap_PortalMapClick
{
	private static bool Prefix()
	{
		if (!PortalMap.ConsumeMapActions)
		{
			return true;
		}
		PortalMap.Click();
		return false;
	}
}

[HarmonyPatch(typeof(Minimap), "OnMapDblClick")]
internal static class Patch_Minimap_PortalMapDoubleClick
{
	private static bool Prefix()
	{
		return !PortalMap.ConsumeMapActions;
	}
}

[HarmonyPatch(typeof(Minimap), "OnMapMiddleClick")]
internal static class Patch_Minimap_PortalMapMiddleClick
{
	private static bool Prefix()
	{
		return !PortalMap.ConsumeMapActions;
	}
}

[HarmonyPatch(typeof(Minimap), "ToggleIconFilter")]
internal static class Patch_Minimap_PortalMapFilter
{
	private static bool Prefix(Minimap.PinType type)
	{
		if (PortalMap.FilterLocked)
		{
			return type != Minimap.PinType.Icon4;
		}
		return true;
	}
}

[HarmonyPatch(typeof(Minimap), "ShowPinNameInput")]
internal static class Patch_Minimap_PortalMapGamepad
{
	private static bool Prefix()
	{
		if (!PortalMap.ConsumeMapActions)
		{
			return true;
		}
		PortalMap.Click(center: true);
		return false;
	}
}

[HarmonyPatch(typeof(Minimap), "RemovePinUnderPointer")]
internal static class Patch_Minimap_PortalMapCancel
{
	private static bool Prefix()
	{
		if (!PortalMap.ConsumeMapActions)
		{
			return true;
		}
		PortalMap.Cancel(closeMap: true);
		return false;
	}
}

[HarmonyPatch(typeof(Minimap), "GetClosestPin")]
internal static class Patch_Minimap_PortalMapProtectPins
{
	private static bool Prefix(ref Minimap.PinData __result)
	{
		if (!PortalMap.ConsumeMapActions)
		{
			return true;
		}
		__result = null;
		return false;
	}
}

[HarmonyPatch(typeof(Minimap), "SetMapMode")]
internal static class Patch_Minimap_PortalMapClose
{
	private static void Postfix(Minimap __instance)
	{
		if (PortalMap.Active && __instance == Minimap.instance && __instance.m_mode != Minimap.MapMode.Large)
		{
			PortalMap.Cancel(closeMap: false);
		}
	}
}
