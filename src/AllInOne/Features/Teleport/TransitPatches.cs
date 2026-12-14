// Adapted from OdinPlus QuickTeleport 2.0.9 (elg). See Modules.md.
using System;
using HarmonyLib;
using QuickTeleport.Teleport;
using UnityEngine;

namespace QuickTeleport.Patches
{
	[HarmonyPatch(typeof(Hud), "GetFadeDuration")]
	internal static class HudGetFadeDurationPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, ref float __result)
		{
			if (QuickTeleportPlugin.IsEnabled() && !(Hud.instance == null) && !(Hud.instance.m_loadingScreen == null))
			{
				bool screenIsStillBlack = Hud.instance.m_loadingScreen.alpha > 0.001f;
				if (TeleportTracker.TryGetFadeDuration(player, screenIsStillBlack, out var duration))
				{
					__result = duration;
				}
			}
		}
	}
	[HarmonyPatch(typeof(Minimap), "DebugTeleport")]
	internal static class MinimapDebugTeleportPatch
	{
		[HarmonyPrefix]
		private static void Prefix(out IDisposable __state)
		{
			__state = ExcludedTeleportContext.BeginMapDebugTeleport();
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(IDisposable? __state, Exception? __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}
	[HarmonyPatch(typeof(Player), "TeleportTo")]
	internal static class PlayerTeleportToPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, bool distantTeleport, bool __result)
		{
			if (__result && !(Player.m_localPlayer != __instance) && QuickTeleportPlugin.IsProfileEnabled(distantTeleport))
			{
				string activeReason = ExcludedTeleportContext.ActiveReason;
				if (activeReason != null)
				{
					QuickTeleportPlugin.LogExcludedTeleport(activeReason);
				}
				else
				{
					TeleportTracker.Start(__instance, QuickTeleportPlugin.GetProfile(distantTeleport));
				}
			}
		}
	}
	[HarmonyPatch(typeof(Character), "RPC_TeleportTo")]
	internal static class PlayerRpcTeleportToPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance, out IDisposable? __state)
		{
			__state = ((__instance is Player) ? ExcludedTeleportContext.BeginRoutedTeleport() : null);
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(IDisposable? __state, Exception? __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}
	[HarmonyPatch(typeof(Player), "UpdateTeleport")]
	internal static class PlayerUpdateTeleportPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, ref float dt)
		{
			if (!QuickTeleportPlugin.IsEnabled())
			{
				TeleportTracker.CancelFor(__instance);
				return;
			}
			TeleportSession teleportSession = TeleportTracker.CurrentFor(__instance);
			if (teleportSession == null || !__instance.m_teleporting)
			{
				return;
			}
			try
			{
				TeleportTracker.Updating = teleportSession;
				__instance.m_teleportTimer = teleportSession.Policy.Advance(dt, IsScreenBlack());
				dt = 0f;
			}
			catch (Exception exception)
			{
				TeleportTracker.CancelFor(__instance);
				QuickTeleportPlugin.LogPatchError("teleport timing", exception);
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			TeleportSession updating = TeleportTracker.Updating;
			TeleportTracker.Updating = null;
			if (updating == null || updating.Player != __instance)
			{
				return;
			}
			try
			{
				if (updating.Policy.MoveRequested && !updating.Policy.PlayerMoved)
				{
					updating.Policy.MarkPlayerMoved();
					if (updating.Policy.Profile.IsPortal)
					{
						AnnouncePortalArrival(__instance, updating);
					}
				}
				if (!__instance.m_teleporting)
				{
					QuickTeleportPlugin.LogCompletion(updating);
					TeleportTracker.Complete(updating);
				}
			}
			catch (Exception exception)
			{
				TeleportTracker.CancelFor(__instance);
				QuickTeleportPlugin.LogPatchError("arrival update", exception);
			}
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(Exception? __exception)
		{
			TeleportTracker.Updating = null;
			return __exception;
		}

		private static bool IsScreenBlack()
		{
			if (Hud.instance == null || Hud.instance.m_loadingScreen == null)
			{
				return true;
			}
			return Hud.instance.m_loadingScreen.alpha >= 0.999f;
		}

		private static void AnnouncePortalArrival(Player player, TeleportSession session)
		{
			if (!session.PositionAnnounced)
			{
				ZDO zDO = ((Character)player).m_nview?.GetZDO();
				ZNet instance = ZNet.instance;
				if (zDO != null && !(instance == null))
				{
					Vector3 position = player.transform.position;
					zDO.SetPosition(position);
					instance.SetReferencePosition(position);
					instance.m_periodicSendTimer = 2f;
					session.PositionAnnounced = true;
				}
			}
		}
	}
	[HarmonyPatch(typeof(Terminal), "TryRunCommand")]
	internal static class TerminalQuickTeleportPatch
	{
		[HarmonyPrefix]
		private static void Prefix(string __0, out IDisposable __state)
		{
			__state = ExcludedTeleportContext.BeginConsoleCommand(__0);
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(IDisposable? __state, Exception? __exception)
		{
			__state?.Dispose();
			return __exception;
		}
	}
	[HarmonyPatch(typeof(ZNetScene), "IsAreaReady")]
	internal static class ZNetSceneIsAreaReadyPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(ZNetScene __instance, Vector3 point, ref bool __result)
		{
			TeleportSession updating = TeleportTracker.Updating;
			if (updating == null || !QuickTeleportPlugin.IsEnabled())
			{
				return true;
			}
			if (!updating.Policy.PlayerMoved)
			{
				__result = false;
				return false;
			}
			switch (updating.Policy.Profile.ArrivalSafety)
			{
			case ArrivalSafety.Immediate:
				__result = true;
				return false;
			case ArrivalSafety.TerrainOnly:
			{
				if (ZoneSystem.instance == null)
				{
					__result = false;
					return false;
				}
				Vector2s zone = ZoneSystem.GetZone(point);
				__result = ZoneSystem.instance.IsZoneLoaded(zone);
				return false;
			}
			default:
				return true;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(ZNetScene __instance, ref bool __result)
		{
			TeleportSession updating = TeleportTracker.Updating;
			if (updating != null && updating.Policy.PlayerMoved && QuickTeleportPlugin.IsEnabled())
			{
				DestinationState? destinationState = null;
				if (__result && updating.Policy.Profile.ArrivalSafety == ArrivalSafety.FullWorld)
				{
					destinationState = DestinationStateFactory.FromObjects(__instance.m_tempCurrentObjects);
				}
				__result = updating.Policy.CanComplete(__result, destinationState);
			}
		}
	}
}

namespace QuickTeleport.Patches
{
	[HarmonyPatch(typeof(ZNet), "Shutdown")]
	internal static class ResetOnDisconnect
	{
		private static void Prefix() => TeleportTracker.Reset();
	}
}
