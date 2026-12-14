using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Keep the original on misses, invalid records and when another mod rewrites a lookup.
// Resolve patch metadata after startup, not inside every lookup.
internal static class Database
{
	private static readonly Dictionary<int, StatusEffect> Effects = new();
	private static List<StatusEffect> effects;
	private static int version;
	private static bool? recipesReplaced, effectsReplaced;

	internal static void Clear()
	{
		RecipeIndex.Clear();
		effects = null;
		Effects.Clear();
		recipesReplaced = effectsReplaced = null;
	}

	private static bool Replaced(MethodBase method) => Harmony.GetPatchInfo(method)?.Transpilers.Count > 0;

	[HarmonyPatch(typeof(ObjectDB), "GetRecipe")]
	internal static class Recipes
	{
		[HarmonyPriority(Priority.Last)]
		private static bool Prefix(ObjectDB __instance, ItemDrop.ItemData item, MethodBase __originalMethod, bool __runOriginal, ref Recipe __result)
		{
			var key = item?.m_shared?.m_name;
			if (!__runOriginal || key == null || !Rules.Lookups.Active() || (recipesReplaced ??= Replaced(__originalMethod)) ||
				!RecipeIndex.Stable(__instance)) return true;
			var candidates = RecipeIndex.Output(__instance, key);
			if (candidates.Count == 0 || RecipeIndex.Product(candidates[0]) != key) return true;
			__result = candidates[0];
			return false;
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "GetStatusEffect")]
	internal static class Status
	{
		[HarmonyPriority(Priority.Last)]
		private static bool Prefix(ObjectDB __instance, int nameHash, MethodBase __originalMethod, bool __runOriginal, ref StatusEffect __result)
		{
			var list = __instance.m_StatusEffects;
			var revision = ListVersion<StatusEffect>.Read;
			if (!__runOriginal || list == null || revision == null || !Rules.Lookups.Active() || (effectsReplaced ??= Replaced(__originalMethod))) return true;
			int current = revision(list);
			if (list != effects || version != current)
			{
				effects = list;
				version = current;
				Effects.Clear();
				return true;
			}
			if (Effects.Count == 0)
				foreach (var effect in list)
				{
					if (!effect) continue;
					int key = effect.NameHash();
					if (!Effects.ContainsKey(key)) Effects.Add(key, effect);
				}
			if (!Effects.TryGetValue(nameHash, out var match) || !match || match.NameHash() != nameHash) return true;
			__result = match;
			return false;
		}
	}
}

internal static class ListVersion<T>
{
	internal static readonly AccessTools.FieldRef<List<T>, int> Read;
	static ListVersion()
	{
		try { Read = AccessTools.FieldRefAccess<List<T>, int>("_version"); }
		catch (Exception) { Read = null; }
	}
}
