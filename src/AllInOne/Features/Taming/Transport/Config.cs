// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace TeleportCreatures;

public sealed class CreatureConfig
{
	public int SchemaVersion { get; set; } = 2;

	public CreatureFilterConfig Allies { get; set; } = new CreatureFilterConfig
	{
		Allow = new List<string> { "all" },
		Deny = new List<string>()
	};

	public EnemyFilterConfig Enemies { get; set; } = new EnemyFilterConfig();

	public MountFilterConfig Mounts { get; set; } = new MountFilterConfig();
}

public sealed class MountFilterConfig
{
	public bool Enabled { get; set; } = true;

	public List<string> Allow { get; set; } = new List<string> { "all" };

	public List<string> Deny { get; set; } = new List<string>();

	public MountTeleportConfig Teleport { get; set; } = new MountTeleportConfig();
}

public sealed class MountTeleportConfig
{
	public TransitionToggleConfig Portals { get; set; } = new TransitionToggleConfig();

	public TransitionToggleConfig Dungeons { get; set; } = new TransitionToggleConfig();

	public TransitionToggleConfig Basements { get; set; } = new TransitionToggleConfig();
}

public sealed class CreatureFilterConfig
{
	public bool Enabled { get; set; } = true;

	public AllyTeleportConfig Teleport { get; set; } = new AllyTeleportConfig();

	public float MaximumSearchRadius { get; set; } = 20f;

	public float MaximumSearchHeightRadius { get; set; } = 8f;

	public List<string> Allow { get; set; } = new List<string>();

	public List<string> Deny { get; set; } = new List<string>();

	public CreaturePlacementConfig Placement { get; set; } = new CreaturePlacementConfig();
}

public sealed class EnemyFilterConfig
{
	public bool Enabled { get; set; }

	public EnemyPortalMode Mode { get; set; } = EnemyPortalMode.TakeThemWithYou;

	public EnemyTeleportConfig Teleport { get; set; } = new EnemyTeleportConfig();

	public float MaximumSearchRadius { get; set; } = 20f;

	public float MaximumSearchHeightRadius { get; set; } = 8f;

	public List<string> Allow { get; set; } = new List<string> { "all" };

	public List<string> Deny { get; set; } = new List<string>();

	public CreaturePlacementConfig Placement { get; set; } = new CreaturePlacementConfig
	{
		Radius = 12f,
		DistanceFromPlayer = 6f
	};
}

public enum EnemyPortalMode
{
	VikingsDontRun,
	TakeThemWithYou
}

public sealed class EnemyTeleportConfig
{
	public PortalTransportConfig Portals { get; set; } = new PortalTransportConfig();

	public TransitionToggleConfig Dungeons { get; set; } = new TransitionToggleConfig();

	public TransitionToggleConfig Basements { get; set; } = new TransitionToggleConfig
	{
		Enabled = false
	};
}

public enum AllySelectionMode
{
	AllTamed,
	OnlyFollow,
	OnlyNamed,
	AllTamedExceptNamed,
	None
}

public static class AllyClaimPolicy
{
	public static bool IsClaimedByAnotherPlayer(bool followsOtherPlayer, bool riddenByOtherPlayer)
	{
		return followsOtherPlayer || riddenByOtherPlayer;
	}
}

public static class AllySelectionPolicy
{
	public static bool IsSelected(AllySelectionMode mode, bool isFollowingPlayer, bool hasCustomName)
	{
		return mode switch
		{
			AllySelectionMode.AllTamed => true,
			AllySelectionMode.OnlyFollow => isFollowingPlayer,
			AllySelectionMode.OnlyNamed => hasCustomName,
			AllySelectionMode.AllTamedExceptNamed => !hasCustomName,
			AllySelectionMode.None => false,
			_ => false,
		};
	}
}

public sealed class AllyTeleportConfig
{
	public PortalTransportConfig Portals { get; set; } = new PortalTransportConfig();

	public TransitionToggleConfig Dungeons { get; set; } = new TransitionToggleConfig();

