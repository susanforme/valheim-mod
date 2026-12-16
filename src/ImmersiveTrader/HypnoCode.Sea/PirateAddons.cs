using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class PirateAddons
{
	private sealed class Part
	{
		internal string Name;

		internal string[] Variants;

		internal int[] Core;
	}

	private static readonly Part[] Parts = new Part[4]
	{
		new Part
		{
			Name = "oars",
			Variants = new string[3] { "speed", "maneuver", "balanced" },
			Core = new int[3] { 1, 3, 5 }
		},
		new Part
		{
			Name = "hull",
			Variants = new string[3] { "health", "impact", "balanced" },
			Core = new int[3] { 1, 2, 3 }
		},
		new Part
		{
			Name = "bow",
			Variants = new string[1] { "ram" },
			Core = new int[3] { 1, 3, 4 }
		},
		new Part
		{
			Name = "lantern",
			Variants = new string[3] { "lantern", "dn", "hooded" },
			Core = new int[2] { 5, 5 }
		}
	};

	internal static string Key => SeaNames.Key("addons");

	internal static string Stamp(int tier)
	{
		int num = Mathf.Clamp(tier, 1, 7) - 1;
		List<string> list = new List<string>();
		Part[] parts = Parts;
		foreach (Part part in parts)
		{
			List<int> list2 = new List<int>();
			for (int j = 1; j <= part.Core.Length; j++)
			{
				if (part.Core[j - 1] <= num)
				{
					list2.Add(j);
				}
			}
			if (list2.Count != 0 && !(Random.value >= 0.5f))
			{
				string text = part.Variants[Random.Range(0, part.Variants.Length)];
				int num2 = list2[Random.Range(0, list2.Count)];
				list.Add(part.Name + "=" + text + ":" + num2);
			}
		}
		return string.Join(";", list.ToArray());
	}
}
