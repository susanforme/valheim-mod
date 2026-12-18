// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace AllInOne;

internal static class UsedInTooltip
{
	private const int MaxNames = 15;

	private static readonly List<string> Names = new();
	private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

	private static readonly AccessTools.FieldRef<Player, HashSet<string>> _known = AccessTools.FieldRefAccess<Player, HashSet<string>>("m_knownRecipes");

	internal static string For(ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || item == null || item.m_shared == null || ObjectDB.instance == null)
		{
			return "";
		}
		HashSet<string> hashSet = _known(localPlayer);
		string name = item.m_shared.m_name;
		if (name == null || hashSet == null) return "";
		Names.Clear();
		Seen.Clear();
		foreach (var recipe in CommunityPatch.RecipeIndex.Using(ObjectDB.instance, name))
		{
			if (!recipe || !recipe.m_enabled) continue;
			string product = CommunityPatch.RecipeIndex.Product(recipe);
			if (product != null && hashSet.Contains(product) && Seen.Add(product)) Names.Add(product);
		}
		string value;
		if (Names.Count == 0)
		{
			value = "";
		}
		else
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("\n\n<color=orange>").Append(Loc.T("used_in")).Append("</color>: ");
			int num2 = Math.Min(Names.Count, MaxNames);
			for (int j = 0; j < num2; j++)
			{
				if (j > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(Loc.GameText(Names[j]));
			}
			if (Names.Count > num2)
			{
				stringBuilder.Append(" ").Append(Loc.T("used_in_more", Names.Count - num2));
			}
			value = stringBuilder.ToString();
		}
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