	public TransitionToggleConfig Basements { get; set; } = new TransitionToggleConfig();
}

public sealed class TransitionToggleConfig
{
	public bool Enabled { get; set; } = true;
}

public sealed class PortalTransportConfig
{
	public bool Enabled { get; set; } = true;

	public List<PortalRuleConfig> Rules { get; set; } = new List<PortalRuleConfig>();
}

public sealed class PortalRuleConfig
{
	public string Id { get; set; } = string.Empty;

	public int? Priority { get; set; }

	public PortalRuleSourceConfig Source { get; set; } = new PortalRuleSourceConfig();

	public List<string>? Allow { get; set; }

	public List<string> Deny { get; set; } = new List<string>();
}

public sealed class PortalRuleSourceConfig
{
	public List<string>? Tags { get; set; }

	public List<string>? Prefabs { get; set; }
}

public sealed class DungeonPlacementConfig
{
	public float Radius { get; set; } = 12f;

	public bool RequireNaturalGroundOnExit { get; set; } = true;
}

public sealed class BasementPlacementConfig
{
	public float Radius { get; set; } = 8f;

	public bool RequireClearance { get; set; } = true;
}

public sealed class CreaturePlacementConfig
{
	public float Radius { get; set; } = 10f;

	public float MaximumHeightDifference { get; set; } = 3f;

	public float DistanceFromPlayer { get; set; } = 3f;

	public float Spacing { get; set; } = 2.5f;

	public WaterPolicy Water { get; set; } = WaterPolicy.Allow;

	public DungeonPlacementConfig Dungeons { get; set; } = new DungeonPlacementConfig();

	public BasementPlacementConfig Basements { get; set; } = new BasementPlacementConfig();
}

internal sealed class LegacyPlacementConfigV1
{
	public float Radius { get; set; } = 10f;

	public float MaximumHeightDifference { get; set; } = 3f;

	public float DistanceFromPlayer { get; set; } = 3f;

	public float AnimalSpacing { get; set; } = 2.5f;

	public WaterPolicy Water { get; set; } = WaterPolicy.Allow;

	public DungeonPlacementConfig Dungeons { get; set; } = new DungeonPlacementConfig();

	public BasementPlacementConfig Basements { get; set; } = new BasementPlacementConfig();
}

public sealed class EnemyPlacementConfig
{
	public float MaximumRadius { get; set; } = 12f;

	public float DistanceFromPlayer { get; set; } = 6f;

	public float MaximumHeightDifference { get; set; } = 3f;

	public float Spacing { get; set; } = 2.5f;

	public WaterPolicy Water { get; set; } = WaterPolicy.Allow;
}

public enum WaterPolicy
{
	Avoid,
	Allow,
	Require
}

