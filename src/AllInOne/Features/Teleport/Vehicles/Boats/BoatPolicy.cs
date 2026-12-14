// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;

namespace AllInOne.Vehicles.Boats;

public sealed class EffectiveBoatPolicy
{
	public BoatServerPolicy ServerPolicy { get; }

	public PlayerBoatPreferences PlayerPreferences { get; }

	public float SearchRadius => ServerPolicy.Boats.SearchRadius;

	public float ForwardOffset => ServerPolicy.Placement.ForwardOffset;

	public float PlacementRadius => ServerPolicy.Placement.Radius;

	private EffectiveBoatPolicy(BoatServerPolicy serverPolicy, PlayerBoatPreferences playerPreferences)
	{
		ServerPolicy = serverPolicy;
		PlayerPreferences = playerPreferences;
	}

	public static EffectiveBoatPolicy Create(BoatServerPolicy server, PlayerBoatPreferences player)
	{
		BoatServerPolicyValidator.Validate(server);
		PlayerBoatPreferencesValidator.Validate(player);
		return new EffectiveBoatPolicy(server, player);
	}

	public bool IsTransitionEnabled(BoatTransitionKind kind)
	{
		if (ServerPolicy.Boats.Enabled && PlayerPreferences.Boats.Enabled && BoatTransitionPolicy.IsEnabled(ServerPolicy.Boats.Teleport, kind))
		{
			return BoatTransitionPolicy.IsEnabled(PlayerPreferences.Boats.Teleport, kind);
		}
		return false;
	}
}

internal enum BoatLeaveBehindReason
{
	NoWater,
	NoSpace,
	BoatOccupied,
	BoatUnavailable
}

internal static class BoatLeaveBehindReasonPolicy
{
	public static BoatLeaveBehindReason? Select(string outcome, bool missingRecord, bool ownershipFailure, bool occupied, bool writeUnverified)
	{
		if (!writeUnverified)
		{
			BoatLeaveBehindReason? boatLeaveBehindReason;
			BoatLeaveBehindReason? boatLeaveBehindReason2;
			switch (outcome)
			{
			case "snapback-or-unobserved":
				break;
			case "no-water":
				boatLeaveBehindReason = BoatLeaveBehindReason.NoWater;
				goto IL_0087;
			case "obstructed-landing":
			case "boat-obstructed-landing":
			case "outside-placement-radius":
			case "placement-budget-exhausted":
			case "hull-geometry-unavailable":
				boatLeaveBehindReason = BoatLeaveBehindReason.NoSpace;
				goto IL_0087;
			default:
				{
					boatLeaveBehindReason = null;
					goto IL_0087;
				}
				IL_0087:
				boatLeaveBehindReason2 = boatLeaveBehindReason;
				if (boatLeaveBehindReason2.HasValue)
				{
					return boatLeaveBehindReason2.Value;
				}
				if (missingRecord)
				{
					return BoatLeaveBehindReason.BoatUnavailable;
				}
				if (occupied)
				{
					return BoatLeaveBehindReason.BoatOccupied;
				}
				if (ownershipFailure)
				{
					return BoatLeaveBehindReason.BoatUnavailable;
				}
				return null;
			}
		}
		return null;
	}

	public static string ReasonText(BoatLeaveBehindReason reason)
	{
		return reason switch
		{
			BoatLeaveBehindReason.NoWater => Loc.T("BoatPolicy.No_water"),
			BoatLeaveBehindReason.NoSpace => Loc.T("BoatPolicy.No_space"),
			BoatLeaveBehindReason.BoatOccupied => Loc.T("BoatPolicy.Boat_occupied"),
			_ => Loc.T("BoatPolicy.Boat_unavailable"),
		};
	}
}
