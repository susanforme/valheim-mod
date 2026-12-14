// Adapted from SpikeHimself/XPortal 1.2.26. Portal configuration remains a gameplay dialog.
using System;
using System.Collections.Generic;
using System.IO;
using AllInOne.Portals;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class PortalDomain
{
	private const string Section = "PortalList - General";
	private static readonly string Group = Loc.T("PortalListModule.Portal_destinations");
	private static ConfigEntry<bool> enabled, disablePing, doubleCost;
	internal static ConfigEntry<bool> HideDistance, Colour;
	private static ConfigEntry<string> defaultPortal;
	private static readonly Dictionary<Piece.Requirement, int> Costs = new();
	private static Piece appliedRecipe;
	private static ZNet session;
	private static bool active;

	internal static bool IsOpen => PortalDialog.IsOpen;
	internal static bool Enabled => enabled?.Value == true && Settings.Ready;
	internal static bool CanPing => Enabled && !disablePing.Value && !Game.m_noMap &&
		ZoneSystem.instance && !ZoneSystem.instance.GetGlobalKey("nomap");

	internal static void Bind()
	{
		enabled = Settings.Module(Section, "Enabled", true, Group, Loc.T("PortalListModule.Enabled"),
			Loc.T("config.PortalListModule.Enabled.help"));
		disablePing = Settings.Module(Section, "PingMapDisabled", false, Group, Loc.T("PortalListModule.Ping_Map_Disabled"),
			Loc.T("config.PortalListModule.PingMapDisabled.help"));
		doubleCost = Settings.Module(Section, "DoublePortalCosts", false, Group, Loc.T("PortalListModule.Double_Portal_Costs"),
			Loc.T("config.PortalListModule.DoublePortalCosts.help"));
		HideDistance = Settings.Module(Section, "HidePortalDistance", false, Group, Loc.T("PortalListModule.Hide_Portal_Distance"),
			Loc.T("config.PortalListModule.HidePortalDistance.help"), local: true);
		Colour = Settings.Module(Section, "DisplayPortalColour", false, Group, Loc.T("PortalListModule.Display_Portal_Colour"),
			Loc.T("config.PortalListModule.DisplayPortalColour.help"), local: true);
		defaultPortal = Settings.Module(Section, "DefaultPortal", "", Group, Loc.T("PortalListModule.Default_Portal"),
			Loc.T("config.PortalListModule.DefaultPortal.help"), local: true);
	}

	// The old preference was a position truncated to whole metres, shared across worlds.
	// Import it only when an actual matching portal exists. Never write the old file.
	internal static void ImportDefault(IEnumerable<Destination> entries)
	{
		if (Settings.Dedicated || defaultPortal.Value.Length != 0 || !ZNet.instance) return;
		string path = Path.Combine(Path.GetDirectoryName(Settings.File.ConfigFilePath), "yay.spikehimself.xportal.cfg");
		try
		{
			if (!File.Exists(path)) return;
			foreach (string line in File.ReadLines(path))
			{
				string[] pair = line.Split(new[] { '=' }, 2);
				if (pair.Length != 2 || pair[0].Trim() != "DefaultPortal") continue;
				var old = (Vector3)TomlTypeConverter.ConvertToValue(pair[1].Trim(), typeof(Vector3));
				if (old != Vector3.zero)
					foreach (var entry in entries)
						if (Position(old) == Position(entry.Position)) { SetDefault(entry, true); return; }
				break;
			}
		}
		catch (Exception error) { AllInOnePlugin.Log.LogWarning("Default portal import failed: " + error.Message); }
	}

	private static string Position(Vector3 p) => $"{(int)p.x},{(int)p.y},{(int)p.z}";
	private static string Key(Destination entry) => ZNet.instance.GetWorldUID() + "/" + Position(entry.Position);
	internal static bool IsDefault(Destination entry) => ZNet.instance && defaultPortal.Value == Key(entry);

	internal static void SetDefault(Destination entry, bool value)
	{
		if (value) defaultPortal.Value = Key(entry);
		else if (IsDefault(entry)) defaultPortal.Value = "-";
	}

	internal static void Tick()
	{
		if (!PeerSession.Current)
		{
			if (!ReferenceEquals(session, null)) Shutdown();
			return;
		}
		if (!ReferenceEquals(session, ZNet.instance))
		{
			Shutdown();
			session = ZNet.instance;
		}
		PortalMapNetwork.Poll();
		// Choosing on the map and editing portal links have independent switches.
		if (!Settings.Dedicated && Settings.Ready) PortalMap.Poll();
		if (!Enabled || ZDOMan.instance == null || !Game.instance || !ZNetScene.instance)
		{
			if (active) ResetWorld();
			return;
		}
		active = true;
		UpdateCost();
		PortalDirectory.Tick();
		if (!Settings.Dedicated) PortalDialog.Input();
	}

	private static void UpdateCost()
	{
		if (!doubleCost.Value) { ResetCost(); return; }
		if (appliedRecipe) return;
		var prefab = ZNetScene.instance.GetPrefab("portal_wood");
		if (!prefab || !prefab.TryGetComponent(out Piece piece) || piece.m_resources == null) return;
		appliedRecipe = piece;
		foreach (var item in piece.m_resources)
		{
			if (item == null || Costs.ContainsKey(item)) continue;
			Costs.Add(item, item.m_amount);
			item.m_amount *= 2;
		}
	}

	private static void ResetCost()
	{
		if (Costs.Count == 0) return;
		foreach (var pair in Costs)
			if (pair.Key.m_amount == pair.Value * 2) pair.Key.m_amount = pair.Value;
		Costs.Clear();
		appliedRecipe = null;
	}

	internal static void Draw()
	{
		PortalMap.Draw();
		PortalDialog.Draw();
	}

	internal static void Shutdown()
	{
		session = null;
		PortalMapNetwork.Reset();
		if (!Settings.Dedicated)
		{
			PortalMap.ResetSession();
			PlayerListWindow.Reset();
		}
		ResetWorld();
	}

	private static void ResetWorld()
	{
		active = false;
		PortalDirectory.Reset();
		ResetCost();
	}
}