public static class CreatureConfigValidator
{
	public static void Validate(CreatureConfig config)
	{
		if (config == null)
		{
			throw new InvalidDataException("Creature configuration cannot be null.");
		}
		if (config.SchemaVersion != 2)
		{
			throw new InvalidDataException("Only SchemaVersion 2 is supported. SchemaVersion 1 is migrated when the server YAML is loaded.");
		}
		if (config.Allies == null || config.Enemies == null || config.Enemies.Teleport == null || config.Allies.Teleport == null || config.Allies.Placement == null || config.Enemies.Placement == null || config.Allies.Teleport.Portals == null || config.Enemies.Teleport.Portals == null || config.Enemies.Teleport.Dungeons == null || config.Enemies.Teleport.Basements == null || config.Allies.Placement.Dungeons == null || config.Allies.Placement.Basements == null || config.Enemies.Placement.Dungeons == null || config.Enemies.Placement.Basements == null || config.Allies.Teleport.Dungeons == null || config.Allies.Teleport.Basements == null)
		{
			throw new InvalidDataException("Allies, Enemies, their Placement sections, and their required Teleport sections cannot be null.");
		}
		if (config.Allies.Placement.Dungeons.Radius <= 0f || config.Allies.Placement.Basements.Radius <= 0f || config.Enemies.Placement.Dungeons.Radius <= 0f || config.Enemies.Placement.Basements.Radius <= 0f)
		{
			throw new InvalidDataException("Allies.Placement and Enemies.Placement dungeon and basement radii must be positive.");
		}
		if (config.Allies.MaximumSearchRadius <= 0f || config.Allies.MaximumSearchHeightRadius <= 0f)
		{
			throw new InvalidDataException("Allies.MaximumSearchRadius and Allies.MaximumSearchHeightRadius must be positive.");
		}
		if (!IsPlacementValid(config.Allies.Placement) || !IsPlacementValid(config.Enemies.Placement))
		{
			throw new InvalidDataException("Allies.Placement and Enemies.Placement require positive radius, distance, and spacing, a non-negative height difference, and Water set to Avoid, Allow, or Require.");
		}
		MountConfigValidator.Validate(config.Mounts, "Mounts");
		CreatureMatcher.ValidateList(config.Allies.Allow, "Allies.Allow");
		CreatureMatcher.ValidateList(config.Allies.Deny, "Allies.Deny");
		ValidatePortalRules(config.Allies.Teleport.Portals.Rules);
		ValidatePortalRules(config.Enemies.Teleport.Portals.Rules, "Enemies.Teleport.Portals.Rules");
		CreatureMatcher.ValidateList(config.Enemies.Allow, "Enemies.Allow");
		CreatureMatcher.ValidateList(config.Enemies.Deny, "Enemies.Deny");
		if (!Enum.IsDefined(typeof(EnemyPortalMode), config.Enemies.Mode))
		{
			throw new InvalidDataException("Enemies.Mode must be VikingsDontRun or TakeThemWithYou.");
		}
		if (config.Enemies.MaximumSearchRadius <= 0f || config.Enemies.MaximumSearchHeightRadius <= 0f || config.Enemies.Placement.DistanceFromPlayer > config.Enemies.Placement.Radius)
		{
			throw new InvalidDataException("Enemy search limits must be positive and Enemies.Placement.DistanceFromPlayer cannot exceed its Radius.");
		}
	}

	private static bool IsPlacementValid(CreaturePlacementConfig placement)
	{
		if (placement.Radius > 0f && placement.MaximumHeightDifference >= 0f && placement.DistanceFromPlayer > 0f && placement.Spacing > 0f)
		{
			return Enum.IsDefined(typeof(WaterPolicy), placement.Water);
		}
		return false;
	}

