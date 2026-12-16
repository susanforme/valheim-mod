using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ImmersiveTrader;

internal static class CampLayoutUpgrade
{
	internal const string Marker = "# camps coastal revision 20260929";

	internal const string LandRevision = "# camps land-and-cellar revision 20260930";

	internal const string WaterRevision = "# camps mokra-water revision 20260930";

	internal const string ZenekRevision = "# camps zenek-ground revision 20260930";

	private static readonly HashSet<string> Replaced = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "grimvald", "rudy_warg", "cmok", "grelka", "spalony_zenek", "skjold_cinderborn", "mokra_dzika" };

	internal static string[] Apply(string[] lines, string path)
	{
		if (lines.Any((string l) => l.Trim() == "# camps zenek-ground revision 20260930"))
		{
			return lines;
		}
		if (lines.Any((string l) => l.Trim() == "# camps mokra-water revision 20260930"))
		{
			return ApplyZenekRevision(lines, path);
		}
		if (lines.Any((string l) => l.Trim() == "# camps land-and-cellar revision 20260930"))
		{
			return ApplyWaterRevision(lines, path);
		}
		if (lines.Any((string l) => l.Trim() == "# camps coastal revision 20260929"))
		{
			return ApplyLandRevision(lines, path);
		}
		List<string> source = lines.ToList();
		List<string> list = lines.Where((string l) =>
		{
			string[] array = Fields(l);
			return array.Length < 2 || !Replaced.Contains(array[1]);
		}).ToList();
		string[] source2 = "# ImmersiveTrader - trader camp layout (template to paste into)\r\n# format 15\r\n#\r\n# Everything is relative to the camp centre, in metres: x = right, z = forward, rotY in degrees.\r\n#\r\n#   building ; trader ; blueprint ; x ; z ; rotY ; margin\r\n#       blueprint = file name without extension from BepInEx/config/ImmersiveTrader/blueprints\r\n#                   (.vbuild from valheimians.com or .blueprint from PlanBuild)\r\n#       x, z      = where the CENTRE of the building's footprint goes, or auto = moved so that the\r\n#                   trader spot ('inside' / 'front') is the camp centre\r\n#       rotY      = turn in degrees, or water = entrance turned towards the nearest water\r\n#       margin    = flat dirt ground around the building before the terrain slopes gently away,\r\n#                   or none = leave the terrain as it is\r\n#       options (optional, any order):\r\n#         base=11         ground level in the blueprint file (default y 0; foundations go below)\r\n#         crop=60         keep only pieces within 60 m of the centre (very large builds)\r\n#         entrance=x z    the entrance in the blueprint file's coordinates (when it has no outer door);\r\n#         entrance=x z dx dz   ... and the direction out of it (x, z), e.g. -1 0 = out towards -x\r\n#         step=5 side=2   trader spot this far from the entrance / off to the side\r\n#         board=7.5 5     board this far out from the entrance / aside (default 7.5 5)\r\n#         floor=5         an inside trader stands on a floor this high above the ground\r\n#         cut=5           leave out everything below this height of the file (a cellar)\r\n#         exclude=x1 z1 x2 z2   leave out everything inside this rectangle of the file\r\n#         foundation      extend the lowest stone walls 4 m down into the ground\r\n#         fence=stake_wall      a fence around the building with a gap at the entrance\r\n#         fence=a@h+b@h   several pieces per fence segment at these heights (Midka-like yard fence)\r\n#         remove=x1 z1 x2 z2 y1 y2   leave out everything inside this box of the file (one roof, one bench)\r\n#         settle          every separate building goes down onto the ground (a village built on hills)\r\n#         paths           grass stays: dirt only under each building, paved paths between them\r\n#         greenery        vines on the outer walls of the building (a forest house)\r\n#         nature=none     leave out the blueprint's own trees, stones and bushes\r\n#         (crop keeps whole buildings: those whose centre lies within the distance)\r\n#   trader ; trader ; inside | front\r\n#       inside = on a floor 5+ m in from the entrance, facing it; front = step m out from the entrance\r\n#       (the entrance is the building's outer door, or its outermost stairs when it has no door)\r\n#   trader ; trader ; seat ; prefab\r\n#       seated on that seat piece of the building (a chair, a bench, piece_bathtub), with its animation\r\n#       optional: ; x ; z  (the seat of that prefab nearest to it) and ; pull=0.4 (the seat moved back first)\r\n#   decor ; trader ; prefab ; x ; z ; rotY [; scale]\r\n#       an extra piece (a rock, a bush, a tree) on the camp ground, in the blueprint file's coordinates\r\n#   caravan ; trader ; file ; x ; y ; z ; rotY      or      caravan ; trader ; x ; z ; rotY\r\n#       where the trader's Lox caravan stands: it camp caravan (stand there, look\r\n#       where its head should point); file = blueprint coordinates, else the camp's own frame\r\n#   board ; trader ; file ; x ; y ; z ; rotY\r\n#       exact board spot in file coordinates (it camp board: stand there, look where readers will stand)\r\n#   trader ; trader ; file ; x ; y ; z ; rotY\r\n#       exact spot in the blueprint file's coordinates, the same in every world: stand there and\r\n#       type  it camp trader  (it camp drop  leaves out the building you stand next to)\r\n#   trader ; trader ; x ; y ; z ; rotY\r\n#       exact spot; y = height above the camp ground, or auto = on the floor found there\r\n#   board ; trader ; door\r\n#       beside the path in front of the entrance, facing out\r\n#   board ; trader ; near\r\n#       beside the door nearest to the trader (a trader standing in a village square)\r\n#   altitude ; trader ; min ; max\r\n#       height above the water where the camp may be generated (e.g. low / high mountain slopes)\r\n#   area ; trader ; edge | median | everywhere\r\n#       where in its biome the camp may be generated (edge = the border of the biome)\r\n#   board ; trader ; x ; z ; rotY\r\n#       exact spot (default without a board line: in front of the trader)\r\n#   skip ; trader ; prefab, prefab, ...\r\n#       blueprint pieces left out of this trader's buildings (e.g. a stone floor: dirt instead)\r\n#\r\n# Buildings are local visuals: nothing is saved into the world, they cannot be damaged, built on\r\n# or looted, and doors are left out so doorways stay open. Terrain levelling, the no-build area and\r\n# the camp size apply to camps generated after the change (a new world shows everything).\r\n# Preview anywhere:  it blueprint build <name>     Rebuild camps after editing:  it camps refresh\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n\r\n# Current saved positions; moved together with their original houses.\r\nbuilding ; midka ; meadows-home ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; midka ; inside\r\nboard    ; midka ; door\r\ncaravan  ; midka ; file ; 3.61 ; 0 ; -5.64 ; 286.55\r\nskip     ; midka ; piece_chest_wood, piece_xmastree\r\nbuilding ; troldad ; arty-mtippi ; auto ; auto ; 0 ; 3 ; step=5.5 ; side=2.5\r\ntrader   ; troldad ; front\r\nboard    ; troldad ; file ; 9.13 ; 0 ; 15.34 ; 20.9\r\ncaravan  ; troldad ; file ; 16.94 ; 0 ; 6.35 ; 23.19\r\nbuilding ; encek ; death-mountain ; auto ; auto ; water ; none ; base=4 ; entrance=-9.5 5 ; step=3 ; side=2.5 ; board=2 6\r\ntrader   ; encek ; file ; -51.09 ; 21.67 ; 10.18 ; 296.19 ; base=front\r\nboard    ; encek ; file ; -8.08 ; 2.74 ; -13.25 ; 124.84\r\ncaravan  ; encek ; file ; -3.12 ; 3.75 ; 7.81 ; 160.39\r\naltitude ; encek ; 0.5 ; 3.5\r\narea     ; encek ; edge\r\nbuilding ; hrothgar ; forteca ; auto ; auto ; 0 ; 3 ; base=6.5 ; cut=5 ; foundation ; entrance=28.1 26.1 -1 0 ; step=6 ; side=2.5 ; board=10.5 3\r\ntrader   ; hrothgar ; file ; 30.95 ; 6.61 ; 26.13 ; 266.5\r\nboard    ; hrothgar ; file ; 26.18 ; 6.5 ; 14.87 ; 269.5\r\ncaravan  ; hrothgar ; file ; 23.06 ; 6.5 ; 38.3 ; 222.1\r\naltitude ; hrothgar ; 60 ; 100\r\nbuilding ; ylva_frost ; mountainfob ; auto ; auto ; 0 ; 3 ; step=5\r\ntrader   ; ylva_frost ; inside\r\nboard    ; ylva_frost ; door\r\nskip     ; ylva_frost ; piece_chest_wood, piece_chest_barrel\r\naltitude ; ylva_frost ; 110 ; 165\r\nbuilding ; bjarki_goldtooth ; fantasyhouse ; 1.1 ; -1.35 ; 0 ; 4\r\ntrader   ; bjarki_goldtooth ; seat ; piece_chair03 ; -16.95 ; 0.05 ; pull=0.4\r\nboard    ; bjarki_goldtooth ; file ; -1.17 ; 0 ; 9.42 ; 134.45\r\ncaravan  ; bjarki_goldtooth ; file ; -3.3 ; 0 ; -12.23 ; 68.75\r\nbuilding ; ragnar_turnipson ; plains-house ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; ragnar_turnipson ; seat ; piece_bathtub\r\nboard    ; ragnar_turnipson ; file ; 6.83 ; 0 ; -0.58 ; 315.55\r\ncaravan  ; ragnar_turnipson ; file ; 13.48 ; 0 ; 6.83 ; 245.55\r\nwagon    ; midka ; file ; -1.95 ; 0 ; 15.89 ; 188.35\r\nwagon    ; troldad ; file ; 15.11 ; 0.11 ; -3.58 ; 2.85\r\nwagon    ; bjarki_goldtooth ; file ; -9.91 ; 0 ; -18.12 ; 38.95\r\nwagon    ; ragnar_turnipson ; file ; 27.62 ; 0 ; 6.96 ; 283.8\r\nwagon    ; ylva_frost ; file ; -18.93 ; 0 ; -3.3 ; 131.1\r\nwagon    ; hrothgar ; file ; 17.45 ; 6.5 ; 16.07 ; 312.15\r\nskip ; hrothgar ; rune_floor_bal, stone_floor_triangle_bal, stone_platform_bal, vigvisir_floor_bal\r\nbuilding ; rudy_warg ; gumdrop-v2 ; auto ; auto ; 0 ; 8 ; foundation ; step=6\r\ntrader ; rudy_warg ; file ; -0.78 ; 4.22 ; 14.28 ; 187.35 ; base=front\r\nboard ; rudy_warg ; file ; -6.42 ; 0 ; -1.99 ; 214.45\r\nskip ; rudy_warg ; piece_chest_wood, piece_chest_barrel\r\nbuilding ; grelka ; sorcerer-tower ; auto ; auto ; 0 ; 4 ; foundation ; step=5\r\ntrader ; grelka ; file ; 0 ; 0.89 ; -1.35 ; 31.79\r\nboard ; grelka ; file ; 8.24 ; 0 ; 0.52 ; 43.39\r\nwagon ; grelka ; file ; -7.64 ; 0 ; 5.82 ; 70.84\r\ncaravan ; grelka ; file ; -8.39 ; 0 ; 12.42 ; 103.69\r\nwagon ; rudy_warg ; file ; 10.43 ; 0 ; -1.06 ; 241.15\r\ncaravan ; rudy_warg ; file ; -11.81 ; 0 ; 4.72 ; 175.95\r\n# camps coastal revision 20260929\r\nbuilding ; grimvald ; small-lighthouse ; 0 ; 0 ; water ; none ; entrance=3.15 -1.28 0.924 -0.383 ; step=3\r\ntrader ; grimvald ; file ; 0.89 ; 0.46 ; 1.24 ; 150.11 ; base=front\r\nboard ; grimvald ; file ; 0.23 ; -0.49 ; -6.03 ; 140.56\r\ncaravan ; grimvald ; file ; 4.85 ; -0.32 ; 5.34 ; 153.91\r\naltitude ; grimvald ; 1 ; 3\r\nbuilding ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5\r\ntrader ; cmok ; file ; -14.4 ; 11.29 ; -5.84 ; 258.69 ; base=front\r\nboard ; cmok ; door\r\nbuilding ; spalony_zenek ; ashen-spire ; 0 ; 0 ; 0 ; 4 ; base=-1.5 ; entrance=-12.6 5.5 -0.924 0.383 ; step=5\r\ntrader ; spalony_zenek ; inside\r\nboard ; spalony_zenek ; file ; -8.18 ; -2.29 ; 9.03 ; 325.41\r\ncaravan ; spalony_zenek ; file ; -13.68 ; -2.5 ; -5.01 ; 341.31\r\nbuilding ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707\r\ntrader ; skjold_cinderborn ; file ; -7.12 ; 10.93 ; -3.98 ; 183.1 ; base=front\r\nboard ; skjold_cinderborn ; file ; 3 ; -0.5 ; -2 ; 45\r\ncaravan ; skjold_cinderborn ; file ; -9.46 ; -0.5 ; 4.09 ; 109.6\r\nskip ; skjold_cinderborn ; piece_barber, wood_floor, fire_pit_iron\r\nbuilding ; mokra_dzika ; home-on-stilts-dock ; 0 ; 0 ; 0 ; none ; base=0.8 ; entrance=6 0 0 -1\r\ntrader ; mokra_dzika ; seat ; piece_throne01\r\nboard ; mokra_dzika ; file ; 6.28 ; 1.05 ; -2.48 ; 151.3\r\ncaravan ; mokra_dzika ; file ; 20.77 ; 1.05 ; 3.36 ; 231.6\r\n# camps land-and-cellar revision 20260930\r\n# camps mokra-water revision 20260930\r\n".Split('\n');
		string source3 = default;
		foreach (string id in Replaced)
		{
			ref string reference = ref source3;
			string text;
			if (id == "rudy_warg")
			{
				text = "grimvald";
			}
			else
			{
				text = ((id == "grelka") ? "cmok" : "");
			}
			reference = text;
			List<string[]> list2 = (from f in source.Select(Fields)
				where f.Length > 2 && f[1] == source3
				select f).ToList();
			if (source3.Length > 0 && list2.Any((string[] f) => f[0] == "building"))
			{
				foreach (string[] item in list2)
				{
					item[1] = id;
					list.Add(string.Join(" ; ", item));
				}
			}
			else
			{
				list.AddRange(source2.Where((string l) =>
				{
					string[] array = Fields(l);
					return array != null && array.Length > 1 && array[1] == id;
				}));
			}
		}
		IEnumerable<string> first = from x in (from f in list.Select(Fields)
				where f.Length > 2 && f[0] == "skip" && f[1] == "hrothgar"
				select f).SelectMany((string[] f) => f[2].Split(','))
			select x.Trim();
		string[] second = new string[4] { "rune_floor_bal", "stone_floor_triangle_bal", "stone_platform_bal", "vigvisir_floor_bal" };
		string text2 = string.Join(", ", first.Concat(second).Distinct(StringComparer.OrdinalIgnoreCase));
		list.RemoveAll((string l) =>
		{
			string[] array = Fields(l);
			return array != null && array.Length > 1 && array[0] == "skip" && array[1] == "hrothgar";
		});
		list.Add("skip ; hrothgar ; " + text2);
		list.Add("# camps coastal revision 20260929");
		string text3 = path + ".pre-coastal-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak";
		File.Copy(path, text3, overwrite: false);
		File.WriteAllLines(path, list);
		WorldCheck.ConfigNote("Coastal camps upgraded; prior layout saved to " + text3);
		return ApplyLandRevision(list.ToArray(), path);
		static string[] Fields(string line)
		{
			if (!line.TrimStart().StartsWith("#"))
			{
				return (from f in line.Split(';')
					select f.Trim()).ToArray();
			}
			return Array.Empty<string>();
		}
	}

	private static string[] ApplyLandRevision(string[] lines, string path)
	{
		if (lines.Any((string l) => l.Trim() == "# camps land-and-cellar revision 20260930"))
		{
			return lines;
		}
		List<string> result = lines.ToList();
		Replace("building", "skjold_cinderborn", "building ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707");
		Replace("building", "cmok", "building ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5");
		IEnumerable<string> first = from x in (from f in result.Select(Fields)
				where f.Length > 2 && f[0] == "skip" && f[1] == "skjold_cinderborn"
				select f).SelectMany((string[] f) => f[2].Split(','))
			select x.Trim();
		string text = string.Join(", ", first.Concat(new string[3] { "piece_barber", "wood_floor", "fire_pit_iron" }).Distinct(StringComparer.OrdinalIgnoreCase));
		Replace("skip", "skjold_cinderborn", "skip ; skjold_cinderborn ; " + text);
		int num = result.FindLastIndex((string l) =>
		{
			string[] array = Fields(l);
			return array != null && array.Length > 6 && array[0] == "caravan" && array[1] == "mokra_dzika" && array[3] == "2" && array[5] == "-3";
		});
		if (num >= 0)
		{
			result[num] = "caravan ; mokra_dzika ; file ; 13 ; 0.1 ; -4 ; 90";
		}
		result.Add("# camps land-and-cellar revision 20260930");
		string text2 = path + ".pre-land-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak";
		File.Copy(path, text2, overwrite: false);
		File.WriteAllLines(path, result);
		WorldCheck.ConfigNote("Land/cellar camps upgraded; prior layout saved to " + text2);
		return ApplyWaterRevision(result.ToArray(), path);
		static string[] Fields(string line)
		{
			if (!line.TrimStart().StartsWith("#"))
			{
				return (from f in line.Split(';')
					select f.Trim()).ToArray();
			}
			return Array.Empty<string>();
		}
		void Replace(string kind, string id, string value)
		{
			result.RemoveAll((string l) =>
			{
				string[] array = Fields(l);
				return array != null && array.Length > 1 && array[0] == kind && array[1] == id;
			});
			result.Add(value);
		}
	}

	private static string[] ApplyWaterRevision(string[] lines, string path)
	{
		if (lines.Any((string l) => l.Trim() == "# camps mokra-water revision 20260930"))
		{
			return lines;
		}
		List<string> list = lines.ToList();
		int num = list.FindLastIndex((string l) =>
		{
			string[] array = Fields(l);
			return array != null && array.Length > 7 && array[0] == "building" && array[1] == "mokra_dzika" && array[2] == "home-on-stilts-dock" && array.Any((string x) => x == "base=-1.2");
		});
		if (num >= 0)
		{
			list[num] = list[num].Replace("base=-1.2", "base=0.8");
		}
		int num2 = list.FindLastIndex((string l) =>
		{
			string[] array = Fields(l);
			return array != null && array.Length > 6 && array[0] == "board" && array[1] == "mokra_dzika" && array[2] == "file" && array[3] == "10" && array[4] == "0.1" && array[5] == "-3";
		});
		if (num2 >= 0)
		{
			list[num2] = "board ; mokra_dzika ; file ; 10 ; 1.05 ; -3 ; 180";
		}
		list.Add("# camps mokra-water revision 20260930");
		string text = path + ".pre-water-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak";
		File.Copy(path, text, overwrite: false);
		File.WriteAllLines(path, list);
		WorldCheck.ConfigNote("Mokra water camp upgraded; prior layout saved to " + text);
		return ApplyZenekRevision(list.ToArray(), path);
		static string[] Fields(string line)
		{
			if (!line.TrimStart().StartsWith("#"))
			{
				return (from f in line.Split(';')
					select f.Trim()).ToArray();
			}
			return Array.Empty<string>();
		}
	}

	private static string[] ApplyZenekRevision(string[] lines, string path)
	{
		List<string> list = lines.ToList();
		int num = list.FindLastIndex((string line) =>
		{
			string[] array = (from x in line.Split(';')
				select x.Trim()).ToArray();
			return array.Length > 7 && array[0] == "building" && array[1] == "spalony_zenek" && array[2] == "ashen-spire" && Enumerable.Contains(array, "base=-2.5");
		});
		if (num >= 0)
		{
			list[num] = list[num].Replace("base=-2.5", "base=-1.5");
		}
		list.Add("# camps zenek-ground revision 20260930");
		string text = path + ".pre-zenek-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak";
		File.Copy(path, text, overwrite: false);
		File.WriteAllLines(path, list);
		WorldCheck.ConfigNote("Zenek spire lowered; prior layout saved to " + text);
		return list.ToArray();
	}
}
