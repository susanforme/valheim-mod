// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
namespace TeleportCreatures;

internal static class Templates
{
	internal static string Server => $"""
# {Loc.Comment("travel.Server.comment0")}
# {Loc.Comment("travel.Server.comment1")}
# {Loc.Comment("travel.Server.comment2")}
# {Loc.Comment("travel.Server.comment3")}
# {Loc.Comment("travel.Server.comment4")}
SchemaVersion: 2

Allies:
  # {Loc.Comment("travel.Server.comment5")}
  Enabled: true
  # {Loc.Comment("travel.Server.comment6")}
  MaximumSearchRadius: 20
  MaximumSearchHeightRadius: 8
  # {Loc.Comment("travel.Server.comment7")}
  Allow: ["all"]
  Deny: []

  Teleport:
    Portals:
      # {Loc.Comment("travel.Server.comment8")}
      Enabled: true
      Rules:
        # {Loc.Comment("travel.Server.comment9")}
        # {Loc.Comment("travel.Server.comment10")}
        - Id: "wood-portals"
          Source:
            Prefabs: ["portal_wood"]
          Allow: ["all"]
          Deny: []

        - Id: "stone-portals"
          Source:
            Prefabs: ["portal_stone"]
          Allow: ["all"]
          Deny: []

    Dungeons:
      # {Loc.Comment("travel.Server.comment11")}
      Enabled: true
    Basements:
      # {Loc.Comment("travel.Server.comment12")}
      Enabled: true
  Placement:
    # {Loc.Comment("travel.Server.comment13")}
    Radius: 10
    MaximumHeightDifference: 3
    DistanceFromPlayer: 3
    Spacing: 2.5
    Water: Allow
    Dungeons:
      Radius: 12
      RequireNaturalGroundOnExit: true
    Basements:
      Radius: 8
      RequireClearance: true

Enemies:
  # {Loc.Comment("travel.Server.comment14")}
  Enabled: false
  MaximumSearchRadius: 20
  MaximumSearchHeightRadius: 8
  Allow: ["all"]
  Deny: []
  Teleport:
    Portals:
      Enabled: true
      Rules:
        # {Loc.Comment("travel.Server.comment15")}
        - Id: "wood-enemy-portals"
          Source:
            Prefabs: ["portal_wood"]
          Allow: ["all"]
          Deny: []
        - Id: "stone-enemy-portals"
          Source:
            Prefabs: ["portal_stone"]
          Allow: ["all"]
          Deny: []
    Dungeons:
      Enabled: true
    Basements:
      Enabled: false

  Placement:
    Radius: 12
    MaximumHeightDifference: 3
    DistanceFromPlayer: 6
    Spacing: 2.5
    Water: Allow
    Dungeons:
      Radius: 12
      RequireNaturalGroundOnExit: true
    Basements:
      Radius: 8
      RequireClearance: true

Mounts:
  # {Loc.Comment("travel.Server.comment16")}
  Enabled: true
  Allow: ["all"]
  Deny: []
  Teleport:
    Portals:
      Enabled: true
    Dungeons:
      Enabled: true
    Basements:
      Enabled: true
""";

	internal static string Player => $"""
# {Loc.Comment("travel.Player.comment0")}
# {Loc.Comment("travel.Player.comment1")}
# {Loc.Comment("travel.Player.comment2")}
# {Loc.Comment("travel.Player.comment3")}
SchemaVersion: 1

Allies:
  # {Loc.Comment("travel.Player.comment4")}
  Enabled: true
  # {Loc.Comment("travel.Player.comment5")}
  Mode: AllTamed
  # {Loc.Comment("travel.Player.comment6")}
  SearchRadius: 10
  SearchHeightRadius: 3
  # {Loc.Comment("travel.Player.comment7")}
  Allow: ["all"]
  Deny: []

  Teleport:
    Portals:
      # {Loc.Comment("travel.Player.comment8")}
      Enabled: true
      # {Loc.Comment("travel.Player.comment9")}
      Rules: []
    Dungeons:
      # {Loc.Comment("travel.Player.comment10")}
      Enabled: true
    Basements:
      # {Loc.Comment("travel.Player.comment11")}
      Enabled: true

Mounts:
  # {Loc.Comment("travel.Player.comment12")}
  Enabled: true
  Allow: ["all"]
  Deny: []
  Teleport:
    Portals:
      Enabled: true
    Dungeons:
      Enabled: true
    Basements:
      Enabled: true
""";
}
