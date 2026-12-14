// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AllInOne.Vehicles.Carts;

internal static class CartArrivalDecision
{
	public const float MaximumFootprintFloorDifference = 0.75f;

	public const float MaximumLiveLandingDistance = 3f;

	public static bool IsFootprintFloorAcceptable(float pivotFloorHeight, float cornerFloorHeight)
	{
		return Math.Abs(pivotFloorHeight - cornerFloorHeight) <= 0.75f;
	}

	public static bool IsLiveAtRequestedLanding(bool liveCartFound, bool recordMoved, float distanceToLanding)
	{
		if (liveCartFound)
		{
			if (recordMoved)
			{
				return distanceToLanding <= 3f;
			}
			return true;
		}
		return false;
	}

	public static bool ShouldDeferDetachedHotkey(bool isHotkeyTarget, bool wasAttachedAtDeparture)
	{
		if (isHotkeyTarget)
		{
			return !wasAttachedAtDeparture;
		}
		return false;
	}

	public static bool ShouldExpireDetachedHotkeyAreaWait(bool isDetachedHotkey, float elapsedSeconds, float timeoutSeconds)
	{
		if (isDetachedHotkey)
		{
			return elapsedSeconds >= timeoutSeconds;
		}
		return false;
	}

	public static CartArrivalAction Plan(bool wasAttachedAtDeparture, int attempts, bool hasPlacedCart, bool cartFound, bool verifiedAttached, int maximumAttempts)
	{
		if (!cartFound)
		{
			if (attempts < maximumAttempts)
			{
				return CartArrivalAction.WaitForCart;
			}
			return CartArrivalAction.Timeout;
		}
		if (!wasAttachedAtDeparture)
		{
			if (!hasPlacedCart)
			{
				return CartArrivalAction.PlaceDetachedAndComplete;
			}
			return CartArrivalAction.CompleteDetached;
		}
		if (verifiedAttached)
		{
			return CartArrivalAction.CompleteAttached;
		}
		if (!hasPlacedCart)
		{
			return CartArrivalAction.PlaceAttachedAndRetry;
		}
		return CartArrivalAction.RetryAttach;
	}

	public static CartArrivalAction FinishAttachedRetry(bool verifiedAttached, int attempts, int maximumAttempts)
	{
		if (!verifiedAttached)
		{
			if (attempts < maximumAttempts)
			{
				return CartArrivalAction.RetryAttach;
			}
			return CartArrivalAction.Timeout;
		}
		return CartArrivalAction.CompleteAttached;
	}

	public static bool ShouldMarkPlaced(CartArrivalAction action, bool placementSucceeded)
	{
		bool flag = placementSucceeded;
		if (flag)
		{
			bool flag2 = (uint)(action - 1) <= 1u;
			flag = flag2;
		}
		return flag;
	}

	public static bool ShouldPlaceOwnedUnloadedAttachedCart(bool wasAttachedAtDeparture, bool hasPlacedCart, bool liveCartFound, bool recordFound, bool sourceOwnershipCaptured)
	{
		return wasAttachedAtDeparture && !hasPlacedCart && !liveCartFound && recordFound && sourceOwnershipCaptured;
	}

	public static bool ShouldPlaceOwnedUnloadedDetachedHotkeyCart(bool isDetachedHotkey, bool hasPlacedCart, bool liveCartFound, bool recordFound, bool recordLocallyOwned, bool sourceOwnershipCaptured, bool sourceGeometryCaptured)
	{
		return isDetachedHotkey && !hasPlacedCart && !liveCartFound && recordFound && recordLocallyOwned && sourceOwnershipCaptured && sourceGeometryCaptured;
	}
}

internal enum CartArrivalAction
{
	WaitForCart,
	PlaceDetachedAndComplete,
	PlaceAttachedAndRetry,
	RetryAttach,
	CompleteDetached,
	CompleteAttached,
	Timeout
}

public sealed class EffectiveCartPolicy
{
	public CartServerPolicy ServerPolicy { get; }

	public PlayerCartPreferences PlayerPreferences { get; }

	public float SearchRadius => ServerPolicy.Carts.SearchRadius;

	public float ForwardOffset => ServerPolicy.Placement.ForwardOffset;

	public float ReattachRadius => ServerPolicy.Placement.ReattachRadius;

	public bool MountCartsEnabled
	{
		get
		{
			if (ServerPolicy.Carts.PulledByCreatures.Mounts)
			{
				return PlayerPreferences.Carts.PulledByCreatures.Mounts;
			}
			return false;
		}
	}

	public bool AllyCartsEnabled
	{
		get
		{
			if (ServerPolicy.Carts.PulledByCreatures.Allies)
			{
				return PlayerPreferences.Carts.PulledByCreatures.Allies;
			}
			return false;
		}
	}

