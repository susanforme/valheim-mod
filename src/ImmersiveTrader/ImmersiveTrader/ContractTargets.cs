using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class ContractTargets
{
	internal sealed record Part(string[] Prefabs, int Count);

	private static readonly IReadOnlyDictionary<string, string[]> SameMonster = new Dictionary<string, string[]>
	{
		["Skeleton"] = new string[1] { "Skeleton_NoArcher" },
		["Skeleton_Swamps"] = new string[1] { "Skeleton_Swamps_noarcher" },
		["Skeleton_Mountains"] = new string[1] { "Skeleton_Mountains_noarcher" },
		["Draugr"] = new string[3] { "Draugr_Ranged", "Draugr_sleeping", "Draugr_Ranged_sleeping" },
		["Leech"] = new string[1] { "Leech_cave" }
	};

	internal static readonly IReadOnlyDictionary<string, string> BossDungeons = new Dictionary<string, string>
	{
		["Skeleton_Hildir"] = "Hildir_crypt",
		["Fenring_Cultist_Hildir"] = "Hildir_cave",
		["GoblinBrute_Hildir"] = "Hildir_plainsfortress",
		["GoblinShaman_Hildir"] = "Hildir_plainsfortress"
	};

	internal static bool IsComposite(string target)
	{
		return target.IndexOf(':') >= 0;
	}

	internal static IReadOnlyList<Part> Parts(string target)
	{
		return (from p in target.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries)
			select p.Split(':') into p
			select new Part((from x in p[0].Split('|')
				select x.Trim() into x
				where x.Length > 0
				select x).ToArray(), (p.Length <= 1 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) ? 1 : Math.Max(1, result))).ToList();
	}

	internal static int Required(TraderActivityDefinition contract, int reputationLevel)
	{
		if (!IsComposite(contract.TargetPrefab))
		{
			return ContractRequirementScaling.Scale(ActivitySettings.BaseKills(contract), reputationLevel);
		}
		return Parts(contract.TargetPrefab).Sum((Part p) => p.Count);
	}

	internal static string Describe(string target, int required)
	{
		if (!IsComposite(target))
		{
			return $"{required} x {ContractTargetNames.DisplayName(target)}";
		}
		return string.Join(", ", from p in Parts(target)
			select (p.Count != 1) ? $"{p.Count} x {ContractTargetNames.DisplayName(p.Prefabs[0])}" : ContractTargetNames.DisplayName(p.Prefabs[0]));
	}

	internal static string DescribeProgress(string target, string context)
	{
		if (!IsComposite(target))
		{
			return string.Empty;
		}
		IReadOnlyList<Part> readOnlyList = Parts(target);
		int[] done = ReadPartProgress(context, readOnlyList.Count);
		return string.Join(", ", readOnlyList.Select((Part p, int i) =>
		{
			int num = Math.Min(done[i], p.Count);
			string text = ContractTargetNames.DisplayName(p.Prefabs[0]);
			return (p.Count != 1) ? $"{num}/{p.Count} x {text}" : (((num > 0) ? "✓ " : string.Empty) + text);
		}));
	}

	internal static bool Matches(string wanted, string killed)
	{
		if (killed == wanted || killed.StartsWith(wanted + "(Clone)", StringComparison.Ordinal))
		{
			return true;
		}
		if (!SameMonster.TryGetValue(wanted, out string[] value))
		{
			return false;
		}
		string[] array = value;
		foreach (string text in array)
		{
			if (killed == text || killed.StartsWith(text + "(Clone)", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool PartMatches(Part part, string killed)
	{
		return part.Prefabs.Any((string p) => Matches(p, killed));
	}

	internal static int[] ReadPartProgress(string context, int parts)
	{
		int[] array = new int[parts];
		string[] array2 = context.Split('|');
		if (array2.Length < 3)
		{
			return array;
		}
		string[] array3 = array2[2].Split(',');
		for (int i = 0; i < parts && i < array3.Length; i++)
		{
			int.TryParse(array3[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out array[i]);
		}
		return array;
	}

	internal static string WritePartProgress(string context, int[] progress)
	{
		string[] array = context.Split('|');
		string text = ((array.Length != 0) ? array[0] : string.Empty);
		string text2 = ((array.Length > 1) ? array[1] : string.Empty);
		return text + "|" + text2 + "|" + string.Join(",", progress.Select((int v) => v.ToString(CultureInfo.InvariantCulture)));
	}

	internal static IEnumerable<string> Bosses(string target)
	{
		return Parts(target).SelectMany((Part p) => p.Prefabs).Where(BossDungeons.ContainsKey).Distinct();
	}
}
