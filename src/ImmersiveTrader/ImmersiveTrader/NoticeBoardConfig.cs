using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using UnityEngine;

namespace ImmersiveTrader;

internal static class NoticeBoardConfig
{
	internal sealed record Part(string Prefab, Vector3 Position, float RotationY, Vector3 Scale, Vector3 Size);

	internal const int FormatVersion = 9;

	private const string FormatMarker = "# format 9";

	private static Dictionary<string, List<Part>>? _biomes;

	private static readonly Dictionary<string, float> _lower = new Dictionary<string, float>();

	private static Vector3 _offset = new Vector3(-0.5f, 0f, 3.6f);

	private static float _rotationY = 180f;

	private static Rect _notes = new Rect(-1.55f, 1.05f, 3.1f, 2f);

	private static Vector2 _headerPosition = new Vector2(0f, 4.13f);

	private static string _headerText = "Board";

	internal const string DefaultTemplate = "# ImmersiveTrader - notice boards next to the traders (template to paste into)\r\n# format 9\r\n#\r\n# Each [Biome] section builds the board of every trader in that biome from vanilla prefabs.\r\n# One line per part:   prefab ; x ; y ; z ; rotY ; scale\r\n#   prefab = a prefab name, or several separated by | (the first one this game knows is used)\r\n#   x, z   = where the CENTRE of the part goes (x = right, z = towards the reader), metres\r\n#   y      = where the BOTTOM of the part goes (0 = standing on the ground at that spot)\r\n#   rotY   = rotation in degrees\r\n#   scale  = 1.2 (whole part) or 1x1.35x1 (width x height x depth of the prefab);\r\n#            a value ending in m is a size in metres: 1x3.4mx1 = exactly 3.4 m tall\r\n# Bushes and small trees round a board are not listed here: they are those of the biome the board stands on.\r\n# The trader's contracts are pinned automatically onto the front of the board inside the\r\n# [Placement] notes area; the header text is written onto the part at the header point.\r\n# A camp can move its board with a board line in ImmersiveTrader-camps.cfg.\r\n# Find prefab names in the game console (F5):   it board prefabs darkwood\r\n# Apply changes: restart the game.\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n[Placement]\r\n# where the board stands in every trader camp: offset ; x ; y ; z ; rotY  (relative to the trader)\r\noffset ; -0.5 ; 0 ; 3.6 ; 180\r\n# notes area on the board face: notes ; centre x ; centre y ; width ; height\r\nnotes  ; 0 ; 2.05 ; 3.1 ; 2.0\r\n# carved header: header ; centre x ; centre y ; text\r\nheader ; 0 ; 4.13 ; Board\r\n\r\n[Meadows]\r\n# posts, two-plank board in a frame, thatch ridge roof, header sign, explorer table 1 m in front\r\nwood_pole2       ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_pole2       ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Black Forest]\r\n# stone base, core-wood posts and vines\r\n# lower ; m = the board stands that much lower: every part with y above 0, the notes and the header\r\nlower ; 0.5\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  0    ; 0    ; -0.05 ; 0 ; 3.0mx0.35mx0.45m\r\nwood_pole_log    ; -1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_pole_log    ;  1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nvines            ;  1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Swamp]\r\n# iron-bound frame from here on, darker roof, swamp overgrowth\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nvines            ;  1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mountains]\r\n# stone feet around log posts standing on the ground (each part follows the ground under it), log beams,\r\n# side braces 1 m further out and 1 m lower, each on its own stone block\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwood_pole_log ; -1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_pole_log ;  1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 0.8  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_log_45|wood_beam_45 ; -3.25 ; -0.6 ; 0 ; 0   ; 1\r\nwood_log_45|wood_beam_45 ;  3.25 ; -0.6 ; 0 ; 180 ; 1\r\nstone_wall_1x1   ; -4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\nstone_wall_1x1   ;  4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Plains]\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mistlands]\r\n# iron-bound wood frame like the Plains board\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Ashlands]\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n";

	internal static string? ServerLayout;

	internal static string FilePath => Path.Combine(Paths.ConfigPath, "ImmersiveTrader-boards.cfg");

	internal static Vector3 Offset
	{
		get
		{
			Load();
			return _offset;
		}
	}