	private EffectiveCartPolicy(CartServerPolicy serverPolicy, PlayerCartPreferences playerPreferences)
	{
		ServerPolicy = serverPolicy;
		PlayerPreferences = playerPreferences;
	}

	public static EffectiveCartPolicy Create(CartServerPolicy server, PlayerCartPreferences player)
	{
		CartServerPolicyValidator.Validate(server);
		PlayerCartPreferencesValidator.Validate(player);
		return new EffectiveCartPolicy(server, player);
	}

	public bool IsTransitionEnabled(CartTransitionKind kind, bool basementsInstalled)
	{
		if (ServerPolicy.Carts.Enabled && PlayerPreferences.Carts.Enabled && CartTransitionPolicy.IsEnabled(ServerPolicy.Carts.Teleport, kind, basementsInstalled))
		{
			return CartTransitionPolicy.IsEnabled(PlayerPreferences.Carts.Teleport, kind, basementsInstalled);
		}
		return false;
	}
}

internal static class CartEnvironmentDecision
{
	public static bool IsBasement(string environmentName)
	{
		if (!string.Equals(environmentName, "Basement", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(environmentName, "Undercroft", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}

internal static class CartHitchDecision
{
	public static bool ShouldClearStaleFlag(bool isOwner, bool hasJoint, bool savedFlag)
	{
		return isOwner && !hasJoint && savedFlag;
	}
}

internal static class CartPlacementDecision
{
	public const float TerrainClearanceOffset = 0.4f;

	public static bool UsesNativeTargetWithoutPreOffset()
	{
		return true;
	}

	public static bool UsesNativeTargetHeight(CartTransitionKind transition)
	{
		return transition != CartTransitionKind.Portal;
	}

	public static float DetachedForwardDistance(float configuredForwardOffset, float projectedCartExtent)
	{
		return configuredForwardOffset + Math.Max(0f, projectedCartExtent);
	}
}

public sealed class PlayerCartPreferences
{
	public int SchemaVersion { get; set; } = 1;

	public PlayerCartFeaturePreferences Carts { get; set; } = new PlayerCartFeaturePreferences();

	public static PlayerCartPreferences CreateDefault()
	{
		return new PlayerCartPreferences();
	}
}

public sealed class PlayerCartFeaturePreferences
{
	public bool Enabled { get; set; } = true;

	public PlayerCartTeleportConfig Teleport { get; set; } = new PlayerCartTeleportConfig();

	public CartPulledByCreaturesConfig PulledByCreatures { get; set; } = new CartPulledByCreaturesConfig();
}

public sealed class PlayerCartTeleportConfig
{
	public CartPortalTransportConfig Portals { get; set; } = new CartPortalTransportConfig();

	public CartTransitionToggleConfig Dungeons { get; set; } = new CartTransitionToggleConfig();

	public CartTransitionToggleConfig Basements { get; set; } = new CartTransitionToggleConfig();
}

public static class PlayerCartPreferencesValidator
{
	public static void Validate(PlayerCartPreferences preferences)
	{
		if (preferences == null)
		{
			throw new InvalidDataException("Player cart preferences cannot be null.");
		}
		if (preferences.SchemaVersion != 1)
		{
			throw new InvalidDataException("Only SchemaVersion 1 is supported.");
		}
		if (preferences.Carts == null || preferences.Carts.Teleport == null || preferences.Carts.Teleport.Portals == null || preferences.Carts.Teleport.Dungeons == null || preferences.Carts.Teleport.Basements == null)
		{
			throw new InvalidDataException("Carts and Carts.Teleport sections are required.");
		}
		PlayerCartFeaturePreferences carts = preferences.Carts;
		if (carts.PulledByCreatures == null)
		{
			CartPulledByCreaturesConfig cartPulledByCreaturesConfig = (carts.PulledByCreatures = new CartPulledByCreaturesConfig());
		}
	}
}

public sealed class CartServerPolicy
{
	public int SchemaVersion { get; set; } = 1;

	public CartFeatureConfig Carts { get; set; } = new CartFeatureConfig();

	public CartPlacementConfig Placement { get; set; } = new CartPlacementConfig();
}

public sealed class CartFeatureConfig
{
	public bool Enabled { get; set; } = true;

	public CartTeleportConfig Teleport { get; set; } = new CartTeleportConfig();

	public float SearchRadius { get; set; } = 10f;

	public CartPulledByCreaturesConfig PulledByCreatures { get; set; } = new CartPulledByCreaturesConfig();
}

public sealed class CartTeleportConfig
{
	public CartPortalTransportConfig Portals { get; set; } = new CartPortalTransportConfig();

	public CartTransitionToggleConfig Dungeons { get; set; } = new CartTransitionToggleConfig();

	public CartTransitionToggleConfig Basements { get; set; } = new CartTransitionToggleConfig();
}

public sealed class CartPulledByCreaturesConfig
{
	public bool Mounts { get; set; } = true;

	public bool Allies { get; set; } = true;
}

public sealed class CartPortalTransportConfig
{
	public bool Enabled { get; set; } = true;
}

public sealed class CartTransitionToggleConfig
{
	public bool Enabled { get; set; } = true;
}

public sealed class CartPlacementConfig
{
	public float ForwardOffset { get; set; } = 0.8f;

	public float ReattachRadius { get; set; } = 15f;
}

public static class CartServerPolicyValidator
{
	public static void Validate(CartServerPolicy policy)
	{
		if (policy == null)
		{
			throw new InvalidDataException("Cart server policy cannot be null.");
		}
		if (policy.SchemaVersion != 1)
		{
			throw new InvalidDataException("Only SchemaVersion 1 is supported.");
		}
		if (policy.Carts == null || policy.Carts.Teleport == null || policy.Placement == null || policy.Carts.Teleport.Portals == null || policy.Carts.Teleport.Dungeons == null || policy.Carts.Teleport.Basements == null)
		{
			throw new InvalidDataException("Carts, Carts.Teleport, Carts.Teleport.Portals, Carts.Teleport.Dungeons, Carts.Teleport.Basements, and Placement sections are required.");
		}
		CartFeatureConfig carts = policy.Carts;
		if (carts.PulledByCreatures == null)
		{
			CartPulledByCreaturesConfig cartPulledByCreaturesConfig = (carts.PulledByCreatures = new CartPulledByCreaturesConfig());
		}
		if (float.IsNaN(policy.Carts.SearchRadius) || policy.Carts.SearchRadius <= 0f || policy.Carts.SearchRadius > 100f)
		{
			throw new InvalidDataException("Carts.SearchRadius must be between 0 and 100.");
		}
		if (float.IsNaN(policy.Placement.ForwardOffset) || float.IsNaN(policy.Placement.ReattachRadius) ||
			policy.Placement.ForwardOffset <= 0f || policy.Placement.ForwardOffset > 20f || policy.Placement.ReattachRadius <= 0f || policy.Placement.ReattachRadius > 100f)
		{
			throw new InvalidDataException("Placement.ForwardOffset must be between 0 and 20 and Placement.ReattachRadius must be between 0 and 100.");
		}
	}
}

public enum CartTransitionKind
{
	Portal,
	Dungeon,
	Basement
}

internal static class CartTransitionPolicy
{
	public static bool IsEnabled(CartTeleportConfig config, CartTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case CartTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case CartTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}

	public static bool IsEnabled(PlayerCartTeleportConfig config, CartTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case CartTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case CartTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}
}

internal static class CartTransportDecision
{
	public static bool CanUseUnattachedTarget(bool hasExplicitTarget, bool targetIsAttached, bool targetInSearchRadius)
	{
		return hasExplicitTarget && !targetIsAttached && targetInSearchRadius;
	}

	public static bool IsFreeForHotkey(bool hitchedToAnyone, bool storageInUse)
	{
		if (!hitchedToAnyone)
		{
			return !storageInUse;
		}
		return false;
	}
}

internal static class AllyCartCargoDecision
{
	public static bool MayTravel(bool isPortal, bool nativeCheckRanThisFrame, bool nativeAllowAllItems, bool cartTeleportableWithoutAllowAll, bool cartTeleportableWithAllowAll)
	{
		if (!isPortal || !nativeCheckRanThisFrame)
		{
			return true;
		}
		if (!nativeAllowAllItems)
		{
			return cartTeleportableWithoutAllowAll;
		}
		return cartTeleportableWithAllowAll;
	}
}

internal enum CartShortcutTarget
{
	None,
	Attached,
	Nearby
}

internal static class CartShortcutDecision
{
	public static CartShortcutTarget Select(bool hasAttachedCart, bool hasNearbyFreeCart)
	{
		if (!hasAttachedCart)
		{
			if (!hasNearbyFreeCart)
			{
				return CartShortcutTarget.None;
			}
			return CartShortcutTarget.Nearby;
		}
		return CartShortcutTarget.Attached;
	}
}

internal static class CartWorldGate
{
	public static bool ShouldBlock(bool noPortals, bool noBossPortals, bool bossEventActive)
	{
		if (!noPortals)
		{
			return noBossPortals && bossEventActive;
		}
		return true;
	}
}