	internal static void ValidatePortalRules(IReadOnlyList<PortalRuleConfig> rules, string path = "Allies.Teleport.Portals.Rules")
	{
		if (rules == null)
		{
			throw new InvalidDataException(path + " cannot be null.");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < rules.Count; i++)
		{
			string text = $"{path}[{i}]";
			PortalRuleConfig portalRuleConfig = rules[i] ?? throw new InvalidDataException(text + " cannot be null.");
			if (string.IsNullOrWhiteSpace(portalRuleConfig.Id))
			{
				throw new InvalidDataException(text + ".Id is required.");
			}
			if (!hashSet.Add(portalRuleConfig.Id.Trim()))
			{
				throw new InvalidDataException(text + ".Id '" + portalRuleConfig.Id + "' duplicates another portal rule Id.");
			}
			bool flag;
			switch (portalRuleConfig.Priority)
			{
			default:
				flag = true;
				break;
			case null:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
			case 10:
			case 11:
			case 12:
			case 13:
			case 14:
			case 15:
			case 16:
			case 17:
			case 18:
			case 19:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
			case 28:
			case 29:
			case 30:
			case 31:
			case 32:
			case 33:
			case 34:
			case 35:
			case 36:
			case 37:
			case 38:
			case 39:
			case 40:
			case 41:
			case 42:
			case 43:
			case 44:
			case 45:
			case 46:
			case 47:
			case 48:
			case 49:
			case 50:
			case 51:
			case 52:
			case 53:
			case 54:
			case 55:
			case 56:
			case 57:
			case 58:
			case 59:
			case 60:
			case 61:
			case 62:
			case 63:
			case 64:
			case 65:
			case 66:
			case 67:
			case 68:
			case 69:
			case 70:
			case 71:
			case 72:
			case 73:
			case 74:
			case 75:
			case 76:
			case 77:
			case 78:
			case 79:
			case 80:
			case 81:
			case 82:
			case 83:
			case 84:
			case 85:
			case 86:
			case 87:
			case 88:
			case 89:
			case 90:
			case 91:
			case 92:
			case 93:
			case 94:
			case 95:
			case 96:
			case 97:
			case 98:
			case 99:
			case 100:
				flag = false;
				break;
			}
			if (flag)
			{
				throw new InvalidDataException(text + ".Priority must be between 1 and 100 when specified.");
			}
			if (portalRuleConfig.Source == null)
			{
				throw new InvalidDataException(text + ".Source is required.");
			}
			List<string> tags = portalRuleConfig.Source.Tags;
			bool num = tags != null && tags.Count > 0;
			tags = portalRuleConfig.Source.Prefabs;
			bool flag2 = tags != null && tags.Count > 0;
			if (!num && !flag2)
			{
				throw new InvalidDataException(text + ".Source requires Tags and/or Prefabs.");
			}
			if (portalRuleConfig.Source.Tags != null)
			{
				CreatureMatcher.ValidateList(portalRuleConfig.Source.Tags, text + ".Source.Tags");
			}
			if (portalRuleConfig.Source.Prefabs != null)
			{
				CreatureMatcher.ValidateList(portalRuleConfig.Source.Prefabs, text + ".Source.Prefabs");
			}
			if (portalRuleConfig.Allow != null)
			{
				CreatureMatcher.ValidateList(portalRuleConfig.Allow, text + ".Allow");
			}
			CreatureMatcher.ValidateList(portalRuleConfig.Deny, text + ".Deny");
		}
	}
}

public static class MountConfigValidator
{
	public static void Validate(MountFilterConfig? mounts, string path)
	{
		if (mounts == null || mounts.Teleport == null || mounts.Teleport.Portals == null || mounts.Teleport.Dungeons == null || mounts.Teleport.Basements == null)
		{
			throw new InvalidDataException(path + " and its Teleport sections cannot be null.");
		}
		CreatureMatcher.ValidateList(mounts.Allow, path + ".Allow");
		CreatureMatcher.ValidateList(mounts.Deny, path + ".Deny");
	}
}

public static class CreatureConfigYaml
{
	private sealed class CreatureConfigSchemaProbe
	{
		public int SchemaVersion { get; set; }
	}

	private sealed class LegacyEnemyFilterConfigV1
	{
		public bool Enabled { get; set; }

		public LegacyEnemyTeleportConfigV1? Teleport { get; set; }

		public float MaximumSearchRadius { get; set; } = 20f;

		public float MaximumSearchHeightRadius { get; set; } = 8f;

		public List<string>? Allow { get; set; } = new List<string> { "all" };

		public List<string>? Deny { get; set; } = new List<string>();

		public CreaturePlacementConfig? Placement { get; set; }
	}

	private sealed class LegacyEnemyTeleportConfigV1
	{
		public bool PortalsEnabled { get; set; } = true;

		public TransitionToggleConfig? Dungeons { get; set; } = new TransitionToggleConfig();

		public TransitionToggleConfig? Basements { get; set; } = new TransitionToggleConfig
		{
			Enabled = false
		};
	}

	private sealed class LegacyCreatureConfigV1
	{
		public int SchemaVersion { get; set; }

		public CreatureFilterConfig? Allies { get; set; }

		public LegacyEnemyFilterConfigV1? Enemies { get; set; }

		public LegacyPlacementConfigV1? Placement { get; set; }

		public EnemyPlacementConfig? EnemyPlacement { get; set; }
	}

	public static CreatureConfig DeserializeAndMigrate(string yaml)
	{
		bool migrated;
		return DeserializeAndMigrate(yaml, out migrated);
	}

