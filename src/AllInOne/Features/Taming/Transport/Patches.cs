// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace TeleportCreatures;

[HarmonyPatch(typeof(Player), "TeleportTo")]
internal static class DirectPortalCreatureTeleportPatch
{
	private static bool Prefix(Player __instance, out PortalTransitionState.DirectTeleportCapture __state)
	{
		__state = default(PortalTransitionState.DirectTeleportCapture);
		if (__instance != Player.m_localPlayer)
		{
			return true;
		}
		if (!TransportModule.IsEnabled)
		{
			PortalTransitionState.EndDirectTeleport();
			return true;
		}
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		if (!policy.ShouldEvaluatePortalWork(TransportModule.BasementsInstalled))
		{
			PortalTransitionState.EndDirectTeleport();
			return true;
		}
		__state = PortalTransitionState.BeginDirectTeleport(__instance);
		if (!__state.IsValid)
		{
			return true;
		}
		try
		{
			bool isBasement = TransportModule.BasementsInstalled && EnvMan.instance != null && EnvMan.instance.GetCurrentEnvironment().m_name == "Basement";
			bool shouldCountEnemiesForPortalBlock = policy.ShouldCountEnemiesForPortalBlock;
			int num = (shouldCountEnemiesForPortalBlock ? AllyTransport.CountEligibleEnemies(__instance, __state.Context, requirePortalTransportEnabled: false) : 0);
			if (shouldCountEnemiesForPortalBlock && DirectTeleportDecision.ShouldBlockPortal(__instance == Player.m_localPlayer, isBasement, __state.IsValid, TransportModule.IsEnabled, policy.ServerPolicy.Enemies.Enabled, policy.ServerPolicy.Enemies.Mode, num))
			{
				PortalEnemyDisplay.ShowVikingsDontRunAlert(__instance, num);
				TransportModule.LogDiagnostic("Blocked direct portal transition because an eligible enemy is nearby (Enemies.Mode: VikingsDontRun).");
				PortalTransitionState.EndDirectTeleport();
				__state = default(PortalTransitionState.DirectTeleportCapture);
				return false;
			}
		}
		catch (Exception ex)
		{
			TransportModule.LogDiagnostic("Could not safely evaluate Enemies.Mode on the direct portal path; allowing the vanilla transition: " + ex.Message);
		}
		return true;
	}

	private static void Postfix(Player __instance, bool __result, PortalTransitionState.DirectTeleportCapture __state)
	{
		if (__result && __instance == Player.m_localPlayer && TransportModule.IsEnabled)
		{
			try
			{
				TransportTransitionKind kind = (DungeonCreatureTeleportPatch.IsInteracting ? DungeonCreatureTeleportPatch.ResolveKind(__instance) : TransportTransitionKind.Portal);
				TransportAuthority.Reset();
				MountTransport.OnTeleportAccepted(__instance, kind);
			}
			catch (Exception arg)
			{
				TransportModule.Log.LogError($"Could not capture the mount for a teleport: {arg}");
			}
		}
		if (!__state.IsValid)
		{
			return;
		}
		try
		{
			bool isBasement = TransportModule.BasementsInstalled && EnvMan.instance != null && EnvMan.instance.GetCurrentEnvironment().m_name == "Basement";
			if (DirectTeleportDecision.ShouldCapture(__result, __instance == Player.m_localPlayer, isBasement, nativePortalTransition: false, __state.IsValid, TransportModule.IsEnabled && TransportModule.Policy.ShouldCapturePortalTransport(TransportModule.BasementsInstalled)))
			{
				AllyTransport.CaptureEligibleAllies(__instance, TransportTransitionKind.Portal, __state.Context);
				TransportModule.LogDiagnostic("Captured creature portal transport through the direct Player.TeleportTo compatibility path.");
			}
		}
		catch (Exception arg2)
		{
			TransportModule.Log.LogError($"Could not capture creatures for a direct portal teleport: {arg2}");
		}
		finally
		{
			PortalTransitionState.EndDirectTeleport();
		}
	}
}

[HarmonyPatch(typeof(Teleport), "Interact")]
internal static class DungeonCreatureTeleportPatch
{
	internal static bool IsInteracting { get; private set; }

	private static void Prefix(Humanoid character, bool hold)
	{
		if (!hold && !(character != Player.m_localPlayer))
		{
			PortalTransitionState.Clear();
			IsInteracting = true;
		}
	}

	private static void Finalizer()
	{
		IsInteracting = false;
	}

	internal static TransportTransitionKind ResolveKind(Player player)
	{
		if (!TransportModule.BasementsInstalled || !(EnvMan.instance != null) || (!(EnvMan.instance.GetCurrentEnvironment().m_name == "Basement") && !(EnvMan.instance.GetCurrentEnvironment().m_name == "Undercroft")))
		{
			if (!player.InInterior())
			{
				return TransportTransitionKind.DungeonEntry;
			}
			return TransportTransitionKind.DungeonExit;
		}
		return TransportTransitionKind.Basement;
	}

