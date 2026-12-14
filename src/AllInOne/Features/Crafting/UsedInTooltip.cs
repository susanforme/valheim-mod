// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace AllInOne;

internal static class UsedInTooltip
{
	private const int MaxNames = 15;

	private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

	private static readonly List<string> Names = new List<string>();

	private static int _knownCount = -1;

	private static string _language;

	private static readonly AccessTools.FieldRef<Player, HashSet<string>> _known = AccessTools.FieldRefAccess<Player, HashSet<string>>("m_knownRecipes");

	internal static string For(ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || item == null || item.m_shared == null || ObjectDB.instance == null)
		{
			return "";
		}
		HashSet<string> hashSet = _known(localPlayer);
		int num = hashSet?.Count ?? 0;
		string currentLanguage = Loc.CurrentLanguage;
		if (num != _knownCount || currentLanguage != _language)
		{
			Cache.Clear();
			_knownCount = num;
			_language = currentLanguage;
		}
		string name = item.m_shared.m_name;
		if (Cache.TryGetValue(name, out var value))
		{
			return value;
		}
		Names.Clear();
		foreach (Recipe recipe in ObjectDB.instance.m_recipes)
		{
			if (recipe == null || !recipe.m_enabled || recipe.m_item == null || recipe.m_resources == null)
			{
				continue;
			}
			string name2 = recipe.m_item.m_itemData.m_shared.m_name;
			if (hashSet == null || !hashSet.Contains(name2) || Names.Contains(name2))
			{
				continue;
			}
			for (int i = 0; i < recipe.m_resources.Length; i++)
			{
				Piece.Requirement requirement = recipe.m_resources[i];
				if (requirement != null && !(requirement.m_resItem == null) && !(requirement.m_resItem.m_itemData.m_shared.m_name != name))
				{
					Names.Add(name2);
					break;
				}
			}
		}
		if (Names.Count == 0)
		{
			value = "";
		}
		else
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("\n\n<color=orange>").Append(Loc.T("used_in", "Used in")).Append("</color>: ");
			int num2 = Math.Min(Names.Count, 15);
			for (int j = 0; j < num2; j++)
			{
				if (j > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(Names[j]);
			}
			if (Names.Count > num2)
			{
				stringBuilder.Append(" ").Append(Loc.F("used_in_more", "and {0} more", Names.Count - num2));
			}
			value = stringBuilder.ToString();
		}
		Cache[name] = value;
		return value;
	}
}

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[] { typeof(int) })]
internal static class Patch_ItemData_GetTooltip_UsedIn
{
	private static void Postfix(ItemDrop.ItemData __instance, ref string __result)
	{
		if (AllInOnePlugin.ShowUsedIn != null && AllInOnePlugin.ShowUsedIn.Value)
		{
			__result += UsedInTooltip.For(__instance);
		}
	}
}