	internal static float RotationY
	{
		get
		{
			Load();
			return _rotationY;
		}
	}

	internal static Rect NotesArea
	{
		get
		{
			Load();
			return _notes;
		}
	}

	internal static Vector2 HeaderPosition
	{
		get
		{
			Load();
			return _headerPosition;
		}
	}

	internal static string HeaderText
	{
		get
		{
			Load();
			return _headerText;
		}
	}

	internal static IReadOnlyList<Part> For(string biome)
	{
		Load();
		if (!_biomes.TryGetValue(Normalize(biome), out List<Part> value))
		{
			return Array.Empty<Part>();
		}
		return value;
	}

	internal static float Lower(string biome)
	{
		Load();
		if (!_lower.TryGetValue(Normalize(biome), out var value))
		{
			return 0f;
		}
		return value;
	}

	internal static void Reload()
	{
		_biomes = null;
	}

	private static string Normalize(string biome)
	{
		return biome.Replace(" ", string.Empty).ToLowerInvariant();
	}

	private static void Load()
	{
		if (_biomes != null)
		{
			return;
		}
		_biomes = new Dictionary<string, List<Part>>();
		_lower.Clear();
		_offset = new Vector3(-0.5f, 0f, 3.6f);
		_rotationY = 180f;
		_notes = new Rect(-1.55f, 1.05f, 3.1f, 2f);
		_headerPosition = new Vector2(0f, 4.13f);
		_headerText = "Board";
		if (ServerLayout != null)
		{
			Parse(ServerLayout.Split('\n'));
			return;
		}
		try
		{
			Directory.CreateDirectory(Paths.ConfigPath);
			if (File.Exists(FilePath) && !File.ReadAllText(FilePath).Contains("# format 9"))
			{
				string text = FilePath + ".old.bak";
				File.Copy(FilePath, text, overwrite: true);
				File.Delete(FilePath);
				WorldCheck.ConfigNote($"Notice board template upgraded to format {9}; previous file kept as {text}.");
			}
			if (!File.Exists(FilePath))
			{
				File.WriteAllText(FilePath, "# ImmersiveTrader - notice boards next to the traders (template to paste into)\r\n# format 9\r\n#\r\n# Each [Biome] section builds the board of every trader in that biome from vanilla prefabs.\r\n# One line per part:   prefab ; x ; y ; z ; rotY ; scale\r\n#   prefab = a prefab name, or several separated by | (the first one this game knows is used)\r\n#   x, z   = where the CENTRE of the part goes (x = right, z = towards the reader), metres\r\n#   y      = where the BOTTOM of the part goes (0 = standing on the ground at that spot)\r\n#   rotY   = rotation in degrees\r\n#   scale  = 1.2 (whole part) or 1x1.35x1 (width x height x depth of the prefab);\r\n#            a value ending in m is a size in metres: 1x3.4mx1 = exactly 3.4 m tall\r\n# Bushes and small trees round a board are not listed here: they are those of the biome the board stands on.\r\n# The trader's contracts are pinned automatically onto the front of the board inside the\r\n# [Placement] notes area; the header text is written onto the part at the header point.\r\n# A camp can move its board with a board line in ImmersiveTrader-camps.cfg.\r\n# Find prefab names in the game console (F5):   it board prefabs darkwood\r\n# Apply changes: restart the game.\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n[Placement]\r\n# where the board stands in every trader camp: offset ; x ; y ; z ; rotY  (relative to the trader)\r\noffset ; -0.5 ; 0 ; 3.6 ; 180\r\n# notes area on the board face: notes ; centre x ; centre y ; width ; height\r\nnotes  ; 0 ; 2.05 ; 3.1 ; 2.0\r\n# carved header: header ; centre x ; centre y ; text\r\nheader ; 0 ; 4.13 ; Board\r\n\r\n[Meadows]\r\n# posts, two-plank board in a frame, thatch ridge roof, header sign, explorer table 1 m in front\r\nwood_pole2       ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_pole2       ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Black Forest]\r\n# stone base, core-wood posts and vines\r\n# lower ; m = the board stands that much lower: every part with y above 0, the notes and the header\r\nlower ; 0.5\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  0    ; 0    ; -0.05 ; 0 ; 3.0mx0.35mx0.45m\r\nwood_pole_log    ; -1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_pole_log    ;  1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nvines            ;  1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Swamp]\r\n# iron-bound frame from here on, darker roof, swamp overgrowth\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nvines            ;  1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mountains]\r\n# stone feet around log posts standing on the ground (each part follows the ground under it), log beams,\r\n# side braces 1 m further out and 1 m lower, each on its own stone block\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwood_pole_log ; -1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_pole_log ;  1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 0.8  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_log_45|wood_beam_45 ; -3.25 ; -0.6 ; 0 ; 0   ; 1\r\nwood_log_45|wood_beam_45 ;  3.25 ; -0.6 ; 0 ; 180 ; 1\r\nstone_wall_1x1   ; -4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\nstone_wall_1x1   ;  4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Plains]\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mistlands]\r\n# iron-bound wood frame like the Plains board\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Ashlands]\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n");
			}
			Parse(File.ReadAllLines(FilePath));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Notice board template could not be read (" + FilePath + "): " + ex.Message);
			_biomes.Clear();
			Parse("# ImmersiveTrader - notice boards next to the traders (template to paste into)\r\n# format 9\r\n#\r\n# Each [Biome] section builds the board of every trader in that biome from vanilla prefabs.\r\n# One line per part:   prefab ; x ; y ; z ; rotY ; scale\r\n#   prefab = a prefab name, or several separated by | (the first one this game knows is used)\r\n#   x, z   = where the CENTRE of the part goes (x = right, z = towards the reader), metres\r\n#   y      = where the BOTTOM of the part goes (0 = standing on the ground at that spot)\r\n#   rotY   = rotation in degrees\r\n#   scale  = 1.2 (whole part) or 1x1.35x1 (width x height x depth of the prefab);\r\n#            a value ending in m is a size in metres: 1x3.4mx1 = exactly 3.4 m tall\r\n# Bushes and small trees round a board are not listed here: they are those of the biome the board stands on.\r\n# The trader's contracts are pinned automatically onto the front of the board inside the\r\n# [Placement] notes area; the header text is written onto the part at the header point.\r\n# A camp can move its board with a board line in ImmersiveTrader-camps.cfg.\r\n# Find prefab names in the game console (F5):   it board prefabs darkwood\r\n# Apply changes: restart the game.\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n[Placement]\r\n# where the board stands in every trader camp: offset ; x ; y ; z ; rotY  (relative to the trader)\r\noffset ; -0.5 ; 0 ; 3.6 ; 180\r\n# notes area on the board face: notes ; centre x ; centre y ; width ; height\r\nnotes  ; 0 ; 2.05 ; 3.1 ; 2.0\r\n# carved header: header ; centre x ; centre y ; text\r\nheader ; 0 ; 4.13 ; Board\r\n\r\n[Meadows]\r\n# posts, two-plank board in a frame, thatch ridge roof, header sign, explorer table 1 m in front\r\nwood_pole2       ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_pole2       ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Black Forest]\r\n# stone base, core-wood posts and vines\r\n# lower ; m = the board stands that much lower: every part with y above 0, the notes and the header\r\nlower ; 0.5\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  0    ; 0    ; -0.05 ; 0 ; 3.0mx0.35mx0.45m\r\nwood_pole_log    ; -1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_pole_log    ;  1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nvines            ;  1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Swamp]\r\n# iron-bound frame from here on, darker roof, swamp overgrowth\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nvines            ;  1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mountains]\r\n# stone feet around log posts standing on the ground (each part follows the ground under it), log beams,\r\n# side braces 1 m further out and 1 m lower, each on its own stone block\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwood_pole_log ; -1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_pole_log ;  1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 0.8  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_log_45|wood_beam_45 ; -3.25 ; -0.6 ; 0 ; 0   ; 1\r\nwood_log_45|wood_beam_45 ;  3.25 ; -0.6 ; 0 ; 180 ; 1\r\nstone_wall_1x1   ; -4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\nstone_wall_1x1   ;  4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Plains]\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mistlands]\r\n# iron-bound wood frame like the Plains board\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Ashlands]\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n".Split('\n'));
		}
	}

