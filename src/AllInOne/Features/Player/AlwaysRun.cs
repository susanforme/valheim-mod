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
		if (AllInOnePlugin.AlwaysRunKey != null)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !ConfigWindow.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.AlwaysRunKey.Value.IsDown())
			{
				bool flag = !AllInOnePlugin.AlwaysRunEnabled.Value;
				AllInOnePlugin.AlwaysRunEnabled.Value = flag;
				localPlayer.Message(MessageHud.MessageType.Center, flag ? Loc.T("always_run_on", "Always run ON") : Loc.T("always_run_off", "Always run OFF"));
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "SetControls")]
internal static class Patch_Player_SetControls_AlwaysRun
{
	private static void Prefix(Player __instance, Vector3 movedir, ref bool run)
	{
		if (AlwaysRun.Active && (object)__instance == Player.m_localPlayer && !BuildCamera.IsActive && !(movedir == Vector3.zero) && !__instance.IsCrouching() && !__instance.IsWalking())
		{
			run = true;
		}
	}
}
