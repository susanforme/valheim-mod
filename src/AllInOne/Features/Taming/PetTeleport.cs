// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using TeleportCreatures;
using UnityEngine;

namespace AllInOne;

internal static class TransportModule
{
	private static ConfigEntry<bool> enabled, diagnostics, skipped, profile;
	private static ConfigEntry<string> allyDisplay, enemyDisplay;
	private static ConfigEntry<KeyboardShortcut> previous, next;
	private static ConfigEntry<AllySelectionMode> mode;
	private static TransportDocument<CreatureConfig> rules;
	private static TransportDocument<PlayerCreaturePreferences> choices;
	private static ZNet session;
	private static bool active;

	private static TransportAdmin<CreatureConfig> admin;
	internal static ManualLogSource Log => AllInOnePlugin.Log;
	internal static bool DiagnosticsEnabled => diagnostics.Value;
	internal static bool LogSkippedAnimals => skipped.Value;
	internal static bool TransportProfilingEnabled => DiagnosticsEnabled && profile.Value;
	internal static AllyTransportMessageMode AllyTransportMessageMode => AllyTransportDisplayPolicy.ParseMessageMode(allyDisplay.Value);
	internal static AllyTransportMessageMode EnemyTransportMessageMode => AllyTransportDisplayPolicy.ParseMessageMode(enemyDisplay.Value);
	internal static KeyboardShortcut PreviousAlliesModeHotkey => previous.Value;
	internal static KeyboardShortcut NextAlliesModeHotkey => next.Value;
	internal static bool IsPreviousAlliesModeHotkeyConfigured => previous.Value.MainKey != KeyCode.None;
	internal static bool IsNextAlliesModeHotkeyConfigured => next.Value.MainKey != KeyCode.None;
	internal static bool BasementsInstalled { get; private set; }
	internal static bool IsEnabled => active && Settings.Ready && enabled.Value && rules.Valid;
	internal static bool DirectTravelAllowed => AllInOnePlugin.TeleportMapEnabled.Value ||
		AllInOnePlugin.TeleportHomeEnabled.Value || AllInOnePlugin.TeleportPlayerEnabled.Value;
	internal static EffectiveCreaturePolicy ServerLimits { get; private set; }
	internal static EffectiveCreaturePolicy Policy { get; private set; }

	internal static void Bind()
	{
		string section = "Transport - General", group = Loc.T("PetTeleport.TeleportCreatures");
		var positions = new AcceptableValueList<string>("No messages", "Top left", "Top center", "Center");
		enabled = Settings.Module(section, "Enable Mod", true, group, Loc.T("PetTeleport.Enable_Mod"), Loc.T("config.PetTeleport.Enable_Mod.help"));
		allyDisplay = Settings.Module(section, "Portal Message Mode", "Top left", group, Loc.T("PetTeleport.Portal_Message_Mode"), Loc.T("config.PetTeleport.Portal_Message_Mode.help"), true, positions);
		enemyDisplay = Settings.Module(section, "Transport Message Mode", "Center", group, Loc.T("PetTeleport.Transport_Message_Mode"), Loc.T("config.PetTeleport.Transport_Message_Mode.help"), true, positions);
		previous = Settings.Module(section, "Previous Allies Mode Hotkey", new KeyboardShortcut(KeyCode.LeftArrow, KeyCode.LeftShift), group, Loc.T("PetTeleport.Previous_Allies_Mode_Hotkey"), Loc.T("config.PetTeleport.Previous_Allies_Mode_Hotkey.help"), true);
		next = Settings.Module(section, "Next Allies Mode Hotkey", new KeyboardShortcut(KeyCode.RightArrow, KeyCode.LeftShift), group, Loc.T("PetTeleport.Next_Allies_Mode_Hotkey"), Loc.T("config.PetTeleport.Next_Allies_Mode_Hotkey.help"), true);
		diagnostics = Settings.Module(section, "Enable Creature Teleport Diagnostics", false, group, Loc.T("PetTeleport.Enable_Creature_Teleport_Diagnostics"), Loc.T("config.PetTeleport.Enable_Creature_Teleport_Diagnostics.help"), true);
		skipped = Settings.Module(section, "Log Skipped Animals", false, group, Loc.T("PetTeleport.Log_Skipped_Animals"), Loc.T("config.PetTeleport.Log_Skipped_Animals.help"), true);
		profile = Settings.Module(section, "Profile Creature Transport", false, group, Loc.T("PetTeleport.Profile_Creature_Transport"), Loc.T("config.PetTeleport.Profile_Creature_Transport.help"), true);

		rules = new TransportDocument<CreatureConfig>("server", Templates.Server,
			CreatureConfigYaml.DeserializeAndMigrate, CreatureConfigValidator.Validate, false);
		choices = new TransportDocument<PlayerCreaturePreferences>("player", Templates.Player,
			TransportSettings.ParsePlayer, PlayerCreaturePreferencesValidator.Validate, true);
		TransportSettings.Register(rules, choices, out mode);
		admin = new TransportAdmin<CreatureConfig>(rules, enabled, NetworkProtocol.TransportAdmin, "transport", section, group);
		Policy = EffectiveCreaturePolicy.Create(rules.Current, choices.Current);
		ServerLimits = EffectiveCreaturePolicy.Create(rules.Current, PlayerCreaturePreferences.CreateDefault());
	}

