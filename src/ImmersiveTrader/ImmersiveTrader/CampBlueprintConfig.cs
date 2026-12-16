using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampBlueprintConfig
{
	internal sealed record Building(string TraderId, string Blueprint, Vector2 Offset, float RotationY, float LevelMargin, bool AutoPosition = false, bool FaceWater = false)
	{
		internal bool Levels => LevelMargin >= 0f;

		internal float? BaseY { get; init; }

		internal float Crop { get; init; }

		internal Vector2? Entrance { get; init; }

		internal Vector2? EntranceOut { get; init; }

		internal float Step { get; init; } = 3f;

		internal float Side { get; init; }

		internal float FloorHint { get; init; }

		internal Vector2? BoardOffset { get; init; }

		internal float? Cut { get; init; }

		internal IReadOnlyList<Vector4> Exclude { get; init; } = Array.Empty<Vector4>();

		internal bool Foundation { get; init; }

		internal IReadOnlyList<Bounds> Remove { get; init; } = Array.Empty<Bounds>();

		internal bool Settle { get; init; }

		internal bool PavedPaths { get; init; }

		internal bool Greenery { get; init; }

		internal bool NoNature { get; init; }

		internal string? Fence { get; init; }

		internal BlueprintLibrary.Blueprint? Load(out string error)
		{
			BlueprintLibrary.Blueprint blueprint = BlueprintLibrary.Load(Blueprint, out error, new BlueprintLibrary.Options(BaseY, Crop, Cut, Exclude, Foundation, Remove, Settle, NoNature || !PavedPaths));
			if (blueprint != null && !string.IsNullOrEmpty(Fence))
			{
				blueprint = CampLayout.WithFence(this, blueprint, Fence);
			}
			if (blueprint != null && Greenery)
			{
				blueprint = CampLayout.WithGreenery(this, blueprint);
			}
			List<Decor> list = ((blueprint == null) ? new List<Decor>() : (from d in DecorFor(TraderId)
				where !BlueprintLibrary.OnBuilding(blueprint, d.Position.x, d.Position.y)
				select d).ToList());
			if (blueprint != null && PavedPaths)
			{
				TraderSpot traderSpot = TraderFor(TraderId);
				Vector3 squareFile = ((traderSpot?.Mode == "file") ? new Vector3(traderSpot.Offset.x, 0f, traderSpot.Offset.y) : blueprint.Origin);
				List<BlueprintLibrary.Piece> list2 = new List<BlueprintLibrary.Piece>();
				int num = 0;
				foreach (var item3 in BlueprintLibrary.VillagePaths(blueprint, squareFile))
				{
					Vector3 item = item3.A;
					Vector3 item2 = item3.B;
					Vector3 vector = new Vector3(item2.x - item.x, 0f, item2.z - item.z);
					float magnitude = vector.magnitude;
					if (magnitude < 8f)
					{
						continue;
					}
					Vector3 vector2 = vector / magnitude;
					Vector3 vector3 = Vector3.Cross(Vector3.up, vector2);
					float num2 = 7f;
					while (num2 < magnitude - 4f)
					{
						Vector3 vector4 = item + vector2 * num2 + vector3 * ((num % 2 == 0) ? 2.2f : (-2.2f));
						if (!BlueprintLibrary.OnBuilding(blueprint, vector4.x, vector4.z))
						{
							list2.Add(new BlueprintLibrary.Piece("piece_dvergr_lantern_pole", Quaternion.LookRotation(-vector3 * ((num % 2 == 0) ? 1f : (-1f))), new Vector3(vector4.x, blueprint.Origin.y, vector4.z), Vector3.one));
						}
						num2 += 14f;
						num++;
					}
				}
				if (list2.Count > 0)
				{
					blueprint = BlueprintLibrary.WithPieces(blueprint, "@lamps" + list2.Count, list2);
				}
			}
			if (blueprint != null && list.Count > 0)
			{
				blueprint = BlueprintLibrary.WithPieces(blueprint, "@decor" + string.Join("_", list.Select((Decor d) => $"{d.Prefab}{d.Position.x:0.#}{d.Position.y:0.#}")).GetStableHashCode(), list.Select((Decor d) => new BlueprintLibrary.Piece(d.Prefab, Quaternion.Euler(0f, d.RotationY, 0f), new Vector3(d.Position.x, blueprint.Origin.y, d.Position.y), Vector3.one * d.Scale)));
			}
			return blueprint;
		}
	}

	internal sealed record Altitude(string TraderId, float Min, float Max);

	internal sealed record TraderSpot(string TraderId, string Mode, Vector2 Offset, float? Height, float RotationY, string Base = "front", string? Prefab = null, float Pull = 0f);

	internal sealed record BoardSpot(string TraderId, string Mode, Vector2 Offset, float RotationY, float? Height = null);

	internal sealed record Decor(string TraderId, string Prefab, Vector2 Position, float RotationY, float Scale);

	private static List<Altitude> _altitudes = new List<Altitude>();

	private static Dictionary<string, Heightmap.BiomeArea> _areas = new Dictionary<string, Heightmap.BiomeArea>(StringComparer.OrdinalIgnoreCase);

	private const string FormatMarker = "# format 15";

	private static List<Building>? _buildings;

	private static List<TraderSpot> _traders = new List<TraderSpot>();

	private static List<BoardSpot> _boards = new List<BoardSpot>();

	private static List<BoardSpot> _caravans = new List<BoardSpot>();

	private static List<BoardSpot> _wagons = new List<BoardSpot>();

	private static List<BoardSpot> _dummies = new List<BoardSpot>();

	private static List<Decor> _decor = new List<Decor>();

	private static Dictionary<string, HashSet<string>> _skips = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

	private static readonly string[] DefaultDummies = new string[14]
	{
		"dummy    ; midka ; file ; 16.38 ; 0 ; 16.11 ; 67.5", "dummy    ; troldad ; file ; 5.17 ; 0 ; 16.1 ; 0", "dummy    ; grimvald ; file ; -1.86 ; 8.51 ; 0.8 ; 172.51", "dummy    ; rudy_warg ; file ; 4.6 ; 0.1 ; 5.41 ; 315", "dummy    ; mokra_dzika ; file ; 12.62 ; 1.05 ; 0.29 ; 157.5", "dummy    ; encek ; file ; -70.13 ; 3.84 ; -9.48 ; 27.19", "dummy    ; hrothgar ; file ; 21.79 ; 6.5 ; 26.06 ; 270", "dummy    ; ylva_frost ; file ; -1.58 ; 5.62 ; 8.84 ; 225", "dummy    ; ragnar_turnipson ; file ; 4.79 ; 0 ; -10.5 ; 247.5", "dummy    ; bjarki_goldtooth ; file ; -7.96 ; 2.1 ; 2.84 ; 247.5",
		"dummy    ; grelka ; file ; -7.12 ; 0.8 ; 0.11 ; 112.5", "dummy    ; spalony_zenek ; file ; -3.96 ; 6.1 ; -6.19 ; 22.5", "dummy    ; skjold_cinderborn ; file ; -5.81 ; 10.93 ; -10.36 ; 0", "dummy    ; cmok ; file ; -18.24 ; 3.14 ; -5.04 ; 112.5"
	};

	internal const string DefaultTemplate = "# ImmersiveTrader - trader camp layout (template to paste into)\r\n# format 15\r\n#\r\n# Everything is relative to the camp centre, in metres: x = right, z = forward, rotY in degrees.\r\n#\r\n#   building ; trader ; blueprint ; x ; z ; rotY ; margin\r\n#       blueprint = file name without extension from BepInEx/config/ImmersiveTrader/blueprints\r\n#                   (.vbuild from valheimians.com or .blueprint from PlanBuild)\r\n#       x, z      = where the CENTRE of the building's footprint goes, or auto = moved so that the\r\n#                   trader spot ('inside' / 'front') is the camp centre\r\n#       rotY      = turn in degrees, or water = entrance turned towards the nearest water\r\n#       margin    = flat dirt ground around the building before the terrain slopes gently away,\r\n#                   or none = leave the terrain as it is\r\n#       options (optional, any order):\r\n#         base=11         ground level in the blueprint file (default y 0; foundations go below)\r\n#         crop=60         keep only pieces within 60 m of the centre (very large builds)\r\n#         entrance=x z    the entrance in the blueprint file's coordinates (when it has no outer door);\r\n#         entrance=x z dx dz   ... and the direction out of it (x, z), e.g. -1 0 = out towards -x\r\n#         step=5 side=2   trader spot this far from the entrance / off to the side\r\n#         board=7.5 5     board this far out from the entrance / aside (default 7.5 5)\r\n#         floor=5         an inside trader stands on a floor this high above the ground\r\n#         cut=5           leave out everything below this height of the file (a cellar)\r\n#         exclude=x1 z1 x2 z2   leave out everything inside this rectangle of the file\r\n#         foundation      extend the lowest stone walls 4 m down into the ground\r\n#         fence=stake_wall      a fence around the building with a gap at the entrance\r\n#         fence=a@h+b@h   several pieces per fence segment at these heights (Midka-like yard fence)\r\n#         remove=x1 z1 x2 z2 y1 y2   leave out everything inside this box of the file (one roof, one bench)\r\n#         settle          every separate building goes down onto the ground (a village built on hills)\r\n#         paths           grass stays: dirt only under each building, paved paths between them\r\n#         greenery        vines on the outer walls of the building (a forest house)\r\n#         nature=none     leave out the blueprint's own trees, stones and bushes\r\n#         (crop keeps whole buildings: those whose centre lies within the distance)\r\n#   trader ; trader ; inside | front\r\n#       inside = on a floor 5+ m in from the entrance, facing it; front = step m out from the entrance\r\n#       (the entrance is the building's outer door, or its outermost stairs when it has no door)\r\n#   trader ; trader ; seat ; prefab\r\n#       seated on that seat piece of the building (a chair, a bench, piece_bathtub), with its animation\r\n#       optional: ; x ; z  (the seat of that prefab nearest to it) and ; pull=0.4 (the seat moved back first)\r\n#   decor ; trader ; prefab ; x ; z ; rotY [; scale]\r\n#       an extra piece (a rock, a bush, a tree) on the camp ground, in the blueprint file's coordinates\r\n#   caravan ; trader ; file ; x ; y ; z ; rotY      or      caravan ; trader ; x ; z ; rotY\r\n#       where the trader's Lox caravan stands: it camp caravan (stand there, look\r\n#       where its head should point); file = blueprint coordinates, else the camp's own frame\r\n#   board ; trader ; file ; x ; y ; z ; rotY\r\n#       exact board spot in file coordinates (it camp board: stand there, look where readers will stand)\r\n#   trader ; trader ; file ; x ; y ; z ; rotY\r\n#       exact spot in the blueprint file's coordinates, the same in every world: stand there and\r\n#       type  it camp trader  (it camp drop  leaves out the building you stand next to)\r\n#   trader ; trader ; x ; y ; z ; rotY\r\n#       exact spot; y = height above the camp ground, or auto = on the floor found there\r\n#   board ; trader ; door\r\n#       beside the path in front of the entrance, facing out\r\n#   board ; trader ; near\r\n#       beside the door nearest to the trader (a trader standing in a village square)\r\n#   altitude ; trader ; min ; max\r\n#       height above the water where the camp may be generated (e.g. low / high mountain slopes)\r\n#   area ; trader ; edge | median | everywhere\r\n#       where in its biome the camp may be generated (edge = the border of the biome)\r\n#   board ; trader ; x ; z ; rotY\r\n#       exact spot (default without a board line: in front of the trader)\r\n#   skip ; trader ; prefab, prefab, ...\r\n#       blueprint pieces left out of this trader's buildings (e.g. a stone floor: dirt instead)\r\n#\r\n# Buildings are local visuals: nothing is saved into the world, they cannot be damaged, built on\r\n# or looted, and doors are left out so doorways stay open. Terrain levelling, the no-build area and\r\n# the camp size apply to camps generated after the change (a new world shows everything).\r\n# Preview anywhere:  it blueprint build <name>     Rebuild camps after editing:  it camps refresh\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n\r\n# Current saved positions; moved together with their original houses.\r\nbuilding ; midka ; meadows-home ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; midka ; inside\r\nboard    ; midka ; door\r\ncaravan  ; midka ; file ; 3.61 ; 0 ; -5.64 ; 286.55\r\nskip     ; midka ; piece_chest_wood, piece_xmastree\r\nbuilding ; troldad ; arty-mtippi ; auto ; auto ; 0 ; 3 ; step=5.5 ; side=2.5\r\ntrader   ; troldad ; front\r\nboard    ; troldad ; file ; 9.13 ; 0 ; 15.34 ; 20.9\r\ncaravan  ; troldad ; file ; 16.94 ; 0 ; 6.35 ; 23.19\r\nbuilding ; encek ; death-mountain ; auto ; auto ; water ; none ; base=4 ; entrance=-9.5 5 ; step=3 ; side=2.5 ; board=2 6\r\ntrader   ; encek ; file ; -51.09 ; 21.67 ; 10.18 ; 296.19 ; base=front\r\nboard    ; encek ; file ; -8.08 ; 2.74 ; -13.25 ; 124.84\r\ncaravan  ; encek ; file ; -3.12 ; 3.75 ; 7.81 ; 160.39\r\naltitude ; encek ; 0.5 ; 3.5\r\narea     ; encek ; edge\r\nbuilding ; hrothgar ; forteca ; auto ; auto ; 0 ; 3 ; base=6.5 ; cut=5 ; foundation ; entrance=28.1 26.1 -1 0 ; step=6 ; side=2.5 ; board=10.5 3\r\ntrader   ; hrothgar ; file ; 30.95 ; 6.61 ; 26.13 ; 266.5\r\nboard    ; hrothgar ; file ; 26.18 ; 6.5 ; 14.87 ; 269.5\r\ncaravan  ; hrothgar ; file ; 23.06 ; 6.5 ; 38.3 ; 222.1\r\naltitude ; hrothgar ; 60 ; 100\r\nbuilding ; ylva_frost ; mountainfob ; auto ; auto ; 0 ; 3 ; step=5\r\ntrader   ; ylva_frost ; inside\r\nboard    ; ylva_frost ; door\r\nskip     ; ylva_frost ; piece_chest_wood, piece_chest_barrel\r\naltitude ; ylva_frost ; 110 ; 165\r\nbuilding ; bjarki_goldtooth ; fantasyhouse ; 1.1 ; -1.35 ; 0 ; 4\r\ntrader   ; bjarki_goldtooth ; seat ; piece_chair03 ; -16.95 ; 0.05 ; pull=0.4\r\nboard    ; bjarki_goldtooth ; file ; -1.17 ; 0 ; 9.42 ; 134.45\r\ncaravan  ; bjarki_goldtooth ; file ; -3.3 ; 0 ; -12.23 ; 68.75\r\nbuilding ; ragnar_turnipson ; plains-house ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; ragnar_turnipson ; seat ; piece_bathtub\r\nboard    ; ragnar_turnipson ; file ; 6.83 ; 0 ; -0.58 ; 315.55\r\ncaravan  ; ragnar_turnipson ; file ; 13.48 ; 0 ; 6.83 ; 245.55\r\nwagon    ; midka ; file ; -1.95 ; 0 ; 15.89 ; 188.35\r\nwagon    ; troldad ; file ; 15.11 ; 0.11 ; -3.58 ; 2.85\r\nwagon    ; bjarki_goldtooth ; file ; -9.91 ; 0 ; -18.12 ; 38.95\r\nwagon    ; ragnar_turnipson ; file ; 27.62 ; 0 ; 6.96 ; 283.8\r\nwagon    ; ylva_frost ; file ; -18.93 ; 0 ; -3.3 ; 131.1\r\nwagon    ; hrothgar ; file ; 17.45 ; 6.5 ; 16.07 ; 312.15\r\nskip ; hrothgar ; rune_floor_bal, stone_floor_triangle_bal, stone_platform_bal, vigvisir_floor_bal\r\nbuilding ; rudy_warg ; gumdrop-v2 ; auto ; auto ; 0 ; 8 ; foundation ; step=6\r\ntrader ; rudy_warg ; file ; -0.78 ; 4.22 ; 14.28 ; 187.35 ; base=front\r\nboard ; rudy_warg ; file ; -6.42 ; 0 ; -1.99 ; 214.45\r\nskip ; rudy_warg ; piece_chest_wood, piece_chest_barrel\r\nbuilding ; grelka ; sorcerer-tower ; auto ; auto ; 0 ; 4 ; foundation ; step=5\r\ntrader ; grelka ; file ; 0 ; 0.89 ; -1.35 ; 31.79\r\nboard ; grelka ; file ; 8.24 ; 0 ; 0.52 ; 43.39\r\nwagon ; grelka ; file ; -7.64 ; 0 ; 5.82 ; 70.84\r\ncaravan ; grelka ; file ; -8.39 ; 0 ; 12.42 ; 103.69\r\nwagon ; rudy_warg ; file ; 10.43 ; 0 ; -1.06 ; 241.15\r\ncaravan ; rudy_warg ; file ; -11.81 ; 0 ; 4.72 ; 175.95\r\n# camps coastal revision 20260929\r\nbuilding ; grimvald ; small-lighthouse ; 0 ; 0 ; water ; none ; entrance=3.15 -1.28 0.924 -0.383 ; step=3\r\ntrader ; grimvald ; file ; 0.89 ; 0.46 ; 1.24 ; 150.11 ; base=front\r\nboard ; grimvald ; file ; 0.23 ; -0.49 ; -6.03 ; 140.56\r\ncaravan ; grimvald ; file ; 4.85 ; -0.32 ; 5.34 ; 153.91\r\naltitude ; grimvald ; 1 ; 3\r\nbuilding ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5\r\ntrader ; cmok ; file ; -14.4 ; 11.29 ; -5.84 ; 258.69 ; base=front\r\nboard ; cmok ; door\r\nbuilding ; spalony_zenek ; ashen-spire ; 0 ; 0 ; 0 ; 4 ; base=-1.5 ; entrance=-12.6 5.5 -0.924 0.383 ; step=5\r\ntrader ; spalony_zenek ; inside\r\nboard ; spalony_zenek ; file ; -8.18 ; -2.29 ; 9.03 ; 325.41\r\ncaravan ; spalony_zenek ; file ; -13.68 ; -2.5 ; -5.01 ; 341.31\r\nbuilding ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707\r\ntrader ; skjold_cinderborn ; file ; -7.12 ; 10.93 ; -3.98 ; 183.1 ; base=front\r\nboard ; skjold_cinderborn ; file ; 3 ; -0.5 ; -2 ; 45\r\ncaravan ; skjold_cinderborn ; file ; -9.46 ; -0.5 ; 4.09 ; 109.6\r\nskip ; skjold_cinderborn ; piece_barber, wood_floor, fire_pit_iron\r\nbuilding ; mokra_dzika ; home-on-stilts-dock ; 0 ; 0 ; 0 ; none ; base=0.8 ; entrance=6 0 0 -1\r\ntrader ; mokra_dzika ; seat ; piece_throne01\r\nboard ; mokra_dzika ; file ; 6.28 ; 1.05 ; -2.48 ; 151.3\r\ncaravan ; mokra_dzika ; file ; 20.77 ; 1.05 ; 3.36 ; 231.6\r\n# camps land-and-cellar revision 20260930\r\n# camps mokra-water revision 20260930\r\n";

	internal static string? ServerLayout;

	internal static string FilePath => Path.Combine(Paths.ConfigPath, "ImmersiveTrader-camps.cfg");

	internal static IReadOnlyList<Building> Buildings
	{
		get
		{
			Load();
			return _buildings;
		}
	}

	internal static Heightmap.BiomeArea? AreaFor(string traderId)
	{
		Load();
		if (!_areas.TryGetValue(traderId, out var value))
		{
			return null;
		}
		return value;
	}

	internal static Altitude? AltitudeFor(string traderId)
	{
		Load();
		return _altitudes.LastOrDefault((Altitude a) => a.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static IEnumerable<Building> For(string traderId)
	{
		return Buildings.Where((Building b) => b.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static TraderSpot? TraderFor(string traderId)
	{
		Load();
		return _traders.LastOrDefault((TraderSpot t) => t.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static IEnumerable<Decor> DecorFor(string traderId)
	{
		Load();
		return _decor.Where((Decor d) => d.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static BoardSpot? CaravanFor(string traderId)
	{
		Load();
		return _caravans.LastOrDefault((BoardSpot b) => b.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static BoardSpot? WagonFor(string traderId)
	{
		Load();
		return _wagons.LastOrDefault((BoardSpot b) => b.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static BoardSpot? DummyFor(string traderId)
	{
		Load();
		return _dummies.LastOrDefault((BoardSpot b) => b.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static BoardSpot? BoardFor(string traderId)
	{
		Load();
		return _boards.LastOrDefault((BoardSpot b) => b.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase));
	}

	internal static IReadOnlyCollection<string> SkipFor(string traderId)
	{
		Load();
		if (!_skips.TryGetValue(traderId, out HashSet<string> value))
		{
			return Array.Empty<string>();
		}
		return value;
	}

	internal static bool TryFootprint(Building building, out Vector3 centre, out Vector2 halfSize)
	{
		centre = new Vector3(building.Offset.x, 0f, building.Offset.y);
		halfSize = Vector2.zero;
		BlueprintLibrary.Blueprint blueprint = building.Load(out string _);
		if (blueprint == null)
		{
			return false;
		}
		halfSize = new Vector2(blueprint.Size.x * 0.5f + 1.5f, blueprint.Size.z * 0.5f + 1.5f);
		return true;
	}

	internal static void Reload()
	{
		_buildings = null;
	}

	private static string[] LocalLayout()
	{
		try
		{
			Directory.CreateDirectory(Paths.ConfigPath);
			if (File.Exists(FilePath) && !File.ReadAllText(FilePath).Contains("# format 15"))
			{
				string text = FilePath + ".old.bak";
				File.Copy(FilePath, text, overwrite: true);
				File.Delete(FilePath);
				WorldCheck.ConfigNote("Camp layout upgraded; previous file kept as " + text + ".");
			}
			if (!File.Exists(FilePath))
			{
				File.WriteAllText(FilePath, "# ImmersiveTrader - trader camp layout (template to paste into)\r\n# format 15\r\n#\r\n# Everything is relative to the camp centre, in metres: x = right, z = forward, rotY in degrees.\r\n#\r\n#   building ; trader ; blueprint ; x ; z ; rotY ; margin\r\n#       blueprint = file name without extension from BepInEx/config/ImmersiveTrader/blueprints\r\n#                   (.vbuild from valheimians.com or .blueprint from PlanBuild)\r\n#       x, z      = where the CENTRE of the building's footprint goes, or auto = moved so that the\r\n#                   trader spot ('inside' / 'front') is the camp centre\r\n#       rotY      = turn in degrees, or water = entrance turned towards the nearest water\r\n#       margin    = flat dirt ground around the building before the terrain slopes gently away,\r\n#                   or none = leave the terrain as it is\r\n#       options (optional, any order):\r\n#         base=11         ground level in the blueprint file (default y 0; foundations go below)\r\n#         crop=60         keep only pieces within 60 m of the centre (very large builds)\r\n#         entrance=x z    the entrance in the blueprint file's coordinates (when it has no outer door);\r\n#         entrance=x z dx dz   ... and the direction out of it (x, z), e.g. -1 0 = out towards -x\r\n#         step=5 side=2   trader spot this far from the entrance / off to the side\r\n#         board=7.5 5     board this far out from the entrance / aside (default 7.5 5)\r\n#         floor=5         an inside trader stands on a floor this high above the ground\r\n#         cut=5           leave out everything below this height of the file (a cellar)\r\n#         exclude=x1 z1 x2 z2   leave out everything inside this rectangle of the file\r\n#         foundation      extend the lowest stone walls 4 m down into the ground\r\n#         fence=stake_wall      a fence around the building with a gap at the entrance\r\n#         fence=a@h+b@h   several pieces per fence segment at these heights (Midka-like yard fence)\r\n#         remove=x1 z1 x2 z2 y1 y2   leave out everything inside this box of the file (one roof, one bench)\r\n#         settle          every separate building goes down onto the ground (a village built on hills)\r\n#         paths           grass stays: dirt only under each building, paved paths between them\r\n#         greenery        vines on the outer walls of the building (a forest house)\r\n#         nature=none     leave out the blueprint's own trees, stones and bushes\r\n#         (crop keeps whole buildings: those whose centre lies within the distance)\r\n#   trader ; trader ; inside | front\r\n#       inside = on a floor 5+ m in from the entrance, facing it; front = step m out from the entrance\r\n#       (the entrance is the building's outer door, or its outermost stairs when it has no door)\r\n#   trader ; trader ; seat ; prefab\r\n#       seated on that seat piece of the building (a chair, a bench, piece_bathtub), with its animation\r\n#       optional: ; x ; z  (the seat of that prefab nearest to it) and ; pull=0.4 (the seat moved back first)\r\n#   decor ; trader ; prefab ; x ; z ; rotY [; scale]\r\n#       an extra piece (a rock, a bush, a tree) on the camp ground, in the blueprint file's coordinates\r\n#   caravan ; trader ; file ; x ; y ; z ; rotY      or      caravan ; trader ; x ; z ; rotY\r\n#       where the trader's Lox caravan stands: it camp caravan (stand there, look\r\n#       where its head should point); file = blueprint coordinates, else the camp's own frame\r\n#   board ; trader ; file ; x ; y ; z ; rotY\r\n#       exact board spot in file coordinates (it camp board: stand there, look where readers will stand)\r\n#   trader ; trader ; file ; x ; y ; z ; rotY\r\n#       exact spot in the blueprint file's coordinates, the same in every world: stand there and\r\n#       type  it camp trader  (it camp drop  leaves out the building you stand next to)\r\n#   trader ; trader ; x ; y ; z ; rotY\r\n#       exact spot; y = height above the camp ground, or auto = on the floor found there\r\n#   board ; trader ; door\r\n#       beside the path in front of the entrance, facing out\r\n#   board ; trader ; near\r\n#       beside the door nearest to the trader (a trader standing in a village square)\r\n#   altitude ; trader ; min ; max\r\n#       height above the water where the camp may be generated (e.g. low / high mountain slopes)\r\n#   area ; trader ; edge | median | everywhere\r\n#       where in its biome the camp may be generated (edge = the border of the biome)\r\n#   board ; trader ; x ; z ; rotY\r\n#       exact spot (default without a board line: in front of the trader)\r\n#   skip ; trader ; prefab, prefab, ...\r\n#       blueprint pieces left out of this trader's buildings (e.g. a stone floor: dirt instead)\r\n#\r\n# Buildings are local visuals: nothing is saved into the world, they cannot be damaged, built on\r\n# or looted, and doors are left out so doorways stay open. Terrain levelling, the no-build area and\r\n# the camp size apply to camps generated after the change (a new world shows everything).\r\n# Preview anywhere:  it blueprint build <name>     Rebuild camps after editing:  it camps refresh\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n\r\n# Current saved positions; moved together with their original houses.\r\nbuilding ; midka ; meadows-home ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; midka ; inside\r\nboard    ; midka ; door\r\ncaravan  ; midka ; file ; 3.61 ; 0 ; -5.64 ; 286.55\r\nskip     ; midka ; piece_chest_wood, piece_xmastree\r\nbuilding ; troldad ; arty-mtippi ; auto ; auto ; 0 ; 3 ; step=5.5 ; side=2.5\r\ntrader   ; troldad ; front\r\nboard    ; troldad ; file ; 9.13 ; 0 ; 15.34 ; 20.9\r\ncaravan  ; troldad ; file ; 16.94 ; 0 ; 6.35 ; 23.19\r\nbuilding ; encek ; death-mountain ; auto ; auto ; water ; none ; base=4 ; entrance=-9.5 5 ; step=3 ; side=2.5 ; board=2 6\r\ntrader   ; encek ; file ; -51.09 ; 21.67 ; 10.18 ; 296.19 ; base=front\r\nboard    ; encek ; file ; -8.08 ; 2.74 ; -13.25 ; 124.84\r\ncaravan  ; encek ; file ; -3.12 ; 3.75 ; 7.81 ; 160.39\r\naltitude ; encek ; 0.5 ; 3.5\r\narea     ; encek ; edge\r\nbuilding ; hrothgar ; forteca ; auto ; auto ; 0 ; 3 ; base=6.5 ; cut=5 ; foundation ; entrance=28.1 26.1 -1 0 ; step=6 ; side=2.5 ; board=10.5 3\r\ntrader   ; hrothgar ; file ; 30.95 ; 6.61 ; 26.13 ; 266.5\r\nboard    ; hrothgar ; file ; 26.18 ; 6.5 ; 14.87 ; 269.5\r\ncaravan  ; hrothgar ; file ; 23.06 ; 6.5 ; 38.3 ; 222.1\r\naltitude ; hrothgar ; 60 ; 100\r\nbuilding ; ylva_frost ; mountainfob ; auto ; auto ; 0 ; 3 ; step=5\r\ntrader   ; ylva_frost ; inside\r\nboard    ; ylva_frost ; door\r\nskip     ; ylva_frost ; piece_chest_wood, piece_chest_barrel\r\naltitude ; ylva_frost ; 110 ; 165\r\nbuilding ; bjarki_goldtooth ; fantasyhouse ; 1.1 ; -1.35 ; 0 ; 4\r\ntrader   ; bjarki_goldtooth ; seat ; piece_chair03 ; -16.95 ; 0.05 ; pull=0.4\r\nboard    ; bjarki_goldtooth ; file ; -1.17 ; 0 ; 9.42 ; 134.45\r\ncaravan  ; bjarki_goldtooth ; file ; -3.3 ; 0 ; -12.23 ; 68.75\r\nbuilding ; ragnar_turnipson ; plains-house ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; ragnar_turnipson ; seat ; piece_bathtub\r\nboard    ; ragnar_turnipson ; file ; 6.83 ; 0 ; -0.58 ; 315.55\r\ncaravan  ; ragnar_turnipson ; file ; 13.48 ; 0 ; 6.83 ; 245.55\r\nwagon    ; midka ; file ; -1.95 ; 0 ; 15.89 ; 188.35\r\nwagon    ; troldad ; file ; 15.11 ; 0.11 ; -3.58 ; 2.85\r\nwagon    ; bjarki_goldtooth ; file ; -9.91 ; 0 ; -18.12 ; 38.95\r\nwagon    ; ragnar_turnipson ; file ; 27.62 ; 0 ; 6.96 ; 283.8\r\nwagon    ; ylva_frost ; file ; -18.93 ; 0 ; -3.3 ; 131.1\r\nwagon    ; hrothgar ; file ; 17.45 ; 6.5 ; 16.07 ; 312.15\r\nskip ; hrothgar ; rune_floor_bal, stone_floor_triangle_bal, stone_platform_bal, vigvisir_floor_bal\r\nbuilding ; rudy_warg ; gumdrop-v2 ; auto ; auto ; 0 ; 8 ; foundation ; step=6\r\ntrader ; rudy_warg ; file ; -0.78 ; 4.22 ; 14.28 ; 187.35 ; base=front\r\nboard ; rudy_warg ; file ; -6.42 ; 0 ; -1.99 ; 214.45\r\nskip ; rudy_warg ; piece_chest_wood, piece_chest_barrel\r\nbuilding ; grelka ; sorcerer-tower ; auto ; auto ; 0 ; 4 ; foundation ; step=5\r\ntrader ; grelka ; file ; 0 ; 0.89 ; -1.35 ; 31.79\r\nboard ; grelka ; file ; 8.24 ; 0 ; 0.52 ; 43.39\r\nwagon ; grelka ; file ; -7.64 ; 0 ; 5.82 ; 70.84\r\ncaravan ; grelka ; file ; -8.39 ; 0 ; 12.42 ; 103.69\r\nwagon ; rudy_warg ; file ; 10.43 ; 0 ; -1.06 ; 241.15\r\ncaravan ; rudy_warg ; file ; -11.81 ; 0 ; 4.72 ; 175.95\r\n# camps coastal revision 20260929\r\nbuilding ; grimvald ; small-lighthouse ; 0 ; 0 ; water ; none ; entrance=3.15 -1.28 0.924 -0.383 ; step=3\r\ntrader ; grimvald ; file ; 0.89 ; 0.46 ; 1.24 ; 150.11 ; base=front\r\nboard ; grimvald ; file ; 0.23 ; -0.49 ; -6.03 ; 140.56\r\ncaravan ; grimvald ; file ; 4.85 ; -0.32 ; 5.34 ; 153.91\r\naltitude ; grimvald ; 1 ; 3\r\nbuilding ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5\r\ntrader ; cmok ; file ; -14.4 ; 11.29 ; -5.84 ; 258.69 ; base=front\r\nboard ; cmok ; door\r\nbuilding ; spalony_zenek ; ashen-spire ; 0 ; 0 ; 0 ; 4 ; base=-1.5 ; entrance=-12.6 5.5 -0.924 0.383 ; step=5\r\ntrader ; spalony_zenek ; inside\r\nboard ; spalony_zenek ; file ; -8.18 ; -2.29 ; 9.03 ; 325.41\r\ncaravan ; spalony_zenek ; file ; -13.68 ; -2.5 ; -5.01 ; 341.31\r\nbuilding ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707\r\ntrader ; skjold_cinderborn ; file ; -7.12 ; 10.93 ; -3.98 ; 183.1 ; base=front\r\nboard ; skjold_cinderborn ; file ; 3 ; -0.5 ; -2 ; 45\r\ncaravan ; skjold_cinderborn ; file ; -9.46 ; -0.5 ; 4.09 ; 109.6\r\nskip ; skjold_cinderborn ; piece_barber, wood_floor, fire_pit_iron\r\nbuilding ; mokra_dzika ; home-on-stilts-dock ; 0 ; 0 ; 0 ; none ; base=0.8 ; entrance=6 0 0 -1\r\ntrader ; mokra_dzika ; seat ; piece_throne01\r\nboard ; mokra_dzika ; file ; 6.28 ; 1.05 ; -2.48 ; 151.3\r\ncaravan ; mokra_dzika ; file ; 20.77 ; 1.05 ; 3.36 ; 231.6\r\n# camps land-and-cellar revision 20260930\r\n# camps mokra-water revision 20260930\r\n");
			}
			var lines = File.ReadAllLines(FilePath);
			lines = CampLayoutUpgrade.Apply(lines, FilePath);
			return lines;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Camp layout could not be read (" + FilePath + "): " + ex.Message);
			return "# ImmersiveTrader - trader camp layout (template to paste into)\r\n# format 15\r\n#\r\n# Everything is relative to the camp centre, in metres: x = right, z = forward, rotY in degrees.\r\n#\r\n#   building ; trader ; blueprint ; x ; z ; rotY ; margin\r\n#       blueprint = file name without extension from BepInEx/config/ImmersiveTrader/blueprints\r\n#                   (.vbuild from valheimians.com or .blueprint from PlanBuild)\r\n#       x, z      = where the CENTRE of the building's footprint goes, or auto = moved so that the\r\n#                   trader spot ('inside' / 'front') is the camp centre\r\n#       rotY      = turn in degrees, or water = entrance turned towards the nearest water\r\n#       margin    = flat dirt ground around the building before the terrain slopes gently away,\r\n#                   or none = leave the terrain as it is\r\n#       options (optional, any order):\r\n#         base=11         ground level in the blueprint file (default y 0; foundations go below)\r\n#         crop=60         keep only pieces within 60 m of the centre (very large builds)\r\n#         entrance=x z    the entrance in the blueprint file's coordinates (when it has no outer door);\r\n#         entrance=x z dx dz   ... and the direction out of it (x, z), e.g. -1 0 = out towards -x\r\n#         step=5 side=2   trader spot this far from the entrance / off to the side\r\n#         board=7.5 5     board this far out from the entrance / aside (default 7.5 5)\r\n#         floor=5         an inside trader stands on a floor this high above the ground\r\n#         cut=5           leave out everything below this height of the file (a cellar)\r\n#         exclude=x1 z1 x2 z2   leave out everything inside this rectangle of the file\r\n#         foundation      extend the lowest stone walls 4 m down into the ground\r\n#         fence=stake_wall      a fence around the building with a gap at the entrance\r\n#         fence=a@h+b@h   several pieces per fence segment at these heights (Midka-like yard fence)\r\n#         remove=x1 z1 x2 z2 y1 y2   leave out everything inside this box of the file (one roof, one bench)\r\n#         settle          every separate building goes down onto the ground (a village built on hills)\r\n#         paths           grass stays: dirt only under each building, paved paths between them\r\n#         greenery        vines on the outer walls of the building (a forest house)\r\n#         nature=none     leave out the blueprint's own trees, stones and bushes\r\n#         (crop keeps whole buildings: those whose centre lies within the distance)\r\n#   trader ; trader ; inside | front\r\n#       inside = on a floor 5+ m in from the entrance, facing it; front = step m out from the entrance\r\n#       (the entrance is the building's outer door, or its outermost stairs when it has no door)\r\n#   trader ; trader ; seat ; prefab\r\n#       seated on that seat piece of the building (a chair, a bench, piece_bathtub), with its animation\r\n#       optional: ; x ; z  (the seat of that prefab nearest to it) and ; pull=0.4 (the seat moved back first)\r\n#   decor ; trader ; prefab ; x ; z ; rotY [; scale]\r\n#       an extra piece (a rock, a bush, a tree) on the camp ground, in the blueprint file's coordinates\r\n#   caravan ; trader ; file ; x ; y ; z ; rotY      or      caravan ; trader ; x ; z ; rotY\r\n#       where the trader's Lox caravan stands: it camp caravan (stand there, look\r\n#       where its head should point); file = blueprint coordinates, else the camp's own frame\r\n#   board ; trader ; file ; x ; y ; z ; rotY\r\n#       exact board spot in file coordinates (it camp board: stand there, look where readers will stand)\r\n#   trader ; trader ; file ; x ; y ; z ; rotY\r\n#       exact spot in the blueprint file's coordinates, the same in every world: stand there and\r\n#       type  it camp trader  (it camp drop  leaves out the building you stand next to)\r\n#   trader ; trader ; x ; y ; z ; rotY\r\n#       exact spot; y = height above the camp ground, or auto = on the floor found there\r\n#   board ; trader ; door\r\n#       beside the path in front of the entrance, facing out\r\n#   board ; trader ; near\r\n#       beside the door nearest to the trader (a trader standing in a village square)\r\n#   altitude ; trader ; min ; max\r\n#       height above the water where the camp may be generated (e.g. low / high mountain slopes)\r\n#   area ; trader ; edge | median | everywhere\r\n#       where in its biome the camp may be generated (edge = the border of the biome)\r\n#   board ; trader ; x ; z ; rotY\r\n#       exact spot (default without a board line: in front of the trader)\r\n#   skip ; trader ; prefab, prefab, ...\r\n#       blueprint pieces left out of this trader's buildings (e.g. a stone floor: dirt instead)\r\n#\r\n# Buildings are local visuals: nothing is saved into the world, they cannot be damaged, built on\r\n# or looted, and doors are left out so doorways stay open. Terrain levelling, the no-build area and\r\n# the camp size apply to camps generated after the change (a new world shows everything).\r\n# Preview anywhere:  it blueprint build <name>     Rebuild camps after editing:  it camps refresh\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n\r\n# Current saved positions; moved together with their original houses.\r\nbuilding ; midka ; meadows-home ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; midka ; inside\r\nboard    ; midka ; door\r\ncaravan  ; midka ; file ; 3.61 ; 0 ; -5.64 ; 286.55\r\nskip     ; midka ; piece_chest_wood, piece_xmastree\r\nbuilding ; troldad ; arty-mtippi ; auto ; auto ; 0 ; 3 ; step=5.5 ; side=2.5\r\ntrader   ; troldad ; front\r\nboard    ; troldad ; file ; 9.13 ; 0 ; 15.34 ; 20.9\r\ncaravan  ; troldad ; file ; 16.94 ; 0 ; 6.35 ; 23.19\r\nbuilding ; encek ; death-mountain ; auto ; auto ; water ; none ; base=4 ; entrance=-9.5 5 ; step=3 ; side=2.5 ; board=2 6\r\ntrader   ; encek ; file ; -51.09 ; 21.67 ; 10.18 ; 296.19 ; base=front\r\nboard    ; encek ; file ; -8.08 ; 2.74 ; -13.25 ; 124.84\r\ncaravan  ; encek ; file ; -3.12 ; 3.75 ; 7.81 ; 160.39\r\naltitude ; encek ; 0.5 ; 3.5\r\narea     ; encek ; edge\r\nbuilding ; hrothgar ; forteca ; auto ; auto ; 0 ; 3 ; base=6.5 ; cut=5 ; foundation ; entrance=28.1 26.1 -1 0 ; step=6 ; side=2.5 ; board=10.5 3\r\ntrader   ; hrothgar ; file ; 30.95 ; 6.61 ; 26.13 ; 266.5\r\nboard    ; hrothgar ; file ; 26.18 ; 6.5 ; 14.87 ; 269.5\r\ncaravan  ; hrothgar ; file ; 23.06 ; 6.5 ; 38.3 ; 222.1\r\naltitude ; hrothgar ; 60 ; 100\r\nbuilding ; ylva_frost ; mountainfob ; auto ; auto ; 0 ; 3 ; step=5\r\ntrader   ; ylva_frost ; inside\r\nboard    ; ylva_frost ; door\r\nskip     ; ylva_frost ; piece_chest_wood, piece_chest_barrel\r\naltitude ; ylva_frost ; 110 ; 165\r\nbuilding ; bjarki_goldtooth ; fantasyhouse ; 1.1 ; -1.35 ; 0 ; 4\r\ntrader   ; bjarki_goldtooth ; seat ; piece_chair03 ; -16.95 ; 0.05 ; pull=0.4\r\nboard    ; bjarki_goldtooth ; file ; -1.17 ; 0 ; 9.42 ; 134.45\r\ncaravan  ; bjarki_goldtooth ; file ; -3.3 ; 0 ; -12.23 ; 68.75\r\nbuilding ; ragnar_turnipson ; plains-house ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; ragnar_turnipson ; seat ; piece_bathtub\r\nboard    ; ragnar_turnipson ; file ; 6.83 ; 0 ; -0.58 ; 315.55\r\ncaravan  ; ragnar_turnipson ; file ; 13.48 ; 0 ; 6.83 ; 245.55\r\nwagon    ; midka ; file ; -1.95 ; 0 ; 15.89 ; 188.35\r\nwagon    ; troldad ; file ; 15.11 ; 0.11 ; -3.58 ; 2.85\r\nwagon    ; bjarki_goldtooth ; file ; -9.91 ; 0 ; -18.12 ; 38.95\r\nwagon    ; ragnar_turnipson ; file ; 27.62 ; 0 ; 6.96 ; 283.8\r\nwagon    ; ylva_frost ; file ; -18.93 ; 0 ; -3.3 ; 131.1\r\nwagon    ; hrothgar ; file ; 17.45 ; 6.5 ; 16.07 ; 312.15\r\nskip ; hrothgar ; rune_floor_bal, stone_floor_triangle_bal, stone_platform_bal, vigvisir_floor_bal\r\nbuilding ; rudy_warg ; gumdrop-v2 ; auto ; auto ; 0 ; 8 ; foundation ; step=6\r\ntrader ; rudy_warg ; file ; -0.78 ; 4.22 ; 14.28 ; 187.35 ; base=front\r\nboard ; rudy_warg ; file ; -6.42 ; 0 ; -1.99 ; 214.45\r\nskip ; rudy_warg ; piece_chest_wood, piece_chest_barrel\r\nbuilding ; grelka ; sorcerer-tower ; auto ; auto ; 0 ; 4 ; foundation ; step=5\r\ntrader ; grelka ; file ; 0 ; 0.89 ; -1.35 ; 31.79\r\nboard ; grelka ; file ; 8.24 ; 0 ; 0.52 ; 43.39\r\nwagon ; grelka ; file ; -7.64 ; 0 ; 5.82 ; 70.84\r\ncaravan ; grelka ; file ; -8.39 ; 0 ; 12.42 ; 103.69\r\nwagon ; rudy_warg ; file ; 10.43 ; 0 ; -1.06 ; 241.15\r\ncaravan ; rudy_warg ; file ; -11.81 ; 0 ; 4.72 ; 175.95\r\n# camps coastal revision 20260929\r\nbuilding ; grimvald ; small-lighthouse ; 0 ; 0 ; water ; none ; entrance=3.15 -1.28 0.924 -0.383 ; step=3\r\ntrader ; grimvald ; file ; 0.89 ; 0.46 ; 1.24 ; 150.11 ; base=front\r\nboard ; grimvald ; file ; 0.23 ; -0.49 ; -6.03 ; 140.56\r\ncaravan ; grimvald ; file ; 4.85 ; -0.32 ; 5.34 ; 153.91\r\naltitude ; grimvald ; 1 ; 3\r\nbuilding ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5\r\ntrader ; cmok ; file ; -14.4 ; 11.29 ; -5.84 ; 258.69 ; base=front\r\nboard ; cmok ; door\r\nbuilding ; spalony_zenek ; ashen-spire ; 0 ; 0 ; 0 ; 4 ; base=-1.5 ; entrance=-12.6 5.5 -0.924 0.383 ; step=5\r\ntrader ; spalony_zenek ; inside\r\nboard ; spalony_zenek ; file ; -8.18 ; -2.29 ; 9.03 ; 325.41\r\ncaravan ; spalony_zenek ; file ; -13.68 ; -2.5 ; -5.01 ; 341.31\r\nbuilding ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707\r\ntrader ; skjold_cinderborn ; file ; -7.12 ; 10.93 ; -3.98 ; 183.1 ; base=front\r\nboard ; skjold_cinderborn ; file ; 3 ; -0.5 ; -2 ; 45\r\ncaravan ; skjold_cinderborn ; file ; -9.46 ; -0.5 ; 4.09 ; 109.6\r\nskip ; skjold_cinderborn ; piece_barber, wood_floor, fire_pit_iron\r\nbuilding ; mokra_dzika ; home-on-stilts-dock ; 0 ; 0 ; 0 ; none ; base=0.8 ; entrance=6 0 0 -1\r\ntrader ; mokra_dzika ; seat ; piece_throne01\r\nboard ; mokra_dzika ; file ; 6.28 ; 1.05 ; -2.48 ; 151.3\r\ncaravan ; mokra_dzika ; file ; 20.77 ; 1.05 ; 3.36 ; 231.6\r\n# camps land-and-cellar revision 20260930\r\n# camps mokra-water revision 20260930\r\n".Split('\n');
		}
	}

	private static void Load()
	{
		if (_buildings != null)
		{
			return;
		}
		_buildings = new List<Building>();
		_traders = new List<TraderSpot>();
		_boards = new List<BoardSpot>();
		_caravans = new List<BoardSpot>();
		_wagons = new List<BoardSpot>();
		_dummies = new List<BoardSpot>();
		_decor = new List<Decor>();
		_skips = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
		_altitudes = new List<Altitude>();
		_areas = new Dictionary<string, Heightmap.BiomeArea>(StringComparer.OrdinalIgnoreCase);
		string[] lines = ServerLayout != null ? ServerLayout.Split('\n') : LocalLayout();
		lines = WithDefaultDummies(lines);
		int num = 0;
		string[] array = lines;
		foreach (string obj in array)
		{
			num++;
			string text2 = obj;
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
			string[] array2 = text2.Split(';');
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = array2[j].Trim();
			}
			string text3 = array2[0].ToLowerInvariant();
			if (text3 == "edit")
			{
				continue;
			}
			float value23;
			float value24;
			float value28;
			float value29;
			float value30;
			float value32;
			float value33;
			float value34;
			float value35;
			float value36;
			float value37;
			float value38;
			float value39;
			float value40;
			float value41;
			float value42;
			float value43;
			float value44;
			float value45;
			float value46;
			float value47;
			float value48;
			float value49;
			float value50;
			float value51;
			float value52;
			float value53;
			float value54;
			float value55;
			float value56;
			float value57;
			float value58;
			float value59;
			float value60;
			float value61;
			float value62;
			float value63;
			float value66;
			float value67;
			float value68;
			if (text3 == "building" && array2.Length >= 6 && array2[1].Length > 0 && array2[2].Length > 0 && (Auto(array2[3]) || TryF(array2[3], out var value)) && (Auto(array2[4]) || TryF(array2[4], out value)) && (array2[5].Equals("water", StringComparison.OrdinalIgnoreCase) || TryF(array2[5], out value)))
			{
				bool autoPosition = Auto(array2[3]) || Auto(array2[4]);
				TryF(array2[3], out var value2);
				TryF(array2[4], out var value3);
				bool flag = array2[5].Equals("water", StringComparison.OrdinalIgnoreCase);
				TryF(array2[5], out var value4);
				float levelMargin;
				if (array2.Length < 7)
				{
					levelMargin = 4f;
				}
				else if (array2[6].Equals("none", StringComparison.OrdinalIgnoreCase))
				{
					levelMargin = -1f;
				}
				else
				{
					levelMargin = (TryF(array2[6], out var value5) ? Mathf.Max(0f, value5) : 4f);
				}
				Building building = new Building(array2[1], array2[2], new Vector2(value2, value3), flag ? 0f : value4, levelMargin, autoPosition, flag);
				for (int k = 7; k < array2.Length; k++)
				{
					if (array2[k].Equals("foundation", StringComparison.OrdinalIgnoreCase))
					{
						building = building with
						{
							Foundation = true
						};
						continue;
					}
					if (array2[k].Equals("settle", StringComparison.OrdinalIgnoreCase))
					{
						building = building with
						{
							Settle = true
						};
						continue;
					}
					if (array2[k].Equals("paths", StringComparison.OrdinalIgnoreCase))
					{
						building = building with
						{
							PavedPaths = true
						};
						continue;
					}
					if (array2[k].Equals("greenery", StringComparison.OrdinalIgnoreCase))
					{
						building = building with
						{
							Greenery = true
						};
						continue;
					}
					if (array2[k].Equals("nature=none", StringComparison.OrdinalIgnoreCase))
					{
						building = building with
						{
							NoNature = true
						};
						continue;
					}
					int num3 = array2[k].IndexOf('=');
					if (num3 <= 0)
					{
						continue;
					}
					string text4 = array2[k].Substring(0, num3).Trim().ToLowerInvariant();
					string text5 = array2[k].Substring(num3 + 1).Trim();
					string[] array3 = text5.Split(new char[2] { ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
					float value10;
					float value11;
					float value12;
					float value13;
					float value14;
					float value15;
					float value16;
					float value17;
					float value18;
					float value19;
					float value20;
					float value21;
					float value22;
					if (text4 == "entrance" && array3.Length >= 2 && TryF(array3[0], out var value6) && TryF(array3[1], out var value7))
					{
						building = building with
						{
							Entrance = new Vector2(value6, value7)
						};
						if (array3.Length >= 4 && TryF(array3[2], out var value8) && TryF(array3[3], out var value9))
						{
							building = building with
							{
								EntranceOut = new Vector2(value8, value9)
							};
						}
					}
					else if (text4 == "exclude" && array3.Length == 4 && TryF(array3[0], out value10) && TryF(array3[1], out value11) && TryF(array3[2], out value12) && TryF(array3[3], out value13))
					{
						building = building with
						{
							Exclude = building.Exclude.Append(new Vector4(value10, value11, value12, value13)).ToList()
						};
					}
					else if (text4 == "remove" && array3.Length == 6 && TryF(array3[0], out value14) && TryF(array3[1], out value15) && TryF(array3[2], out value16) && TryF(array3[3], out value17) && TryF(array3[4], out value18) && TryF(array3[5], out value19))
					{
						Bounds element = default;
						element.SetMinMax(new Vector3(Mathf.Min(value14, value16), Mathf.Min(value18, value19), Mathf.Min(value15, value17)), new Vector3(Mathf.Max(value14, value16), Mathf.Max(value18, value19), Mathf.Max(value15, value17)));
						building = building with
						{
							Remove = building.Remove.Append(element).ToList()
						};
					}
					else if (text4 == "fence" && text5.Length > 0)
					{
						building = building with
						{
							Fence = text5
						};
					}
					else if (text4 == "board" && array3.Length == 2 && TryF(array3[0], out value20) && TryF(array3[1], out value21))
					{
						building = building with
						{
							BoardOffset = new Vector2(value20, value21)
						};
					}
					else if (TryF(text5, out value22))
					{
						building = text4 switch
						{
							"base" => building with
							{
								BaseY = value22
							},
							"crop" => building with
							{
								Crop = Mathf.Max(0f, value22)
							},
							"step" => building with
							{
								Step = value22
							},
							"side" => building with
							{
								Side = value22
							},
							"cut" => building with
							{
								Cut = value22
							},
							"floor" => building with
							{
								FloorHint = value22
							},
							_ => building,
						};
					}
					else
					{
						Plugin.Log.LogWarning($"Camp layout line {num}: unknown option '{array2[k]}'.");
					}
				}
				_buildings.Add(building);
			}
			else if (text3 == "area" && array2.Length >= 3 && array2[1].Length > 0)
			{
				string text6 = array2[2].ToLowerInvariant();
				_areas[array2[1]] = ((text6 == "edge") ? Heightmap.BiomeArea.Edge : ((text6 == "median") ? Heightmap.BiomeArea.Median : Heightmap.BiomeArea.Everything));
			}
			else if (text3 == "altitude" && array2.Length >= 4 && array2[1].Length > 0 && TryF(array2[2], out value23) && TryF(array2[3], out value24))
			{
				_altitudes.Add(new Altitude(array2[1], value23, value24));
			}
			else if (text3 == "trader" && array2.Length >= 3 && array2[1].Length > 0 && (array2[2].Equals("inside", StringComparison.OrdinalIgnoreCase) || array2[2].Equals("front", StringComparison.OrdinalIgnoreCase)))
			{
				bool flag2 = array2[2].Equals("inside", StringComparison.OrdinalIgnoreCase);
				_traders.Add(new TraderSpot(array2[1], flag2 ? "inside" : "front", Vector2.zero, null, 0f));
			}
			else if (text3 == "trader" && array2.Length >= 4 && array2[1].Length > 0 && array2[2].Equals("seat", StringComparison.OrdinalIgnoreCase) && array2[3].Length > 0)
			{
				string text7 = (array2.Skip(4).Any((string x) => x.Equals("front", StringComparison.OrdinalIgnoreCase)) ? "front" : "inside");
				Vector2 offset = ((array2.Length >= 6 && TryF(array2[4], out var value25) && TryF(array2[5], out var value26)) ? new Vector2(value25, value26) : Vector2.zero);
				float pull = 0f;
				foreach (string item in array2.Skip(4))
				{
					if (item.StartsWith("pull=", StringComparison.OrdinalIgnoreCase) && TryF(item.Substring(5), out var value27))
					{
						pull = value27;
					}
				}
				_traders.Add(new TraderSpot(array2[1], "seat", offset, 0f, 0f, text7, array2[3], pull));
			}
			else if (text3 == "decor" && array2.Length >= 6 && array2[1].Length > 0 && array2[2].Length > 0 && TryF(array2[3], out value28) && TryF(array2[4], out value29) && TryF(array2[5], out value30))
			{
				float scale = ((array2.Length >= 7 && TryF(array2[6], out var value31)) ? value31 : 1f);
				_decor.Add(new Decor(array2[1], array2[2], new Vector2(value28, value29), value30, scale));
			}
			else if (text3 == "caravan" && array2.Length >= 7 && array2[1].Length > 0 && array2[2].Equals("file", StringComparison.OrdinalIgnoreCase) && TryF(array2[3], out value32) && TryF(array2[4], out value33) && TryF(array2[5], out value34) && TryF(array2[6], out value35))
			{
				_caravans.Add(new BoardSpot(array2[1], "file", new Vector2(value32, value34), value35, value33));
			}
			else if (text3 == "caravan" && array2.Length >= 5 && array2[1].Length > 0 && TryF(array2[2], out value36) && TryF(array2[3], out value37) && TryF(array2[4], out value38))
			{
				_caravans.Add(new BoardSpot(array2[1], "local", new Vector2(value36, value37), value38));
			}
			else if (text3 == "wagon" && array2.Length >= 7 && array2[1].Length > 0 && array2[2].Equals("file", StringComparison.OrdinalIgnoreCase) && TryF(array2[3], out value39) && TryF(array2[4], out value40) && TryF(array2[5], out value41) && TryF(array2[6], out value42))
			{
				_wagons.Add(new BoardSpot(array2[1], "file", new Vector2(value39, value41), value42, value40));
			}
			else if (text3 == "wagon" && array2.Length >= 5 && array2[1].Length > 0 && TryF(array2[2], out value43) && TryF(array2[3], out value44) && TryF(array2[4], out value45))
			{
				_wagons.Add(new BoardSpot(array2[1], "local", new Vector2(value43, value44), value45));
			}
			else if (text3 == "dummy" && array2.Length >= 7 && array2[1].Length > 0 && array2[2].Equals("file", StringComparison.OrdinalIgnoreCase) && TryF(array2[3], out value46) && TryF(array2[4], out value47) && TryF(array2[5], out value48) && TryF(array2[6], out value49))
			{
				_dummies.Add(new BoardSpot(array2[1], "file", new Vector2(value46, value48), value49, value47));
			}
			else if (text3 == "dummy" && array2.Length >= 5 && array2[1].Length > 0 && TryF(array2[2], out value50) && TryF(array2[3], out value51) && TryF(array2[4], out value52))
			{
				_dummies.Add(new BoardSpot(array2[1], "local", new Vector2(value50, value51), value52));
			}
			else if (text3 == "board" && array2.Length >= 7 && array2[1].Length > 0 && array2[2].Equals("file", StringComparison.OrdinalIgnoreCase) && TryF(array2[3], out value53) && TryF(array2[4], out value54) && TryF(array2[5], out value55) && TryF(array2[6], out value56))
			{
				_boards.Add(new BoardSpot(array2[1], "file", new Vector2(value53, value55), value56, value54));
			}
			else if (text3 == "trader" && array2.Length >= 7 && array2[1].Length > 0 && array2[2].Equals("file", StringComparison.OrdinalIgnoreCase) && TryF(array2[3], out value57) && TryF(array2[4], out value58) && TryF(array2[5], out value59) && TryF(array2[6], out value60))
			{
				string text8 = (array2.Skip(7).Any((string x) => x.Equals("base=inside", StringComparison.OrdinalIgnoreCase)) ? "inside" : "front");
				_traders.Add(new TraderSpot(array2[1], "file", new Vector2(value57, value59), value58, value60, text8));
			}
			else if (text3 == "trader" && array2.Length >= 6 && array2[1].Length > 0 && TryF(array2[2], out value61) && TryF(array2[4], out value62) && TryF(array2[5], out value63))
			{
				float? height = (TryF(array2[3], out var value64) ? new float?(value64) : ((float?)null));
				_traders.Add(new TraderSpot(array2[1], "fixed", new Vector2(value61, value62), height, value63));
			}
			else if (text3 == "skip" && array2.Length >= 3 && array2[1].Length > 0)
			{
				if (!_skips.TryGetValue(array2[1], out HashSet<string> value65))
				{
					value65 = (_skips[array2[1]] = new HashSet<string>(StringComparer.OrdinalIgnoreCase));
				}
				string[] array4 = array2[2].Split(',');
				foreach (string text9 in array4)
				{
					if (text9.Trim().Length > 0)
					{
						value65.Add(text9.Trim());
					}
				}
			}
			else if (text3 == "board" && array2.Length >= 3 && array2[1].Length > 0 && (array2[2].Equals("door", StringComparison.OrdinalIgnoreCase) || array2[2].Equals("near", StringComparison.OrdinalIgnoreCase)))
			{
				_boards.Add(new BoardSpot(array2[1], array2[2].ToLowerInvariant(), Vector2.zero, 0f));
			}
			else if (text3 == "board" && array2.Length >= 5 && array2[1].Length > 0 && TryF(array2[2], out value66) && TryF(array2[3], out value67) && TryF(array2[4], out value68))
			{
				_boards.Add(new BoardSpot(array2[1], "fixed", new Vector2(value66, value67), value68));
			}
			else
			{
				Plugin.Log.LogWarning($"Camp layout line {num}: expected 'building ; trader ; blueprint ; x|auto ; z|auto ; rotY|water ; margin|none', " + "'trader ; trader ; inside|front', 'trader ; trader ; x ; y|auto ; z ; rotY', 'board ; trader ; door|near' or 'board ; trader ; x ; z ; rotY'.");
			}
		}
		static bool Auto(string s)
		{
			return s.Equals("auto", StringComparison.OrdinalIgnoreCase);
		}
	}

	private static bool TryF(string s, out float value)
	{
		return float.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	private static string[] WithDefaultDummies(string[] lines)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = lines;
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('#')[0].Split(';');
			if (array2.Length > 1 && array2[0].Trim().Equals("dummy", StringComparison.OrdinalIgnoreCase))
			{
				hashSet.Add(array2[1].Trim());
			}
		}
		List<string> list = new List<string>(lines);
		array = DefaultDummies;
		foreach (string text in array)
		{
			if (!hashSet.Contains(text.Split(';')[1].Trim()))
			{
				list.Add(text);
			}
		}
		return list.ToArray();
	}
}
