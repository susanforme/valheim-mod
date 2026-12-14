// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;

namespace AllInOne.RecipePins;

internal static class GroupClaims
{
	public static int ClaimCount<TGroup>(Dictionary<string, TGroup> groups, string recipeKey) where TGroup : GroupClaimData
	{
		int num = 0;
		foreach (TGroup value2 in groups.Values)
		{
			if (value2.MemberCounts.TryGetValue(recipeKey, out var value))
			{
				num += value;
			}
			else if (value2.MemberRecipeKeys.Contains(recipeKey))
			{
				num++;
			}
		}
		return num;
	}

	public static int EffectivePinCountAfterDisband<TGroup>(Dictionary<string, int> pinned, Dictionary<string, TGroup> groups, string groupName) where TGroup : GroupClaimData
	{
		if (!groups.TryGetValue(groupName, out var value))
		{
			return EffectivePinCount(pinned, groups);
		}
		int num = groups.Count - 1;
		foreach (KeyValuePair<string, int> item in pinned)
		{
			int num2 = ClaimCount(groups, item.Key);
			if (value.MemberRecipeKeys.Contains(item.Key))
			{
				num2 -= ((!value.MemberCounts.TryGetValue(item.Key, out var value2)) ? 1 : value2);
			}
			if (item.Value > num2)
			{
				num++;
			}
		}
		return num;
	}

	public static int EffectivePinCount<TGroup>(Dictionary<string, int> pinned, Dictionary<string, TGroup> groups) where TGroup : GroupClaimData
	{
		int num = groups.Count;
		foreach (KeyValuePair<string, int> item in pinned)
		{
			int num2 = ClaimCount(groups, item.Key);
			if (item.Value > num2)
			{
				num++;
			}
		}
		return num;
	}

	public static List<string> DisplayPinOrder<TGroup>(Dictionary<string, int> pinned, List<string> order, Dictionary<string, TGroup> groups) where TGroup : GroupClaimData
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		HashSet<string> hashSet = new HashSet<string>();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (string item in order)
		{
			if (!item.StartsWith("GROUP:"))
			{
				continue;
			}
			string text = item.Substring(6);
			if (!groups.TryGetValue(text, out var value))
			{
				continue;
			}
			foreach (string memberRecipeKey in value.MemberRecipeKeys)
			{
				dictionary[memberRecipeKey] = text;
			}
		}
		foreach (string item2 in order)
		{
			if (item2.StartsWith("GROUP:"))
			{
				string text2 = item2.Substring(6);
				if (groups.ContainsKey(text2))
				{
					list.Add(item2);
					AppendDeferredExcessForGroup(list, list2, hashSet, dictionary, text2);
				}
			}
			else
			{
				if (!pinned.TryGetValue(item2, out var value2))
				{
					continue;
				}
				int num = ClaimCount(groups, item2);
				if (num <= 0)
				{
					list.Add(item2);
				}
				else
				{
					if (value2 <= num)
					{
						continue;
					}
					if (dictionary.ContainsKey(item2))
					{
						if (hashSet.Add(item2))
						{
							list2.Add(item2);
						}
					}
					else
					{
						list.Add(item2);
					}
				}
			}
		}
		foreach (string item3 in list2)
		{
			list.Add(item3);
		}
		return list;
	}

	private static void AppendDeferredExcessForGroup(List<string> displayOrder, List<string> deferredExcess, HashSet<string> deferredSet, Dictionary<string, string> lastClaimingGroup, string groupName)
	{
		int num = 0;
		while (num < deferredExcess.Count)
		{
			string text = deferredExcess[num];
			if (lastClaimingGroup.TryGetValue(text, out var value) && value == groupName)
			{
				displayOrder.Add(text);
				deferredSet.Remove(text);
				deferredExcess.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
	}
}