	private static void Parse(IEnumerable<string> lines)
	{
		string text = string.Empty;
		int num = 0;
		foreach (string line in lines)
		{
			num++;
			string text2 = line;
			int num2 = text2.IndexOf('#');
			if (num2 >= 0)
			{
				text2 = text2.Substring(0, num2);
			}
			text2 = text2.Trim();
			if (text2.Length == 0)
			{
				continue;
			}
			if (text2.StartsWith("[") && text2.EndsWith("]"))
			{
				text = Normalize(text2.Substring(1, text2.Length - 2));
				continue;
			}
			string[] array = text2.Split(';');
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = array[i].Trim();
			}
			if (text == "placement")
			{
				float value5;
				float value6;
				float value7;
				float value8;
				float value9;
				float value10;
				if (array.Length >= 5 && array[0].Equals("offset", StringComparison.OrdinalIgnoreCase) && TryF(array[1], out var value) && TryF(array[2], out var value2) && TryF(array[3], out var value3) && TryF(array[4], out var value4))
				{
					_offset = new Vector3(value, value2, value3);
					_rotationY = value4;
				}
				else if (array.Length >= 5 && array[0].Equals("notes", StringComparison.OrdinalIgnoreCase) && TryF(array[1], out value5) && TryF(array[2], out value6) && TryF(array[3], out value7) && TryF(array[4], out value8) && value7 > 0f && value8 > 0f)
				{
					_notes = new Rect(value5 - value7 * 0.5f, value6 - value8 * 0.5f, value7, value8);
				}
				else if (array.Length >= 4 && array[0].Equals("header", StringComparison.OrdinalIgnoreCase) && TryF(array[1], out value9) && TryF(array[2], out value10))
				{
					_headerPosition = new Vector2(value9, value10);
					_headerText = array[3];
				}
				else
				{
					Plugin.Log.LogWarning($"Notice board template line {num}: expected 'offset ; x ; y ; z ; rotY', 'notes ; x ; y ; width ; height' or 'header ; x ; y ; text'.");
				}
			}
			else
			{
				if (text.Length == 0)
				{
					continue;
				}
				if (array.Length == 2 && array[0].Equals("lower", StringComparison.OrdinalIgnoreCase) && TryF(array[1], out var value11))
				{
					_lower[text] = value11;
					continue;
				}
				if (array.Length < 5 || !TryF(array[1], out var value12) || !TryF(array[2], out var value13) || !TryF(array[3], out var value14) || !TryF(array[4], out var value15))
				{
					Plugin.Log.LogWarning($"Notice board template line {num}: expected 'prefab ; x ; y ; z ; rotY [; scale]'.");
					continue;
				}
				Vector3 scale = Vector3.one;
				Vector3 size = Vector3.zero;
				if (array.Length >= 6 && !TryScale(array[5], out scale, out size))
				{
					Plugin.Log.LogWarning($"Notice board template line {num}: scale must be '1.2' or '1x1.35x1'; using 1.");
					scale = Vector3.one;
					size = Vector3.zero;
				}
				if (!_biomes.TryGetValue(text, out List<Part> value16))
				{
					value16 = (_biomes[text] = new List<Part>());
				}
				value16.Add(new Part(array[0], new Vector3(value12, value13, value14), value15, scale, size));
			}
		}
	}

	private static bool TryScale(string s, out Vector3 scale, out Vector3 size)
	{
		scale = Vector3.one;
		size = Vector3.zero;
		string[] array = s.ToLowerInvariant().Split('x', '*');
		if (array.Length == 1)
		{
			if (!TryAxis(array[0], out var value, out var metres))
			{
				return false;
			}
			if (metres)
			{
				return false;
			}
			scale = new Vector3(value, value, value);
			return true;
		}
		if (array.Length != 3)
		{
			return false;
		}
		for (int i = 0; i < 3; i++)
		{
			if (!TryAxis(array[i], out var value2, out var metres2))
			{
				return false;
			}
			if (metres2)
			{
				size[i] = value2;
			}
			else
			{
				scale[i] = value2;
			}
		}
		return true;
	}

	private static bool TryAxis(string s, out float value, out bool metres)
	{
		s = s.Trim();
		metres = s.EndsWith("m");
		if (metres)
		{
			s = s.Substring(0, s.Length - 1);
		}
		if (TryF(s, out value))
		{
			return value > 0f;
		}
		return false;
	}

	private static bool TryF(string s, out float value)
	{
		return float.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}
}
