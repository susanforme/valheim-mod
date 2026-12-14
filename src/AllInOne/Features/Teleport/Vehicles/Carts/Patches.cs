// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using HarmonyLib;
using UnityEngine;
using AllInOne.Vehicles.Controls;

namespace AllInOne.Vehicles.Carts;

[HarmonyPatch(typeof(Humanoid), "IsTeleportable")]
internal static class HumanoidCartTeleportablePatch
{
	internal static bool LastAllowAllItems;

	internal static int LastAllowAllItemsFrame = -1;

	private static void Postfix(Humanoid __instance, bool allowAllItems, ref bool __result)
	{
		if (__instance is Player)
		{
			LastAllowAllItems = allowAllItems;
			LastAllowAllItemsFrame = Time.frameCount;
		}
		if (__result && CartsModule.IsEnabled && __instance is Player player && CartsModule.Policy.IsTransitionEnabled(CartTransitionKind.Portal, CartsModule.BasementsInstalled) && (CartTransport.TryGetAttached(player, CartsModule.Policy, out Vagon cart) || CartTransport.TryGetMountCart(player, CartsModule.Policy, out cart)))
		{
			__result = CartTransport.CartIsTeleportable(cart, allowAllItems);
		}
	}
}

[HarmonyPatch(typeof(Player), "TeleportTo")]
internal static class PlayerCartTeleportPatch
{
	private readonly struct TeleportCartState(bool shouldTransport, Vagon cart, CartTransitionKind transition, bool wasAttached, CartAttachedPose? attachedPose, MountCartCapture mount = null)
	{
		public bool ShouldTransport { get; } = shouldTransport;

		public Vagon Cart { get; } = cart;

		public CartTransitionKind Transition { get; } = transition;

		public bool WasAttached { get; } = wasAttached;

		public CartAttachedPose? AttachedPose { get; } = attachedPose;

		public MountCartCapture Mount { get; } = mount;
	}

	private static bool Prefix(Player __instance, Vector3 pos, Quaternion rot, bool distantTeleport, out TeleportCartState __state)
	{
		__state = default(TeleportCartState);
		if (__instance != Player.m_localPlayer)
		{
			return true;
		}
		if (CartsModule.IsEnabled)
		{
			CartTransport.PrepareDirectPortalCart(__instance, CartsModule.Policy);
		}
		if (!CartsModule.IsEnabled)
		{
			return true;
		}
		CartTransitionKind cartTransitionKind = CartTransport.ClassifyCurrentTransition(__instance);
		if (!CartsModule.Policy.IsTransitionEnabled(cartTransitionKind, CartsModule.BasementsInstalled))
		{
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(__instance, cartTransitionKind, "skipped-policy", null, true));
			return true;
		}
		bool flag = false;
		Vagon cart2;
		if (!CartTransport.TryGetTransportCart(__instance, CartsModule.Policy, out Vagon cart, out bool isAttached))
		{
			if (!CartTransport.TryGetMountCart(__instance, CartsModule.Policy, out cart))
			{
				return true;
			}
			flag = true;
		}
		else if (!isAttached && CartTransport.TryGetMountCart(__instance, CartsModule.Policy, out cart2) && cart2 == cart)
		{
			flag = true;
		}
		MountCartCapture mountCartCapture = (flag ? CartTransport.CaptureMountCart(__instance, cart) : null);
		if (flag && mountCartCapture == null)
		{
			return true;
		}
		if (cartTransitionKind == CartTransitionKind.Portal && CartTransport.IsWorldTeleportBlocked())
		{
			__instance.Message(MessageHud.MessageType.Center, Loc.T("CartShortcutInput.The_world_settings_do_not_allow_teleporting"));
			return false;
		}
		if (!CartTransport.HasVerticalClearance(cart, pos, rot, CartsModule.Policy, out var availableHeight, out var cartHeight, cartTransitionKind, !isAttached && !flag))
		{
			CartsModule.Log.LogWarning(string.Format("{0} availableHeight={1:0.#} cartHeight={2:0.#}", CartTransportDiagnostics.Event(__instance, cartTransitionKind, "blocked-clearance", cart, true), availableHeight, cartHeight));
			if (MessageHud.instance != null && Localization.instance != null)
			{
				MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Localization.instance.Localize(Loc.T("Patches.The_destination_ceiling_is_too_low_for")));
			}
			return true;
		}
		__state = new TeleportCartState(shouldTransport: true, cart, cartTransitionKind, isAttached, isAttached ? new CartAttachedPose?(CartTransport.CaptureAttachedPose(__instance, cart)) : ((CartAttachedPose?)null), mountCartCapture);
		return true;
	}

	private static void Postfix(Player __instance, Vector3 pos, Quaternion rot, bool distantTeleport, TeleportCartState __state, bool __result)
	{
		if (__instance != Player.m_localPlayer)
		{
			return;
		}
		CartTransport.EndDirectPortalCart();
		Vagon cart = __state.Cart;
		if (!__state.ShouldTransport || !__result || cart == null)
		{
			CartTransport.ClearExplicitTargetCart();
			CartTransport.ClearDungeonTransition();
			return;
		}
		// Even local dungeon journeys use the deferred path. A network reply can
		// arrive after the player has finished teleporting.
		CartTransport.BeginPendingTransport(cart, __state.WasAttached, __state.Transition,
			pos, rot, __state.AttachedPose, CartsModule.Policy, __state.Mount);
		CartTransport.ClearExplicitTargetCart();
		CartTransport.ClearDungeonTransition();
	}
}

