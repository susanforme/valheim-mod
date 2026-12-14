// Adapted from OdinPlus QuickTeleport 2.0.9 (elg). See Modules.md.
using System;
using AllInOne;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using QuickTeleport.Teleport;

namespace QuickTeleport
{
	internal static class QuickTeleportPlugin
	{
		private static ConfigEntry<bool>? _enableQuickTeleport;

		private static ConfigEntry<bool>? _enableTeleportDiagnostics;

		private static ConfigEntry<bool>? _enableFasterPortals;

		private static ConfigEntry<float>? _portalFadeTime;

		private static ConfigEntry<float>? _portalLoadSafetyDelay;

		private static ConfigEntry<bool>? _enableFasterDungeons;

		private static ConfigEntry<float>? _dungeonFadeTime;

		private static ConfigEntry<float>? _dungeonLoadSafetyDelay;

		private static ConfigEntry<ArrivalSafety>? _arrivalSafety;

		private static ManualLogSource Log => AllInOnePlugin.Log;
		internal static bool DiagnosticsEnabled => _enableTeleportDiagnostics?.Value ?? false;

		internal static void Bind()
		{
			const string general = "Transit - General";
			const string portals = "Transit - Portals";
			const string dungeons = "Transit - Dungeons";
			string group = Loc.T("FastTeleport.QuickTeleport");
			var seconds = new AcceptableValueRange<float>(0f, 2f);
			_enableQuickTeleport = AllInOne.Settings.Module(general, "Enable Quick Teleport", true, group, Loc.T("FastTeleport.Enable_Quick_Teleport"), Loc.T("config.FastTeleport.Enable_Quick_Teleport.help"));
			_enableTeleportDiagnostics = AllInOne.Settings.Module(general, "Enable Teleport Diagnostics", false, group, Loc.T("FastTeleport.Enable_Teleport_Diagnostics"), Loc.T("config.FastTeleport.Enable_Teleport_Diagnostics.help"), local: true);
			_enableFasterPortals = AllInOne.Settings.Module(portals, "Enable Faster Portals", true, group, Loc.T("FastTeleport.Enable_Faster_Portals"), Loc.T("config.FastTeleport.Enable_Faster_Portals.help"));
			_portalFadeTime = AllInOne.Settings.Module(portals, "Portal Fade Time", 0.2f, group, Loc.T("FastTeleport.Portal_Fade_Time"), Loc.T("config.FastTeleport.Portal_Fade_Time.help"), range: seconds);
			_portalLoadSafetyDelay = AllInOne.Settings.Module(portals, "Portal Load Safety Delay", 0.5f, group, Loc.T("FastTeleport.Portal_Load_Safety_Delay"), Loc.T("config.FastTeleport.Portal_Load_Safety_Delay.help"), range: seconds);
			_enableFasterDungeons = AllInOne.Settings.Module(dungeons, "Enable Faster Dungeons", true, group, Loc.T("FastTeleport.Enable_Faster_Dungeons"), Loc.T("config.FastTeleport.Enable_Faster_Dungeons.help"));
			_dungeonFadeTime = AllInOne.Settings.Module(dungeons, "Dungeon Fade Time", 0.2f, group, Loc.T("FastTeleport.Dungeon_Fade_Time"), Loc.T("config.FastTeleport.Dungeon_Fade_Time.help"), range: seconds);
			_dungeonLoadSafetyDelay = AllInOne.Settings.Module(dungeons, "Dungeon Load Safety Delay", 0f, group, Loc.T("FastTeleport.Dungeon_Load_Safety_Delay"), Loc.T("config.FastTeleport.Dungeon_Load_Safety_Delay.help"), range: seconds);
			_arrivalSafety = AllInOne.Settings.Module("Transit - Safety", "Arrival Safety", ArrivalSafety.FullWorld, group, Loc.T("FastTeleport.Arrival_Safety"), Loc.T("config.FastTeleport.Arrival_Safety.help"));
		}

		internal static bool IsEnabled()
		{
			return AllInOne.Settings.Ready && _enableQuickTeleport?.Value == true;
		}

		internal static bool IsProfileEnabled(bool distantTeleport)
		{
			return TeleportEligibility.IsEnabled(IsEnabled(), (!distantTeleport) ? (_enableFasterDungeons?.Value ?? false) : (_enableFasterPortals?.Value ?? false));
		}

		internal static TeleportProfile GetProfile(bool distantTeleport)
		{
			if (!distantTeleport)
			{
				return new TeleportProfile(isPortal: false, _dungeonFadeTime?.Value ?? 0.2f, _dungeonLoadSafetyDelay?.Value ?? 0f, _arrivalSafety?.Value ?? ArrivalSafety.FullWorld);
			}
			return new TeleportProfile(isPortal: true, _portalFadeTime?.Value ?? 0.2f, _portalLoadSafetyDelay?.Value ?? 0.5f, _arrivalSafety?.Value ?? ArrivalSafety.FullWorld);
		}

		internal static void LogCompletion(TeleportSession session)
		{
			if (DiagnosticsEnabled)
			{
				TeleportPolicy policy = session.Policy;
				string text = (policy.Profile.IsPortal ? "portal" : "dungeon");
				string text2 = (policy.UsedVanillaFallback ? ", native-window fallback" : string.Empty);
				string text3 = ((policy.FirstReadyAt < 0f) ? string.Empty : $", first-ready={policy.FirstReadyAt:0.000}s, stable-from={policy.StableSince:0.000}s, membership-changes={policy.DestinationMembershipChanges}, revision-changes={policy.DestinationRevisionChanges}, readiness-losses={policy.ReadinessLosses}");
				Log.LogInfo($"QuickTeleport {text} completed after {policy.Elapsed:0.000}s; safety={policy.Profile.ArrivalSafety}, delay={policy.Profile.LoadSafetyDelay:0.000}s{text3}{text2}.");
			}
		}

		internal static void LogExcludedTeleport(string reason)
		{
			if (DiagnosticsEnabled)
			{
				Log.LogInfo("QuickTeleport left a " + reason + " teleport to Valheim's normal timing.");
			}
		}

		internal static void LogPatchError(string operation, Exception exception)
		{
			Log.LogError($"QuickTeleport {operation} failed; allowing Valheim's normal behavior. {exception}");
		}

		internal static void CheckConflicts()
		{
			string[] array = new string[2] { "GemHunter1.FastTeleport", "muindor.QuickTeleport" };
			foreach (string text in array)
			{
				if (Chainloader.PluginInfos.TryGetValue(text, out var value))
				{
					Log.LogError($"Incompatible mod detected: {value.Metadata.Name} ({value.Metadata.Version}), GUID: {text}.\n" + "This mod conflicts with QuickTeleport's teleport timing patches.\nTo avoid issues, uninstall the detected mod.");
				}
			}
		}

	}
}
