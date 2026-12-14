// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using System.IO;

namespace AllInOne.Vehicles.Boats;

public sealed class PlayerBoatPreferences
{
	public int SchemaVersion { get; set; } = 1;

	public PlayerBoatFeaturePreferences Boats { get; set; } = new PlayerBoatFeaturePreferences();

	public static PlayerBoatPreferences CreateDefault()
	{
		return new PlayerBoatPreferences();
	}
}

public sealed class PlayerBoatFeaturePreferences
{
	public bool Enabled { get; set; } = true;

	public PlayerBoatTeleportConfig Teleport { get; set; } = new PlayerBoatTeleportConfig();
}

public sealed class PlayerBoatTeleportConfig
{
	public BoatPortalTransportConfig Portals { get; set; } = new BoatPortalTransportConfig();

	public BoatTransitionToggleConfig Dungeons { get; set; } = new BoatTransitionToggleConfig();
}

public static class PlayerBoatPreferencesValidator
{
	public static void Validate(PlayerBoatPreferences preferences)
	{
		if (preferences == null)
		{
			throw new InvalidDataException("Player boat preferences cannot be null.");
		}
		if (preferences.SchemaVersion != 1)
		{
			throw new InvalidDataException("Only SchemaVersion 1 is supported.");
		}
		if (preferences.Boats == null || preferences.Boats.Teleport == null || preferences.Boats.Teleport.Portals == null || preferences.Boats.Teleport.Dungeons == null)
		{
			throw new InvalidDataException("Boats and Boats.Teleport sections are required.");
		}
	}
}

public sealed class BoatServerPolicy
{
	public int SchemaVersion { get; set; } = 1;

	public BoatFeatureConfig Boats { get; set; } = new BoatFeatureConfig();

	public BoatPlacementConfig Placement { get; set; } = new BoatPlacementConfig();
}

public sealed class BoatFeatureConfig
{
	public bool Enabled { get; set; } = true;

	public BoatTeleportConfig Teleport { get; set; } = new BoatTeleportConfig();

	public float SearchRadius { get; set; } = 40f;
}

public sealed class BoatTeleportConfig
{
	public BoatPortalTransportConfig Portals { get; set; } = new BoatPortalTransportConfig();

	public BoatTransitionToggleConfig Dungeons { get; set; } = new BoatTransitionToggleConfig();
}

public sealed class BoatPortalTransportConfig
{
	public bool Enabled { get; set; } = true;
}

public sealed class BoatTransitionToggleConfig
{
	public bool Enabled { get; set; } = true;
}

public sealed class BoatPlacementConfig
{
	public float ForwardOffset { get; set; } = 5f;

	public float Radius { get; set; } = 30f;
}

public static class BoatServerPolicyValidator
{
	public static void Validate(BoatServerPolicy policy)
	{
		if (policy == null)
		{
			throw new InvalidDataException("Boat server policy cannot be null.");
		}
		if (policy.SchemaVersion != 1)
		{
			throw new InvalidDataException("Only SchemaVersion 1 is supported.");
		}
		if (policy.Boats == null || policy.Boats.Teleport == null || policy.Placement == null || policy.Boats.Teleport.Portals == null || policy.Boats.Teleport.Dungeons == null)
		{
			throw new InvalidDataException("Boats, Boats.Teleport, Boats.Teleport.Portals, Boats.Teleport.Dungeons, and Placement sections are required.");
		}
		if (float.IsNaN(policy.Boats.SearchRadius) || float.IsInfinity(policy.Boats.SearchRadius) || policy.Boats.SearchRadius <= 0f || policy.Boats.SearchRadius > 500f)
		{
			throw new InvalidDataException("Boats.SearchRadius must be between 0 and 500.");
		}
		if (float.IsNaN(policy.Placement.ForwardOffset) || float.IsInfinity(policy.Placement.ForwardOffset) || policy.Placement.ForwardOffset <= 0f || policy.Placement.ForwardOffset > 100f)
		{
			throw new InvalidDataException("Placement.ForwardOffset must be between 0 and 100.");
		}
		if (float.IsNaN(policy.Placement.Radius) || float.IsInfinity(policy.Placement.Radius) || policy.Placement.Radius <= 0f || policy.Placement.Radius > 100f)
		{
			throw new InvalidDataException("Placement.Radius must be greater than 0 and at most 100.");
		}
		if (policy.Placement.ForwardOffset > policy.Placement.Radius)
		{
			throw new InvalidDataException("Placement.ForwardOffset cannot exceed Placement.Radius.");
		}
	}
}

public enum BoatTransitionKind
{
	Portal,
	Dungeon
}

internal static class BoatTransitionPolicy
{
	public static bool IsEnabled(BoatTeleportConfig config, BoatTransitionKind kind)
	{
		if (kind != BoatTransitionKind.Portal)
		{
			return config.Dungeons.Enabled;
		}
		return config.Portals.Enabled;
	}

	public static bool IsEnabled(PlayerBoatTeleportConfig config, BoatTransitionKind kind)
	{
		if (kind != BoatTransitionKind.Portal)
		{
			return config.Dungeons.Enabled;
		}
		return config.Portals.Enabled;
	}
}