[HarmonyPatch(typeof(Player), "TeleportTo")]
internal static class PlayerAllyCartTeleportPatch
{
	private static void Prefix(Player __instance)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			if (!CartsModule.IsEnabled)
			{
				AllyCartTransport.Cancel();
			}
			else
			{
				AllyCartTransport.Stage(__instance, CartsModule.Policy, CartTransport.ClassifyCurrentTransition(__instance));
			}
		}
	}

	private static void Postfix(Player __instance, bool __result)
	{
		if (__instance == Player.m_localPlayer)
		{
			AllyCartTransport.DiscardStagedUnless(__result);
		}
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class PlayerCartHotkeyPatch
{
	private static void Prefix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			CartShortcutInput.ProcessPlayerUpdate(__instance);
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class PlayerCartArrivalPatch
{
	private static void Prefix(Player __instance, out bool __state)
	{
		__state = __instance.IsTeleporting();
	}

	[HarmonyPriority(800)]
	private static void Postfix(Player __instance, bool __state)
	{
		if (__instance != Player.m_localPlayer)
		{
			return;
		}
		if (!__instance.IsTeleporting())
		{
			if (__state)
			{
				AllyCartTransport.OnArrivalFrame(__instance);
			}
			AllyCartTransport.Tick(__instance, CartsModule.Policy);
		}
		if (CartTransport.HasPendingTransport && CartTransport.CanContinuePendingTransport(__instance) && !__instance.IsTeleporting())
		{
			CartTransport.PushRiderForMountCart(__instance, CartsModule.Policy);
			if (ZNetScene.instance == null || !ZNetScene.instance.IsAreaReady(__instance.transform.position))
			{
				CartTransport.ObserveDestinationAreaUnavailable(__instance);
			}
			else
			{
				CartTransport.CompleteAfterArrival(__instance, CartsModule.Policy);
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "OnDeath")]
internal static class PlayerCartDeathPatch
{
	private static void Postfix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			CartTransport.CancelPending();
		}
	}
}

[HarmonyPatch(typeof(Teleport), "Interact")]
internal static class TeleportCartTransitionPatch
{
	private static void Prefix(Teleport __instance)
	{
		if (CartsModule.IsEnabled && !(__instance.m_targetPoint == null))
		{
			CartTransport.EnterDungeonTransition();
		}
	}

	private static void Postfix()
	{
		CartTransport.ExitDungeonTransition();
	}
}

[HarmonyPatch(typeof(Teleport), "GetHoverText")]
internal static class TeleportHoverPatch
{
	private static void Postfix(Teleport __instance, ref string __result)
	{
		__result = CartTransport.AppendHoverHint(__result, CartTransport.GetDungeonHoverTransitionKind(), __instance);
	}
}

[HarmonyPatch(typeof(TeleportWorld), "Teleport")]
internal static class TeleportWorldCartTransitionPatch
{
	private static void Prefix(TeleportWorld __instance)
	{
		VehicleAuthority.SetSource(__instance);
		if (CartsModule.IsEnabled)
		{
			CartTransport.EnterPortalTransition();
		}
	}

	private static void Postfix()
	{
		CartTransport.ExitPortalTransition();
		VehicleAuthority.SetSource(null);
	}
}

[HarmonyPatch(typeof(TeleportWorldTrigger), "OnTriggerEnter")]
internal static class TeleportWorldTriggerCartTransitionPatch
{
	private static void Prefix(TeleportWorldTrigger __instance, Collider colliderIn)
	{
		Player component = colliderIn.GetComponent<Player>();
		if (component != null && component == Player.m_localPlayer)
		{
			VehicleAuthority.RememberSource(__instance.m_teleportWorld);
			CartTransport.ObservePortalEntry(component);
		}
	}
}

[HarmonyPatch(typeof(TeleportWorld), "GetHoverText")]
internal static class TeleportWorldHoverPatch
{
	private static void Postfix(TeleportWorld __instance, ref string __result)
	{
		__result = CartTransport.AppendHoverHint(__result, CartTransitionKind.Portal, __instance);
	}
}

[HarmonyPatch(typeof(Vagon), "Update")]
internal static class VagonStaleHitchPatch
{
	[HarmonyPriority(800)]
	private static void Prefix(Vagon __instance)
	{
		if (CartsModule.IsEnabled && !(__instance.m_attachJoin != null))
		{
			ZNetView nview = __instance.m_nview;
			if (!(nview == null) && nview.IsValid() && CartHitchDecision.ShouldClearStaleFlag(nview.IsOwner(), hasJoint: false, CartTransport.SavedHitchFlag(__instance)))
			{
				__instance.Detach();
				CartsModule.LogDiagnostic($"Cleared a saved hitch without a joint: cartId={nview.GetZDO().m_uid}");
			}
		}
	}
}

[HarmonyPatch(typeof(ZInput), "GetButtonDown")]
internal static class ZInputCartGetButtonDownPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!CartShortcutInput.TrySuppress(name, ButtonQueryKind.Down))
		{
			return true;
		}
		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(ZInput), "GetButton")]
internal static class ZInputCartGetButtonPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!CartShortcutInput.TrySuppress(name, ButtonQueryKind.Held))
		{
			return true;
		}
		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(ZInput), "GetButtonUp")]
internal static class ZInputCartGetButtonUpPatch
{
	private static bool Prefix(string name, ref bool __result)
	{
		if (!CartShortcutInput.TrySuppress(name, ButtonQueryKind.Up))
		{
			return true;
		}
		__result = false;
		return false;
	}
}