	internal static void Tick()
	{
		if (!ReferenceEquals(session, ZNet.instance))
		{
			session = ZNet.instance;
			admin.Reset();
			Reset();
			rules.Refresh();
		}
		if (!Settings.Ready)
		{
			admin.Reset();
			if (active) Reset();
			return;
		}
		admin.Tick();
		bool changed = rules.Update();
		if (!Settings.Dedicated) changed |= choices.Update();
		if (changed)
		{
			Policy = EffectiveCreaturePolicy.Create(rules.Current, choices.Current);
			ServerLimits = EffectiveCreaturePolicy.Create(rules.Current, PlayerCreaturePreferences.CreateDefault());
			TransportAuthority.Reset();
			if (!Settings.Dedicated) AllyTransport.CancelPendingTransports();
		}
		if (!enabled.Value || !rules.Valid)
		{
			if (active) Reset();
			return;
		}
		if (!active)
		{
			BasementsInstalled = Chainloader.PluginInfos.ContainsKey("com.rolopogo.Basement") ||
				Chainloader.PluginInfos.ContainsKey("OdinPlus.OdinsUndercroft");
			active = true;
		}
		TransportAuthority.Tick();
	}

	// Give AllInOne's non-portal journeys the same policy checks as normal portals.
	internal static bool Travel(Player player, Vector3 position, Quaternion rotation, bool distantTeleport)
	{
		if (!IsEnabled || player != Player.m_localPlayer)
			return player.TeleportTo(position, rotation, distantTeleport);
		PortalTransitionState.BeginTravel(player);
		try { return player.TeleportTo(position, rotation, distantTeleport); }
		finally { PortalTransitionState.Clear(); }
	}

	private static void Reset()
	{
		active = false;
		TransportAuthority.Reset();
		if (Settings.Dedicated) return;
		AllyTransport.CancelPendingTransports();
		PortalAllyDisplay.Dispose();
		PortalEnemyDisplay.Dispose();
		AllyModeSwitchDisplay.Dispose();
	}

	internal static void Shutdown() => Reset();

	internal static void CycleAllyMode(int direction)
	{
		mode.Value = direction > 0 ? AllyModeCycle.Next(mode.Value) : AllyModeCycle.Previous(mode.Value);
		AllyModeSwitchDisplay.Show(mode.Value, direction);
	}

	internal static void LogDiagnostic(string message)
	{
		if (DiagnosticsEnabled) Log.LogInfo("TeleportCreatures: " + message);
	}

	internal static void LogSkipped(string message)
	{
		if (DiagnosticsEnabled && LogSkippedAnimals) Log.LogInfo("TeleportCreatures: skipped animal: " + message);
	}
}
