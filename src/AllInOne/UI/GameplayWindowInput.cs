// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
internal static class Patch_ZInput_GetMouseScrollWheel
{
	private static void Postfix(ref float __result)
	{
		if (GameplayWindows.DialogOpen)
		{
			__result = 0f;
		}
	}
}

[HarmonyPatch(typeof(ZCursor), "Hide")]
internal static class Patch_ZCursor_Hide
{
	private static bool Prefix()
	{
		return !GameplayWindows.DialogOpen;
	}
}

[HarmonyPatch(typeof(GameCamera), "UpdateMouseCapture")]
internal static class Patch_GameCamera_UpdateMouseCapture
{
	private static bool Prefix()
	{
		if (!GameplayWindows.DialogOpen)
		{
			return true;
		}
		ZCursor.LockState = CursorLockMode.None;
		ZCursor.Show();
		return false;
	}
}

[HarmonyPatch(typeof(PlayerController), "TakeInput")]
internal static class Patch_PlayerController_TakeInput
{
	private static void Postfix(ref bool __result)
	{
		if (GameplayWindows.DialogOpen)
		{
			__result = false;
		}
	}
}

[HarmonyPatch(typeof(Player), "TakeInput")]
internal static class Patch_Player_TakeInput
{
	private static void Postfix(ref bool __result)
	{
		if (GameplayWindows.DialogOpen)
		{
			__result = false;
		}
	}
}