	public static CreatureConfig DeserializeAndMigrate(string yaml, out bool migrated)
	{
		IDeserializer reader = new DeserializerBuilder().Build();
		CreatureConfigSchemaProbe creatureConfigSchemaProbe = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<CreatureConfigSchemaProbe>(yaml) ?? throw new InvalidDataException("Creature configuration document is empty.");
		if (creatureConfigSchemaProbe.SchemaVersion == 1)
		{
			LegacyCreatureConfigV1 legacyCreatureConfigV = reader.Deserialize<LegacyCreatureConfigV1>(yaml) ?? throw new InvalidDataException("Creature configuration document is empty.");
			CreatureConfig creatureConfig = new CreatureConfig
			{
				SchemaVersion = 2,
				Allies = (legacyCreatureConfigV.Allies ?? new CreatureFilterConfig()),
				Enemies = MigrateEnemyConfig(legacyCreatureConfigV.Enemies)
			};
			if (legacyCreatureConfigV.Placement != null)
			{
				creatureConfig.Allies.Placement = MigratePlacement(legacyCreatureConfigV.Placement);
			}
			if (legacyCreatureConfigV.EnemyPlacement != null)
			{
				creatureConfig.Enemies.Placement = MigrateEnemyPlacement(legacyCreatureConfigV.EnemyPlacement, legacyCreatureConfigV.Placement);
			}
			migrated = true;
			return creatureConfig;
		}
		if (creatureConfigSchemaProbe.SchemaVersion != 2)
		{
			throw new InvalidDataException($"Unsupported SchemaVersion {creatureConfigSchemaProbe.SchemaVersion}; expected 1 or 2.");
		}
		migrated = false;
		return reader.Deserialize<CreatureConfig>(yaml) ?? throw new InvalidDataException("Creature configuration document is empty.");
	}

	private static CreaturePlacementConfig MigratePlacement(LegacyPlacementConfigV1 legacy)
	{
		return new CreaturePlacementConfig
		{
			Radius = legacy.Radius,
			MaximumHeightDifference = legacy.MaximumHeightDifference,
			DistanceFromPlayer = legacy.DistanceFromPlayer,
			Spacing = legacy.AnimalSpacing,
			Water = legacy.Water,
			Dungeons = legacy.Dungeons,
			Basements = legacy.Basements
		};
	}

	private static CreaturePlacementConfig MigrateEnemyPlacement(EnemyPlacementConfig legacy, LegacyPlacementConfigV1? previousPlacement)
	{
		return new CreaturePlacementConfig
		{
			Radius = legacy.MaximumRadius,
			MaximumHeightDifference = legacy.MaximumHeightDifference,
			DistanceFromPlayer = legacy.DistanceFromPlayer,
			Spacing = legacy.Spacing,
			Water = legacy.Water,
			Dungeons = (previousPlacement?.Dungeons ?? new DungeonPlacementConfig()),
			Basements = (previousPlacement?.Basements ?? new BasementPlacementConfig())
		};
	}

	private static EnemyFilterConfig MigrateEnemyConfig(LegacyEnemyFilterConfigV1? legacy)
	{
		if (legacy == null)
		{
			return new EnemyFilterConfig();
		}
		return new EnemyFilterConfig
		{
			Enabled = legacy.Enabled,
			Teleport = new EnemyTeleportConfig
			{
				Portals = new PortalTransportConfig
				{
					Enabled = (legacy.Teleport?.PortalsEnabled ?? true)
				},
				Dungeons = (legacy.Teleport?.Dungeons ?? new TransitionToggleConfig()),
				Basements = (legacy.Teleport?.Basements ?? new TransitionToggleConfig
				{
					Enabled = false
				})
			},
			MaximumSearchRadius = legacy.MaximumSearchRadius,
			MaximumSearchHeightRadius = legacy.MaximumSearchHeightRadius,
			Allow = (legacy.Allow ?? new List<string> { "all" }),
			Deny = (legacy.Deny ?? new List<string>()),
			Placement = (legacy.Placement ?? new CreaturePlacementConfig
			{
				Radius = 12f,
				DistanceFromPlayer = 6f
			})
		};
	}
}
