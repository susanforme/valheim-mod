using System;
using AllInOne.Vehicles.Boats;
using AllInOne.Vehicles.Carts;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Vehicles;

internal static class VehicleModule
{
	private static ConfigEntry<bool> enabled, welcome, diagnostics;
	private static ConfigEntry<KeyboardShortcut> shortcut;
	internal static ConfigEntry<float> PortalTargetDetectionRadius, PortalSoundVolume,
		PortalInteractionDistanceBonus, DungeonInteractionDistanceBonus;
	private static ZNet session;
	private static bool active, greeted, logged;
	internal static bool IsEnabled => Settings.Ready && enabled.Value;

	internal static void Bind()
	{
		LegacyTransportConfig.Import();
		string section = "Transport - Portal", group = Loc.T("VehicleModule.Portals_and_dungeons");
		enabled = Settings.Module(section, "Enable Mod", true, group, Loc.T("VehicleModule.Enable_Mod"), Loc.T("config.VehicleModule.Enable_Mod.help"));
		PortalTargetDetectionRadius = Settings.Module(section, "Portal Activation Distance", 5f, group, Loc.T("VehicleModule.Portal_Activation_Distance"), Loc.T("config.VehicleModule.Portal_Activation_Distance.help"), false, new AcceptableValueRange<float>(0, 10));
		var bonus = new AcceptableValueRange<float>(0, 2);
		PortalInteractionDistanceBonus = Settings.Module(section, "Portal Hover Bonus", 0f, group, Loc.T("VehicleModule.Portal_Hover_Bonus"), Loc.T("config.VehicleModule.Portal_Hover_Bonus.help"), false, bonus);
		DungeonInteractionDistanceBonus = Settings.Module(section, "Dungeon Hover Bonus", 0f, group, Loc.T("VehicleModule.Dungeon_Hover_Bonus"), Loc.T("config.VehicleModule.Dungeon_Hover_Bonus.help"), false, bonus);
		PortalSoundVolume = Settings.Module(section, "Sound Volume", 1f, group, Loc.T("VehicleModule.Portal_sound_volume"), Loc.T("config.VehicleModule.Sound_Volume.help"), true, new AcceptableValueRange<float>(0, 1));
		shortcut = Settings.Module(section, "Open Configuration Hotkey", new KeyboardShortcut(KeyCode.UpArrow, KeyCode.LeftShift), group, Loc.T("VehicleModule.Open_Configuration_Hotkey"), Loc.T("config.VehicleModule.Open_Configuration_Hotkey.help"), true);
		welcome = Settings.Module(section, "Show Welcome Message", true, group, Loc.T("VehicleModule.Show_Welcome_Message"), Loc.T("config.VehicleModule.Show_Welcome_Message.help"), true);
		diagnostics = Settings.Module(section, "Diagnostics", false, group, Loc.T("VehicleModule.Diagnostics"), Loc.T("config.VehicleModule.Diagnostics.help"), true);
		CartsModule.Bind();
		BoatsModule.Bind();
	}

	internal static void Tick()
	{
		if (!ReferenceEquals(session, ZNet.instance))
		{
			Shutdown();
			session = ZNet.instance;
		}
		if (!Settings.Ready)
		{
			if (active) Shutdown();
			return;
		}
		active = true;
		VehicleAuthority.Tick();
		CartsModule.Tick();
		BoatsModule.Tick();
		if (Settings.Dedicated) return;
		if (!enabled.Value)
		{
			PortalActivationPatches.RestoreAll();
			return;
		}
		if (!Player.m_localPlayer || ConfigActions.ShowManager == null || shortcut.Value.MainKey == KeyCode.None) return;
		bool pressed = shortcut.Value.IsDown();
		if (!pressed && (greeted || !welcome.Value)) return;
		if (CartShortcutInput.IsUiBlocking()) return;
		if (!greeted && welcome.Value && MessageHud.instance)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, Loc.T("VehicleModule.Travel_settings", shortcut.Value));
			greeted = true;
		}
		if (!pressed) return;
		Settings.SelectTravel();
		ConfigActions.ShowManager(true);
		if (diagnostics.Value) AllInOnePlugin.Log.LogInfo(Loc.T("VehicleModule.Travel_shortcut_window_open", shortcut.Value, ConfigActions.ManagerOpen));
		welcome.Value = false;
	}

	internal static void Shutdown()
	{
		active = greeted = logged = false;
		CartsModule.Reset();
		BoatsModule.Reset();
		VehicleAuthority.Reset();
		PortalActivationPatches.RestoreAll();
	}

	internal static void LogPortalFailure(string stage, Exception error)
	{
		if (logged) return;
		logged = true;
		AllInOnePlugin.Log.LogWarning(Loc.T("VehicleModule.Portal_adjustment_failed", stage, error.Message));
	}
}
