// Expose the complete TeleportCreatures 0.4.0 policy in ConfigurationManager.
using System;
using AllInOne;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using Newtonsoft.Json;
using YamlDotNet.Serialization;

namespace TeleportCreatures;

internal static class TransportSettings
{
	internal static PlayerCreaturePreferences ParsePlayer(string yaml) =>
		new DeserializerBuilder().Build().Deserialize<PlayerCreaturePreferences>(yaml)
			?? throw new InvalidDataException(Loc.T("TransportSettings.Personal_rules_cannot_be_empty"));

	internal static void Register(TransportDocument<CreatureConfig> server, TransportDocument<PlayerCreaturePreferences> player,
		out ConfigEntry<AllySelectionMode> mode)
	{
		const string allies = "Allies", enemies = "Enemies";
		server.Add(allies, "Enabled", Loc.T("TransportSettings.Allow_allies"), Loc.T("TransportSettings.Disable_to_prevent_travel_with_ordinary_tamed"),
			x => x.Allies.Enabled, (x, v) => x.Allies.Enabled = v);
		server.Add(allies, "MaximumSearchRadius", Loc.T("TransportSettings.Maximum_horizontal_range_m"), Loc.T("TransportSettings.Upper_limit_for_player_selection"), x => x.Allies.MaximumSearchRadius, (x, v) => x.Allies.MaximumSearchRadius = Positive(v));
		server.Add(allies, "MaximumSearchHeightRadius", Loc.T("TransportSettings.Maximum_vertical_range_m"), Loc.T("TransportSettings.Maximum_height_difference_between_allies_and_player"), x => x.Allies.MaximumSearchHeightRadius, (x, v) => x.Allies.MaximumSearchHeightRadius = Positive(v));
		Filters(server, allies, x => x.Allies.Allow, x => x.Allies.Deny);
		Travel(server, allies, x => x.Allies.Teleport.Portals, x => x.Allies.Teleport.Dungeons, x => x.Allies.Teleport.Basements);
		Placement(server, allies, x => x.Allies.Placement);
		Mounts(server, x => x.Mounts);

		server.Add(enemies, "Enabled", Loc.T("TransportSettings.Include_enemies"), Loc.T("TransportSettings.Off_by_default_Behavior_depends_on_enemy"), x => x.Enemies.Enabled, (x, v) => x.Enemies.Enabled = v);
		server.Add(enemies, "Mode", Loc.T("TransportSettings.Enemy_mode"), Loc.T("TransportSettings.TakeThemWithYou_brings_eligible_enemies_VikingsDontRun_prevents_portal"), x => x.Enemies.Mode, (x, v) => x.Enemies.Mode = v);
		server.Add(enemies, "MaximumSearchRadius", Loc.T("TransportSettings.Horizontal_range_m"), Loc.T("TransportSettings.Search_range_for_eligible_enemies"), x => x.Enemies.MaximumSearchRadius, (x, v) => x.Enemies.MaximumSearchRadius = Positive(v));
		server.Add(enemies, "MaximumSearchHeightRadius", Loc.T("TransportSettings.Vertical_range_m"), Loc.T("TransportSettings.Maximum_height_difference_between_enemies_and_player"), x => x.Enemies.MaximumSearchHeightRadius, (x, v) => x.Enemies.MaximumSearchHeightRadius = Positive(v));
		Filters(server, enemies, x => x.Enemies.Allow, x => x.Enemies.Deny);
		Travel(server, enemies, x => x.Enemies.Teleport.Portals, x => x.Enemies.Teleport.Dungeons, x => x.Enemies.Teleport.Basements);
		Placement(server, enemies, x => x.Enemies.Placement);

		player.Add(allies, "Enabled", Loc.T("TransportSettings.Bring_allies"), Loc.T("TransportSettings.Request_nearby_tamed_creatures_to_travel_with"), x => x.Allies.Enabled, (x, v) => x.Allies.Enabled = v);
		mode = player.Add(allies, "Mode", Loc.T("TransportSettings.Ally_mode"), Loc.T("TransportSettings.AllTamed_takes_all_OnlyFollow_takes_followers_OnlyNamed"),
			x => x.Allies.Mode, (x, v) => x.Allies.Mode = v);
		player.Add(allies, "SearchRadius", Loc.T("TransportSettings.Personal_horizontal_range_m"), Loc.T("TransportSettings.Preferred_search_radius_for_allies"), x => x.Allies.SearchRadius, (x, v) => x.Allies.SearchRadius = Positive(v));
		player.Add(allies, "SearchHeightRadius", Loc.T("TransportSettings.Personal_vertical_range_m"), Loc.T("TransportSettings.Preferred_maximum_height_difference_for_allies"), x => x.Allies.SearchHeightRadius, (x, v) => x.Allies.SearchHeightRadius = Positive(v));
		Filters(player, allies, x => x.Allies.Allow, x => x.Allies.Deny);
		Travel(player, allies, x => x.Allies.Teleport.Portals, x => x.Allies.Teleport.Dungeons, x => x.Allies.Teleport.Basements);
		Mounts(player, x => x.Mounts);
	}

