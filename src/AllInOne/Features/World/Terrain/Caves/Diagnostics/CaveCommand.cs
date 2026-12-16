using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Diagnostics;

internal static class CaveCommand
{
	private static readonly string[] Commands =
	{
		"carve", "fill", "raise", "flatten", "smooth", "restore", "remesh", "meshinfo", "holes",
		"show", "weather", "admin", "preview", "compat", "info"
	};

	private static Terminal.ConsoleCommand commandEntry;

	internal static void Register()
	{
		string help = Loc.T("cave.command.help", string.Join("|", Commands));
		if (commandEntry == null)
			commandEntry = new Terminal.ConsoleCommand("hearthbelow", help, Run, false, false, false, false, false, false,
				() => Commands.ToList());
		else commandEntry.Description = help;
	}

	private static void Run(Terminal.ConsoleEventArgs args)
	{
		var player = Player.m_localPlayer;
		void Print(string message) => args.Context?.AddString(message);
		if (!player || !ZNet.instance || !Settings.Ready || ZNet.instance.HaveStopped)
		{
			Print(Loc.T("cave.command.world"));
			return;
		}
		var command = args.Args.Length > 1 ? args.Args[1].ToLowerInvariant() : "info";
		var position = player.transform.position;
		var map = Heightmap.FindHeightmap(position);
		string argument = args.Args.Length > 2 ? args.Args[2].ToLowerInvariant() : null;
		switch (command)
		{
			case "carve": case "fill": case "raise": case "flatten": case "smooth": case "restore":
				Edit(command, argument, map, position, Print);
				break;
			case "remesh":
				var zone = map ? VoxelWorld.GetZone(map) : null;
				zone?.ForceRemeshAll();
				Print(Loc.T(zone == null ? "cave.command.noZone" : "cave.command.remeshed"));
				break;
			case "meshinfo":
				foreach (string line in TerrainReport.Meshes(map)) Print(line);
				break;
			case "compat":
				foreach (string line in TerrainReport.PatchesAt(position)) Print(line);
				break;
			case "admin":
				var admins = ZNet.instance.GetAdminList();
				Print(Loc.T("cave.command.admin", IsAdmin(), ZNet.instance.IsServer(), ZNet.instance.LocalPlayerIsAdminOrHost(),
					UserInfo.GetLocalUser().UserId, admins?.Count ?? 0));
				if (admins != null) foreach (var entry in admins) Print(entry);
				break;
			case "preview":
				Print(DigHud.Describe());
				break;
			case "weather":
				var lines = new List<string>();
				CaveShelter.Report(lines);
				foreach (var line in lines) Print(line);
				break;
			case "holes":
				if (Radius(argument, .001f, out var tolerance)) TerrainReport.Seams(position, tolerance, Print);
				else Print(Loc.T("cave.command.radius"));
				break;
			case "show":
				argument ??= "all";
				if (argument is not ("all" or "voxel" or "vanilla" or "lod"))
				{
					Print(Loc.T("cave.command.showUsage"));
					break;
				}
				VoxelWorld.SetDebugView(argument, position, 300f);
				Print(argument == "all" ? Loc.T("cave.command.normal") : Loc.T("cave.command.only", argument));
				break;
			default:
				Print(VoxelWorld.GetInfo(position));
				break;
		}
	}

	private static bool IsAdmin() => CaveSettings.LocalPlayerIsAdmin || ZNet.instance.LocalPlayerIsAdminOrHost() ||
		ZNet.instance.GetAdminList()?.Contains(UserInfo.GetLocalUser().UserId.m_userID) == true;

	private static bool Radius(string argument, float fallback, out float value)
	{
		value = fallback;
		return argument == null || float.TryParse(argument, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
			&& WorldRange.Finite(value) && value > 0;
	}

	private static void Edit(string command, string argument, Heightmap map, Vector3 position, Action<string> print)
	{
		if (!IsAdmin()) { print(Loc.T("cave.command.denied", command)); return; }
		if (!CaveSettings.DiggingEnabled) { print(Loc.T("cave.command.off")); return; }
		// A malformed radius must never become a whole-zone restore.
		if (!Radius(argument, DigSettings.Radius, out var radius)) { print(Loc.T("cave.command.radius")); return; }
		using var admin = VoxelWorld.ConsoleOps();
		if (command == "restore" && argument == null)
		{
			if (!map) { print(Loc.T("cave.command.noMap")); return; }
			VoxelWorld.RequestClear(map);
			print(Loc.T("cave.command.clear"));
			return;
		}
		var camera = GameCamera.instance;
		if (camera && Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 100f, Layers.Terrain))
			position = hit.point;
		else if (command != "restore") { print(Loc.T("cave.command.aim")); return; }
		if (command == "restore")
		{
			radius = Mathf.Clamp(radius, .5f, 64f);
			print(Loc.T("cave.command.restore", VoxelWorld.RestoreAt(position, radius), radius, position));
			return;
		}
		radius = Mathf.Clamp(radius, .25f, 6f);
		bool sent = command switch
		{
			"fill" => VoxelWorld.FillAt(position, radius),
			"raise" => VoxelWorld.RaiseAt(position, radius, 1f, 3f),
			"flatten" => VoxelWorld.FlattenAt(position, radius),
			"smooth" => VoxelWorld.SmoothAt(position, radius),
			_ => VoxelWorld.CarveAt(position, radius)
		};
		print(sent ? Loc.T("cave.command.edit", command, radius, position) : Loc.T("cave.command.failed", command));
	}
}
