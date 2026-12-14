// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

[HarmonyPatch]
internal static class InputPatches
{
	private static bool OverrideGamepadInput => ModContext.config.ModActive && PlacementState.PlacementGhost &&
		ModUtils.HoldingCultivator && ZInput.GetKey(ModContext.config.GamepadModifierKey, logWarning: false);

	[HarmonyPatch(typeof(Player), "UpdateBuildGuiInput")]
	[HarmonyPrefix]
	private static void HandleInput(Player __instance)
	{
		if (!Settings.Ready || __instance != Player.m_localPlayer || !ModUtils.HoldingCultivator ||
			ConfigActions.ManagerOpen || PlacementController.IsPlanting) return;

		var config = ModContext.config;
		void Show(string feature, bool active)
		{
			string message = feature + (active ? Loc.T("InputPatches.Enabled") : Loc.T("InputPatches.Disabled"));
			ModContext.Dbgl(message);
			__instance.Message(MessageHud.MessageType.TopLeft, message);
		}

		if (config.EnableModKey.IsDown())
		{
			config.ModActive = !config.ModActive;
			Show(Loc.T("InputPatches.Grid_planting"), config.ModActive);
			// The host receives SettingChanged. A client only toggles its own opt-out.
			if (Settings.Remote) __instance.SetupPlacementGhost();
		}
		if (!config.ModActive) return;
		if (config.EnableSnappingKey.IsDown())
		{
			config.SnapActive = !config.SnapActive;
			Show(Loc.T("InputPatches.Grid_snapping"), config.SnapActive);
		}
		if (config.ToggleAutoReplantKey.IsDown())
		{
			config.ReplantOnHarvest = !config.ReplantOnHarvest;
			Show(Loc.T("InputPatches.Auto_replant"), config.ReplantOnHarvest);
		}
		if (!ZInput.GetKey(config.KeyboardModifierKey) && !ZInput.GetKey(config.GamepadModifierKey)) return;
		bool Pressed(KeyCode key, string button) => ZInput.IsGamepadActive()
			? ZInput.GetButtonDown(button) : ZInput.GetKeyDown(key, logWarning: false);

		if (Pressed(config.IncreaseXKey, "JoyDPadRight")) config.Columns++;
		else if (Pressed(config.IncreaseYKey, "JoyDPadUp")) config.Rows++;
		else if (Pressed(config.DecreaseXKey, "JoyDPadLeft")) config.Columns--;
		else if (Pressed(config.DecreaseYKey, "JoyDPadDown")) config.Rows--;
	}

	[HarmonyPatch(typeof(HotkeyBar), "Update")]
	[HarmonyPrefix]
	private static bool Hotkeys() => !OverrideGamepadInput;

	[HarmonyPatch(typeof(Player), "StartGuardianPower")]
	[HarmonyPrefix]
	private static bool GuardianPower() => !OverrideGamepadInput;
}