	private static float Positive(float v) => WorldRange.Positive(v) ? v : throw new InvalidDataException(Loc.T("TransportSettings.Enter_a_finite_positive_number"));

	private static void Mounts<T>(TransportDocument<T> doc, Func<T, MountFilterConfig> get) where T : class, new()
	{
		const string s = "Mounts";
		doc.Add(s, "Enabled", Loc.T("TransportSettings.Bring_mount"), Loc.T("TransportSettings.Bring_the_current_mount_and_try_to"), x => get(x).Enabled, (x, v) => get(x).Enabled = v);
		Filters(doc, s, x => get(x).Allow, x => get(x).Deny);
		doc.Add(s, "Teleport.Portals.Enabled", Loc.T("TransportSettings.Through_portals"), Loc.T("TransportSettings.Allow_your_mount_through_portals"), x => get(x).Teleport.Portals.Enabled, (x, v) => get(x).Teleport.Portals.Enabled = v);
		Doors(doc, s, x => get(x).Teleport.Dungeons, x => get(x).Teleport.Basements);
	}

	private static void Filters<T>(TransportDocument<T> doc, string section, Func<T, List<string>> allow, Func<T, List<string>> deny) where T : class, new()
	{
		doc.Add(section, "Allow", Loc.T("TransportSettings.Allowlist"), Loc.T("TransportSettings.Comma_separated_prefab_names_Use_all_or"), x => string.Join(",", allow(x)), (x, v) => Replace(allow(x), v));
		doc.Add(section, "Deny", Loc.T("TransportSettings.Blocklist"), Loc.T("TransportSettings.Comma_separated_patterns_supporting_and_Blocks_take"), x => string.Join(",", deny(x)), (x, v) => Replace(deny(x), v));
	}

	private static void Replace(List<string> list, string value)
	{
		list.Clear();
		list.AddRange(value.Split(',').Select(p => p.Trim()).Where(p => p.Length != 0));
	}

	private static void Travel<T>(TransportDocument<T> doc, string section, Func<T, PortalTransportConfig> portals,
		Func<T, TransitionToggleConfig> dungeons, Func<T, TransitionToggleConfig> basements) where T : class, new()
	{
		doc.Add(section, "Teleport.Portals.Enabled", Loc.T("TransportSettings.Through_portals"), Loc.T("TransportSettings.Allow_travel_through_normal_portals"), x => portals(x).Enabled, (x, v) => portals(x).Enabled = v);
		doc.Add(section, "Teleport.Portals.Rules", Loc.T("TransportSettings.Portal_filter"), Loc.T("TransportSettings.Match_source_portal_Tags_or_Prefabs"),
			x => JsonConvert.SerializeObject(portals(x).Rules), (x, v) => portals(x).Rules = JsonConvert.DeserializeObject<List<PortalRuleConfig>>(v));
		Doors(doc, section, dungeons, basements);
	}