	private static void Postfix(Humanoid character, bool hold, Teleport __instance, bool __result)
	{
		if (!__result || hold || __instance.m_targetPoint == null || !(character is Player player) || !TransportModule.IsEnabled || !player.IsTeleporting())
		{
			return;
		}
		TransportTransitionKind transportTransitionKind = ResolveKind(player);
		try
		{
			AllyTransport.CaptureEligibleAllies(player, transportTransitionKind);
		}
		catch (Exception arg)
		{
			TransportModule.Log.LogError($"Could not capture creatures for a {transportTransitionKind} teleport: {arg}");
		}
	}
}

[HarmonyPatch(typeof(Teleport), "OnTriggerEnter")]
internal static class DungeonDoorMountTriggerPatch
{
	[HarmonyPriority(800)]
	private static void Prefix(Teleport __instance, ref Collider collider)
	{
		if (__instance.m_targetPoint == null)
		{
			return;
		}
		try
		{
			Collider riderColliderForMountTouch = MountTransport.GetRiderColliderForMountTouch(__instance, collider, DungeonCreatureTeleportPatch.ResolveKind);
			if (riderColliderForMountTouch != null)
			{
				collider = riderColliderForMountTouch;
			}
		}
		catch (Exception ex)
		{
			TransportModule.LogDiagnostic("Could not forward a mount's dungeon door touch: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class PlayerCreatureArrivalPatch
{
	private static void Prefix(Player __instance, out bool __state)
	{
		__state = __instance.IsTeleporting();
	}

	[HarmonyPriority(0)]
	private static void Postfix(Player __instance, bool __state)
	{
		if (!__state || __instance.IsTeleporting())
		{
			return;
		}
		if (__instance != Player.m_localPlayer || TransportAuthority.WaitForServer(__instance)) return;
		Finish(__instance);
	}

	internal static void Finish(Player __instance)
	{
		try
		{
			MountTransport.PlaceAfterNativeArrival(__instance);
		}
		catch (Exception arg)
		{
			TransportModule.Log.LogError($"Could not place the mount after arrival: {arg}");
		}
		try
		{
			AllyTransport.CompleteAfterNativeArrival(__instance);
		}
		catch (Exception arg2)
		{
			TransportModule.Log.LogError($"Could not reconcile creatures after portal arrival: {arg2}");
		}
		finally
		{
			MountTransport.EndArrival();
			TransportAuthority.Reset();
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdateAttach")]
internal static class PlayerMountSeatAttachPatch
{
	private static bool Prefix(Player __instance)
	{
		return !MountTransport.HoldsSeat(__instance);
	}
}

[HarmonyPatch(typeof(Player), "UpdateDoodadControls")]
internal static class PlayerMountSeatDoodadPatch
{
	private static bool Prefix(Player __instance)
	{
		return !MountTransport.HoldsSeat(__instance);
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class PlayerMountRemountPatch
{
	private static void Postfix(Player __instance)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			if (!TransportModule.IsEnabled)
			{
				MountTransport.Cancel();
			}
			else
			{
				MountTransport.Tick(__instance);
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "OnDestroy")]
internal static class PlayerMountCleanupPatch
{
	private static void Prefix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			MountTransport.Cancel();
		}
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class PlayerAllyDisplayStalePatch
{
	private static void Postfix(Player __instance)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			if (__instance.IsDead())
			{
				PortalAllyDisplay.Hide();
				PortalEnemyDisplay.Hide();
			}
			else
			{
				PortalAllyDisplay.HideIfStale();
				PortalEnemyDisplay.HideIfStale();
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class PlayerAllyModeHotkeyPatch
{
	private static bool IsTextOrMenuUiActive()
	{
		if (!AllInOne.ConfigActions.ManagerOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Menu.IsVisible() && !InventoryGui.IsVisible() && !Console.IsVisible())
		{
			return TextInput.IsVisible();
		}
		return true;
	}

	private static void Postfix(Player __instance)
	{
		if (__instance != Player.m_localPlayer || __instance.IsDead() || !TransportModule.IsEnabled)
		{
			return;
		}
		AllyModeSwitchDisplay.Tick();

		if (!IsTextOrMenuUiActive())
		{
			if (TransportModule.IsNextAlliesModeHotkeyConfigured && TransportModule.NextAlliesModeHotkey.IsDown())
			{
				TransportModule.CycleAllyMode(1);
			}
			else if (TransportModule.IsPreviousAlliesModeHotkeyConfigured && TransportModule.PreviousAlliesModeHotkey.IsDown())
			{
				TransportModule.CycleAllyMode(-1);
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "OnDeath")]
internal static class PlayerAllyDisplayDeathPatch
{
	private static void Postfix(Player __instance)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			PortalAllyDisplay.Hide();
			PortalEnemyDisplay.Hide();
		}
	}
}

[HarmonyPatch(typeof(TeleportWorld), "Teleport")]
internal static class TeleportWorldCreaturePatch
{
	private static bool Prefix(TeleportWorld __instance, Player player)
	{
		try
		{
			EffectiveCreaturePolicy policy = TransportModule.Policy;
			if (TransportModule.IsEnabled && player != null && player.IsOwner() && policy.ShouldCountEnemiesForPortalBlock && policy.IsEnemyTransitionEnabled(TransportTransitionKind.Portal, TransportModule.BasementsInstalled) && PortalContextReader.TryRead(__instance, out PortalContext context))
			{
				int num = AllyTransport.CountEligibleEnemies(player, context);
				if (policy.ShouldBlockPortalForNearbyEnemies(num))
				{
					PortalEnemyDisplay.ShowVikingsDontRunAlert(player, num);
					TransportModule.LogDiagnostic("Blocked portal transition because an eligible enemy is nearby (Enemies.Mode: VikingsDontRun).");
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			TransportModule.LogDiagnostic("Could not safely evaluate Enemies.Mode; allowing the vanilla portal transition: " + ex.Message);
		}
		PortalTransitionState.BeginNativePortalTransition();
		return true;
	}

	private static void Postfix(TeleportWorld __instance, Player player)
	{
		try
		{
			if (TransportModule.IsEnabled && player.IsTeleporting() && TransportModule.Policy.ShouldCapturePortalTransport(TransportModule.BasementsInstalled))
			{
				if (!PortalContextReader.TryRead(__instance, out PortalContext context))
				{
					TransportModule.LogDiagnostic("Skipped creature portal transport because the source portal prefab or tag could not be read safely.");
				}
				else
				{
					AllyTransport.CaptureEligibleAllies(player, TransportTransitionKind.Portal, context);
				}
			}
		}
		catch (Exception arg)
		{
			TransportModule.Log.LogError($"Could not capture creatures for a portal teleport: {arg}");
		}
		finally
		{
			PortalTransitionState.EndNativePortalTransition();
		}
	}
}

[HarmonyPatch(typeof(TeleportWorldTrigger), "OnTriggerEnter")]
[HarmonyBefore(new string[] { "org.bepinex.plugins.targetportal" })]
internal static class TeleportWorldTriggerMountPatch
{
	[HarmonyPriority(800)]
	private static void Prefix(TeleportWorldTrigger __instance, ref Collider colliderIn)
	{
		try
		{
			Collider riderColliderForMountTouch = MountTransport.GetRiderColliderForMountTouch(__instance, colliderIn, (Player _) => TransportTransitionKind.Portal);
			if (riderColliderForMountTouch != null)
			{
				colliderIn = riderColliderForMountTouch;
			}
		}
		catch (Exception ex)
		{
			TransportModule.LogDiagnostic("Could not forward a mount's portal touch: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(TeleportWorldTrigger), "OnTriggerEnter")]
internal static class TeleportWorldTriggerCreaturePatch
{
	private static void Prefix(TeleportWorldTrigger __instance, Collider colliderIn)
	{
		Player component = colliderIn.GetComponent<Player>();
		if (component != null && __instance.m_teleportWorld != null)
		{
			PortalTransitionState.ObservePortalEntry(__instance.m_teleportWorld, component);
		}
	}
}

[HarmonyPatch(typeof(TeleportWorld), "UpdatePortal")]
internal static class TeleportWorldAllyDisplayPatch
{
	private static void Postfix(TeleportWorld __instance)
	{
		PortalAllyDisplay.UpdateForPortal(__instance);
		PortalEnemyDisplay.UpdateForPortal(__instance);
	}
}

internal static class PortalContextReader
{
	public static bool TryRead(TeleportWorld portal, out PortalContext context)
	{
		context = null;
		try
		{
			if (portal == null || portal.m_nview == null || !portal.m_nview.IsValid())
			{
				return false;
			}
			string prefabName = portal.m_nview.GetPrefabName();
			if (string.IsNullOrWhiteSpace(prefabName))
			{
				return false;
			}
			context = new PortalContext(prefabName, portal.GetTagInfo().text) { Source = portal.m_nview.GetZDO().m_uid };
			return true;
		}
		catch (Exception ex)
		{
			TransportModule.LogDiagnostic("Could not read source portal context: " + ex.Message);
			return false;
		}
	}
}

public static class TeleportCreaturesApi
{
	public const int Version = 1;

	public static bool IsCreatureInTransport(ZDOID creatureId)
	{
		if (TransportModule.IsEnabled && creatureId != ZDOID.None)
		{
			if (!AllyTransport.IsPendingCreature(creatureId))
			{
				return MountTransport.IsPendingMount(creatureId);
			}
			return true;
		}
		return false;
	}
}
