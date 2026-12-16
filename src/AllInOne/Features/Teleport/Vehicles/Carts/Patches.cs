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

internal static class CartDeparture
{
	internal readonly struct TeleportCartState(bool shouldTransport, Vagon cart, CartTransitionKind transition, bool wasAttached, CartAttachedPose? attachedPose, MountCartCapture mount = null)
	{
		public bool ShouldTransport { get; } = shouldTransport;

		public Vagon Cart { get; } = cart;

		public CartTransitionKind Transition { get; } = transition;

		public bool WasAttached { get; } = wasAttached;

		public CartAttachedPose? AttachedPose { get; } = attachedPose;

		public MountCartCapture Mount { get; } = mount;
	}

	internal static bool Prepare(Player player, Vector3 pos, Quaternion rot, out TeleportCartState state)
	{
		state = default;
		if (!CartsModule.IsEnabled) return true;
		CartTransport.PrepareDirectPortalCart(player, CartsModule.Policy);
		CartTransitionKind cartTransitionKind = CartTransport.ClassifyCurrentTransition(player);
		if (!CartsModule.Policy.IsTransitionEnabled(cartTransitionKind, CartsModule.BasementsInstalled))
		{
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, cartTransitionKind, "skipped-policy", null, true));
			return true;
		}
		bool flag = false;
		Vagon cart2;
		if (!CartTransport.TryGetTransportCart(player, CartsModule.Policy, out Vagon cart, out bool isAttached))
		{
			if (!CartTransport.TryGetMountCart(player, CartsModule.Policy, out cart))
			{
				return true;
			}
			flag = true;
		}
		else if (!isAttached && CartTransport.TryGetMountCart(player, CartsModule.Policy, out cart2) && cart2 == cart)
		{
			flag = true;
		}
		MountCartCapture mountCartCapture = (flag ? CartTransport.CaptureMountCart(player, cart) : null);
		if (flag && mountCartCapture == null)
		{
			return true;
		}
		if (cartTransitionKind == CartTransitionKind.Portal && CartTransport.IsWorldTeleportBlocked())
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("CartShortcutInput.The_world_settings_do_not_allow_teleporting"));
			return false;
		}
		if (!CartTransport.HasVerticalClearance(cart, pos, rot, CartsModule.Policy, out var availableHeight, out var cartHeight, cartTransitionKind, !isAttached && !flag))
		{
			CartsModule.Log.LogWarning(string.Format("{0} availableHeight={1:0.#} cartHeight={2:0.#}", CartTransportDiagnostics.Event(player, cartTransitionKind, "blocked-clearance", cart, true), availableHeight, cartHeight));
			if (MessageHud.instance != null && Localization.instance != null)
			{
				MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Localization.instance.Localize(Loc.T("Patches.The_destination_ceiling_is_too_low_for")));
			}
			return true;
		}
		state = new TeleportCartState(shouldTransport: true, cart, cartTransitionKind, isAttached, isAttached ? new CartAttachedPose?(CartTransport.CaptureAttachedPose(player, cart)) : ((CartAttachedPose?)null), mountCartCapture);
		return true;
	}

	internal static void Accept(Player player, Vector3 pos, Quaternion rot, TeleportCartState state)
	{
		if (!CartsModule.IsEnabled)
		{
			AllyCartTransport.Cancel();
			return;
		}
		// TeleportTo starts the transition. The player and hitch are still at the
		// source until UpdateTeleport, so rejected trips need no ally-cart scan.
		AllyCartTransport.Begin(player, CartsModule.Policy, CartTransport.ClassifyCurrentTransition(player), state.Cart);
		if (state.ShouldTransport && state.Cart != null)
			CartTransport.BeginPendingTransport(state.Cart, state.WasAttached, state.Transition,
				pos, rot, state.AttachedPose, CartsModule.Policy, state.Mount);
	}

	internal static void Clear()
	{
		CartTransport.EndDirectPortalCart();
		CartTransport.ClearExplicitTargetCart();
		CartTransport.ClearDungeonTransition();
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
	private static void Prefix(Teleport __instance, Humanoid character, bool hold, bool __runOriginal, out bool __state)
	{
		__state = __runOriginal && !hold && character == Player.m_localPlayer && CartsModule.IsEnabled && __instance.m_targetPoint != null;
		if (__state)
		{
			CartTransport.EnterDungeonTransition();
		}
	}

	private static void Finalizer(bool __state)
	{
		if (__state) CartTransport.ClearDungeonTransition();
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
	private static void Prefix(TeleportWorld __instance, Player player, bool __runOriginal, out bool __state)
	{
		__state = __runOriginal && player == Player.m_localPlayer;
		if (!__state) return;
		VehicleAuthority.SetSource(__instance);
		if (CartsModule.IsEnabled)
		{
			CartTransport.EnterPortalTransition();
		}
	}

	private static void Finalizer(bool __state)
	{
		if (!__state) return;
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
				VehicleModule.Diagnostics?.Write($"Cleared a saved hitch without a joint: cartId={nview.GetZDO().m_uid}");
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
