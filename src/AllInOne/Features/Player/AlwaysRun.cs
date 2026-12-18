// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AlwaysRun
{
	internal static bool Active
	{
		get
		{
			if (AllInOnePlugin.AlwaysRunEnabled != null)
			{
				return AllInOnePlugin.AlwaysRunEnabled.Value;
			}
			return false;
		}
	}

	internal static void HandleInput()
	{
		if (Settings.Dedicated) return;
		if (AllInOnePlugin.AlwaysRunKey != null)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !GameplayWindows.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.AlwaysRunKey.Value.IsDown())
			{
				bool flag = !AllInOnePlugin.AlwaysRunEnabled.Value;
				AllInOnePlugin.AlwaysRunEnabled.Value = flag;
				localPlayer.Message(MessageHud.MessageType.Center, flag ? Loc.T("always_run_on") : Loc.T("always_run_off"));
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "SetControls")]
internal static class Patch_Player_SetControls_AlwaysRun
{
	private static Player actor;
	private static SprintRecovery recovery;

	[HarmonyPrefix]
	private static void AllInOne_AlwaysRun(Player __instance, Vector3 movedir, ref bool run)
	{
		if (__instance != Player.m_localPlayer) return;
		bool enabled = AlwaysRun.Active && Settings.Ready && !__instance.IsDead();
		if (actor != __instance || !enabled)
		{
			actor = __instance;
			recovery = default;
			if (!enabled) return;
		}
		if (recovery.Ready(__instance.GetStamina(), __instance.GetMaxStamina()) && !run &&
			!BuildCamera.IsActive && movedir != Vector3.zero && !__instance.IsCrouching() && !__instance.IsWalking())
		{
			run = true;
		}
	}
}
