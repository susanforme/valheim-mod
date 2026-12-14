using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne.Vehicles.Carts;

internal static class CartsModule
{
	private static VehicleSettings<CartServerPolicy, PlayerCartPreferences, EffectiveCartPolicy> config;
	internal static EffectiveCartPolicy Policy => config.Policy;
	internal static bool IsEnabled => config.Enabled;
	internal static bool ServerEnabled => config.ServerEnabled;
	internal static KeyboardShortcut TeleportCartHotkey => config.Shortcut.Value;
	internal static bool IsHotkeyConfigured => TeleportCartHotkey.MainKey != KeyCode.None;
	internal static ManualLogSource Log => AllInOnePlugin.Log;
	internal static bool DiagnosticsEnabled => config.Diagnostics.Value;
	internal static void LogDiagnostic(string message) { if (DiagnosticsEnabled) Log.LogInfo(message); }
	internal static void Reset() => config?.Reset();
	internal static void Tick() => config.Tick();
	internal static bool BasementsInstalled => Chainloader.PluginInfos.ContainsKey("com.rolopogo.Basement") ||
		Chainloader.PluginInfos.ContainsKey("OdinPlus.OdinsUndercroft");

	internal static void Bind()
	{
		config = new("Carts", Loc.T("TransportDocument.Carts"), KeyCode.C, NetworkProtocol.CartAdmin,
			Loc.T("CartsModule.Aim_at_an_entrance_to_take_the"),
			CartServerPolicyValidator.Validate, PlayerCartPreferencesValidator.Validate, EffectiveCartPolicy.Create, CartTransport.CancelPending);
		config.Server.Add("Carts", "Enabled", Loc.T("CartsModule.Bring_carts"), Loc.T("CartsModule.Disable_to_prevent_carts_from_traveling_through"),
			x => x.Carts.Enabled, (x, value) => x.Carts.Enabled = value);
		config.Server.Add("Carts", "Teleport.Portals.Enabled", Loc.T("BoatsModule.Portals"), Loc.T("CartsModule.Allow_carts_through_portals"),
			x => x.Carts.Teleport.Portals.Enabled, (x, value) => x.Carts.Teleport.Portals.Enabled = value);
		config.Server.Add("Carts", "Teleport.Dungeons.Enabled", Loc.T("BoatsModule.Dungeon_entrances_and_exits"), Loc.T("CartsModule.Allow_carts_through_dungeon_entrances_and_exits"),
			x => x.Carts.Teleport.Dungeons.Enabled, (x, value) => x.Carts.Teleport.Dungeons.Enabled = value);
		config.Server.Add("Carts", "Teleport.Basements.Enabled", Loc.T("CartsModule.Basements"), Loc.T("CartsModule.Control_basement_travel_separately_with_a_basement"),
			x => x.Carts.Teleport.Basements.Enabled, (x, value) => x.Carts.Teleport.Basements.Enabled = value);
		config.Server.Add("Carts", "PulledByCreatures.Mounts", Loc.T("CartsModule.Mounts_pulling_carts"), Loc.T("CartsModule.Allow_ridden_mounts_to_bring_carts"),
			x => x.Carts.PulledByCreatures.Mounts, (x, value) => x.Carts.PulledByCreatures.Mounts = value);
		config.Server.Add("Carts", "PulledByCreatures.Allies", Loc.T("CartsModule.Allies_pulling_carts"), Loc.T("CartsModule.Only_move_carts_with_allies_allowed_to"),
			x => x.Carts.PulledByCreatures.Allies, (x, value) => x.Carts.PulledByCreatures.Allies = value);
		config.Server.Add("Carts", "SearchRadius", Loc.T("BoatsModule.Search_radius_m"), Loc.T("CartsModule.Choose_the_nearest_available_cart"),
			x => x.Carts.SearchRadius, (x, value) => x.Carts.SearchRadius = value, new AcceptableValueRange<float>(0.01f, 100f));
		config.Server.Add("Carts", "Placement.ForwardOffset", Loc.T("BoatsModule.Forward_offset_m"), Loc.T("CartsModule.Forward_offset_for_the_arriving_cart"),
			x => x.Placement.ForwardOffset, (x, value) => x.Placement.ForwardOffset = value, new AcceptableValueRange<float>(0.01f, 20f));
		config.Server.Add("Carts", "Placement.ReattachRadius", Loc.T("CartsModule.Reattachment_radius_m"), Loc.T("CartsModule.Try_to_reattach_within_this_distance_after"),
			x => x.Placement.ReattachRadius, (x, value) => x.Placement.ReattachRadius = value, new AcceptableValueRange<float>(0.01f, 100f));
		config.Player.Add("Carts", "Enabled", Loc.T("CartsModule.Bring_carts"), Loc.T("CartsModule.Disable_to_prevent_carts_from_traveling_through"),
			x => x.Carts.Enabled, (x, value) => x.Carts.Enabled = value);
		config.Player.Add("Carts", "Teleport.Portals.Enabled", Loc.T("BoatsModule.Portals"), Loc.T("CartsModule.Allow_carts_through_portals"),
			x => x.Carts.Teleport.Portals.Enabled, (x, value) => x.Carts.Teleport.Portals.Enabled = value);
		config.Player.Add("Carts", "Teleport.Dungeons.Enabled", Loc.T("BoatsModule.Dungeon_entrances_and_exits"), Loc.T("CartsModule.Allow_carts_through_dungeon_entrances_and_exits"),
			x => x.Carts.Teleport.Dungeons.Enabled, (x, value) => x.Carts.Teleport.Dungeons.Enabled = value);
		config.Player.Add("Carts", "Teleport.Basements.Enabled", Loc.T("CartsModule.Basements"), Loc.T("CartsModule.Control_basement_travel_separately_with_a_basement"),
			x => x.Carts.Teleport.Basements.Enabled, (x, value) => x.Carts.Teleport.Basements.Enabled = value);
		config.Player.Add("Carts", "PulledByCreatures.Mounts", Loc.T("CartsModule.Mounts_pulling_carts"), Loc.T("CartsModule.Allow_ridden_mounts_to_bring_carts"),
			x => x.Carts.PulledByCreatures.Mounts, (x, value) => x.Carts.PulledByCreatures.Mounts = value);
		config.Player.Add("Carts", "PulledByCreatures.Allies", Loc.T("CartsModule.Allies_pulling_carts"), Loc.T("CartsModule.Only_move_carts_with_allies_allowed_to"),
			x => x.Carts.PulledByCreatures.Allies, (x, value) => x.Carts.PulledByCreatures.Allies = value);
	}
}
