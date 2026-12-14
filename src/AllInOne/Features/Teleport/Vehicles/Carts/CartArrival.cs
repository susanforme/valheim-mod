// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using UnityEngine;

namespace AllInOne.Vehicles.Carts;

internal static class DirectCartTeleportDecision
{
	public static bool ShouldPrepareUnattachedCart(bool teleportIsDirect, bool isLocalPlayer, bool sourcePortalIsValid, bool sourceDistanceIsValid, bool attachedCartAvailable, bool transitionEnabled)
	{
		return teleportIsDirect && isLocalPlayer && sourcePortalIsValid && sourceDistanceIsValid && !attachedCartAvailable && transitionEnabled;
	}
}

internal static class MountCartArrivalDecision
{
	public const float MaximumWaitSeconds = 10f;

	public const int MaximumRehitchAttempts = 3;

	public const float MaximumPullerArrivalDistance = 3f;

	public const float MinimumPullerMoveDistance = 1f;

	public const float AllyMaximumWaitSeconds = 15f;

	public const float AllyMaximumPullerArrivalDistance = 30f;

	public static bool IsPullerReady(bool pullerLoaded, bool pullerValid, float horizontalDistanceToPlayer, float distanceFromSource, float sourceDistanceToPlayer)
	{
		if (pullerLoaded && pullerValid && horizontalDistanceToPlayer <= 3f)
		{
			if (!(distanceFromSource > 1f))
			{
				return sourceDistanceToPlayer <= 3f;
			}
			return true;
		}
		return false;
	}

	public static bool IsAllyCartInRange(float cartDistance, float pullerDistance, float searchRadius)
	{
		if (!(cartDistance <= searchRadius))
		{
			return pullerDistance <= searchRadius;
		}
		return true;
	}

	public static bool IsAllyPullerReady(bool pullerLoaded, bool pullerValid, bool stillInTransport, float distanceToPlayer)
	{
		if (pullerLoaded && pullerValid && !stillInTransport)
		{
			return distanceToPlayer <= 30f;
		}
		return false;
	}

	public static bool IsCreatureCartTransportEnabled(bool serverEnabled, bool playerEnabled, bool creaturesApiRequiredAndMissing)
	{
		if (serverEnabled && playerEnabled)
		{
			return !creaturesApiRequiredAndMissing;
		}
		return false;
	}

	public static float RiderPushDistance(float cartLocalZFromPuller)
	{
		if (!(cartLocalZFromPuller < 0f))
		{
			return 0f;
		}
		return 0f - cartLocalZFromPuller;
	}

	public static MountCartArrivalAction Plan(bool pullerReady, float elapsedSeconds, float timeoutSeconds, bool cartLoaded, bool recordOwned, bool recordPlaced, int failedRehitchAttempts = 0, int maximumRehitchAttempts = 3)
	{
		if (elapsedSeconds >= timeoutSeconds || failedRehitchAttempts >= maximumRehitchAttempts)
		{
			return MountCartArrivalAction.GiveUp;
		}
		if (pullerReady)
		{
			if (cartLoaded)
			{
				return MountCartArrivalAction.PlaceAndRehitch;
			}
			if (recordOwned && !recordPlaced)
			{
				return MountCartArrivalAction.PlaceRecord;
			}
		}
		return MountCartArrivalAction.Wait;
	}
}

internal enum MountCartArrivalAction
{
	Wait,
	PlaceRecord,
	PlaceAndRehitch,
	GiveUp
}

internal static class CartTransportDiagnostics
{
	public static string Player(Player player)
	{
		return "player=" + SafeName(player) + " playerId=" + SafeId(player);
	}

	public static string Cart(Vagon cart)
	{
		return "cart=" + SafePrefab(cart) + " cartId=" + SafeId(cart);
	}

	public static string Event(Player player, CartTransitionKind transition, string outcome, Vagon cart = null, bool? attached = null, int? attempt = null, Vector3? position = null)
	{
		return $"cart-transition outcome={outcome} transition={transition} {Player(player)}" + ((cart == null) ? string.Empty : (" " + Cart(cart))) + (attached.HasValue ? $" attached={attached.Value}" : string.Empty) + (attempt.HasValue ? $" attempt={attempt.Value}" : string.Empty) + (position.HasValue ? (" position=" + Format(position.Value)) : string.Empty);
	}

	public static string Format(Vector3 position)
	{
		return $"({position.x:0.##},{position.y:0.##},{position.z:0.##})";
	}

	private static string SafeName(Player player)
	{
		try
		{
			return string.IsNullOrWhiteSpace(player.GetPlayerName()) ? "<unknown>" : player.GetPlayerName();
		}
		catch
		{
			return "<unknown>";
		}
	}

	private static string SafePrefab(Vagon cart)
	{
		try
		{
			return cart.m_nview?.GetPrefabName() ?? "<unknown>";
		}
		catch
		{
			return "<unknown>";
		}
	}

	private static string SafeId(Player player)
	{
		try
		{
			return player.GetZDOID().ToString();
		}
		catch
		{
			return "<unknown>";
		}
	}

	private static string SafeId(Vagon cart)
	{
		try
		{
			return cart.m_nview?.GetZDO()?.m_uid.ToString() ?? "<unknown>";
		}
		catch
		{
			return "<unknown>";
		}
	}
}
