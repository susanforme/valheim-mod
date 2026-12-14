using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne.Vehicles.Boats;

internal static class BoatsModule
{
	private static VehicleSettings<BoatServerPolicy, PlayerBoatPreferences, EffectiveBoatPolicy> config;
	internal static EffectiveBoatPolicy Policy => config.Policy;
	internal static bool IsEnabled => config.Enabled;
	internal static bool ServerEnabled => config.ServerEnabled;
	internal static KeyboardShortcut TeleportBoatHotkey => config.Shortcut.Value;
	internal static bool IsHotkeyConfigured => TeleportBoatHotkey.MainKey != KeyCode.None;
	internal static ManualLogSource Log => AllInOnePlugin.Log;
	internal static bool DiagnosticsEnabled => config.Diagnostics.Value;
	internal static void LogDiagnostic(string message) { if (DiagnosticsEnabled) Log.LogInfo(message); }
	internal static void Reset() => config?.Reset();
	internal static void Tick() => config.Tick();
	private static ConfigEntry<bool> destination;
	internal static void LogBoatDestination(string message) { if (destination.Value) Log.LogInfo(message); }

	internal static void Bind()
	{
		config = new("Boats", Loc.T("TransportDocument.Boats"), KeyCode.B, NetworkProtocol.BoatAdmin,
			Loc.T("BoatsModule.Aim_at_a_portal_or_dungeon_entrance"),
			BoatServerPolicyValidator.Validate, PlayerBoatPreferencesValidator.Validate, EffectiveBoatPolicy.Create, BoatTransport.CancelPending);
		destination = Settings.Module("Transport - Boats", "Log Destination", false, Loc.T("BoatsModule.Boat_Transport"), Loc.T("BoatsModule.Log_Destination"), Loc.T("config.BoatsModule.Log_Destination.help"), true);
		config.Server.Add("Boats", "Enabled", Loc.T("BoatsModule.Bring_boats"), Loc.T("BoatsModule.Disable_to_prevent_boats_from_traveling_through"),
			x => x.Boats.Enabled, (x, value) => x.Boats.Enabled = value);
		config.Server.Add("Boats", "Teleport.Portals.Enabled", Loc.T("BoatsModule.Portals"), Loc.T("BoatsModule.Allow_boats_through_portals"),
			x => x.Boats.Teleport.Portals.Enabled, (x, value) => x.Boats.Teleport.Portals.Enabled = value);
		config.Server.Add("Boats", "Teleport.Dungeons.Enabled", Loc.T("BoatsModule.Dungeon_entrances_and_exits"), Loc.T("BoatsModule.Allow_boats_through_dungeon_entrances_and_exits"),
			x => x.Boats.Teleport.Dungeons.Enabled, (x, value) => x.Boats.Teleport.Dungeons.Enabled = value);
		config.Server.Add("Boats", "SearchRadius", Loc.T("BoatsModule.Search_radius_m"), Loc.T("BoatsModule.Select_the_nearest_available_boat"),
			x => x.Boats.SearchRadius, (x, value) => x.Boats.SearchRadius = value, new AcceptableValueRange<float>(0.01f, 500f));
		config.Server.Add("Boats", "Placement.ForwardOffset", Loc.T("BoatsModule.Forward_offset_m"), Loc.T("BoatsModule.Preferred_mooring_distance_within_the_search_radius"),
			x => x.Placement.ForwardOffset, (x, value) => x.Placement.ForwardOffset = value, new AcceptableValueRange<float>(0.01f, 100f));
		config.Server.Add("Boats", "Placement.Radius", Loc.T("BoatsModule.Water_search_radius_m"), Loc.T("BoatsModule.Search_for_enough_depth_and_clearance"),
			x => x.Placement.Radius, (x, value) => x.Placement.Radius = value, new AcceptableValueRange<float>(0.01f, 100f));
		config.Player.Add("Boats", "Enabled", Loc.T("BoatsModule.Bring_boats"), Loc.T("BoatsModule.Disable_to_prevent_boats_from_traveling_through"),
			x => x.Boats.Enabled, (x, value) => x.Boats.Enabled = value);
		config.Player.Add("Boats", "Teleport.Portals.Enabled", Loc.T("BoatsModule.Portals"), Loc.T("BoatsModule.Allow_boats_through_portals"),
			x => x.Boats.Teleport.Portals.Enabled, (x, value) => x.Boats.Teleport.Portals.Enabled = value);
		config.Player.Add("Boats", "Teleport.Dungeons.Enabled", Loc.T("BoatsModule.Dungeon_entrances_and_exits"), Loc.T("BoatsModule.Allow_boats_through_dungeon_entrances_and_exits"),
			x => x.Boats.Teleport.Dungeons.Enabled, (x, value) => x.Boats.Teleport.Dungeons.Enabled = value);
	}
}