	private static void Doors<T>(TransportDocument<T> doc, string section, Func<T, TransitionToggleConfig> dungeons,
		Func<T, TransitionToggleConfig> basements) where T : class, new()
	{
		doc.Add(section, "Teleport.Dungeons.Enabled", Loc.T("TransportSettings.Through_dungeons"), Loc.T("TransportSettings.Allow_travel_when_entering_or_leaving_dungeons"), x => dungeons(x).Enabled, (x, v) => dungeons(x).Enabled = v);
		doc.Add(section, "Teleport.Basements.Enabled", Loc.T("TransportSettings.Through_basements"), Loc.T("TransportSettings.Allow_travel_with_a_compatible_basement_mod"), x => basements(x).Enabled, (x, v) => basements(x).Enabled = v);
	}

	private static void Placement(TransportDocument<CreatureConfig> doc, string section, Func<CreatureConfig, CreaturePlacementConfig> get)
	{
		doc.Add(section, "Placement.Radius", Loc.T("TransportSettings.Landing_radius_m"), Loc.T("TransportSettings.Search_for_a_safe_landing_near_the"), x => get(x).Radius, (x, v) => get(x).Radius = Positive(v));
		doc.Add(section, "Placement.MaximumHeightDifference", Loc.T("TransportSettings.Maximum_height_difference_m"), Loc.T("TransportSettings.Allowed_height_difference_between_player_and_landing"), x => get(x).MaximumHeightDifference, (x, v) => get(x).MaximumHeightDifference = v == 0 ? 0 : Positive(v));
		doc.Add(section, "Placement.DistanceFromPlayer", Loc.T("TransportSettings.Distance_from_player_m"), Loc.T("TransportSettings.Starting_search_distance_Must_not_exceed_the"), x => get(x).DistanceFromPlayer, (x, v) => get(x).DistanceFromPlayer = Positive(v));
		doc.Add(section, "Placement.Spacing", Loc.T("TransportSettings.Creature_spacing_m"), Loc.T("TransportSettings.Minimum_separation_between_arriving_creatures"), x => get(x).Spacing, (x, v) => get(x).Spacing = Positive(v));
		doc.Add(section, "Placement.Water", Loc.T("TransportSettings.Water_policy"), Loc.T("TransportSettings.Allow_accepts_water_Avoid_avoids_it_and"), x => get(x).Water, (x, v) => get(x).Water = v);
		doc.Add(section, "Placement.Dungeons.Radius", Loc.T("TransportSettings.Dungeon_radius_m"), Loc.T("TransportSettings.Landing_search_radius_for_dungeons"), x => get(x).Dungeons.Radius, (x, v) => get(x).Dungeons.Radius = Positive(v));
		doc.Add(section, "Placement.Dungeons.RequireNaturalGroundOnExit", Loc.T("TransportSettings.Require_natural_ground_at_dungeon_exits"), Loc.T("TransportSettings.Place_only_on_natural_ground_when_leaving"), x => get(x).Dungeons.RequireNaturalGroundOnExit, (x, v) => get(x).Dungeons.RequireNaturalGroundOnExit = v);
		doc.Add(section, "Placement.Basements.Radius", Loc.T("TransportSettings.Basement_radius_m"), Loc.T("TransportSettings.Landing_search_radius_for_basements"), x => get(x).Basements.Radius, (x, v) => get(x).Basements.Radius = Positive(v));
		doc.Add(section, "Placement.Basements.RequireClearance", Loc.T("TransportSettings.Check_basement_clearance"), Loc.T("TransportSettings.Require_enough_space_for_the_creature"), x => get(x).Basements.RequireClearance, (x, v) => get(x).Basements.RequireClearance = v);
	}
}
