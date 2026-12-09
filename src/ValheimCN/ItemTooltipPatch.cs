using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch]
internal static class ItemTooltipPatch
{
	private const string RecycleReclaimGuid = "Azumatt.Recycle_N_Reclaim";
	private const string RecycleTrashHint = "Slot is Trashed and will be a part of the bulk delete";

	private static readonly ConditionalWeakTable<string, ItemDrop.ItemData> Sources = new();
	private static readonly Regex RecycleTrashLine = new(
		@"(?<=\n<color=#[0-9a-fA-F]{6}>)" + RecycleTrashHint + @"(?=</color>)",
		RegexOptions.Compiled);

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return typeof(ItemDrop.ItemData).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
			.Where(method => method.Name == "GetTooltip" && method.ReturnType == typeof(string) &&
				method.GetParameters().FirstOrDefault()?.ParameterType == typeof(ItemDrop.ItemData));
	}

	[HarmonyPostfix]
	[HarmonyAfter("randyknapp.mods.epicloot", RecycleReclaimGuid)]
	private static void RememberSource(ItemDrop.ItemData __0, string __result)
	{
		if (__0 == null || string.IsNullOrEmpty(__result))
		{
			return;
		}
		string description = __0.m_shared?.m_description;
		if ((!string.IsNullOrEmpty(description) && description[0] != '$' && StartsWithDescription(__result, description)) ||
			__result.IndexOf(RecycleTrashHint, StringComparison.Ordinal) >= 0)
		{
			// VNEI caches this string, so leave it in its source language until it is drawn.
			Sources.GetValue(__result, _ => __0);
		}
	}

	internal static string TranslateDescription(string text)
	{
		if (string.IsNullOrEmpty(text) || !Sources.TryGetValue(text, out var item) || !LocEngine.ShouldTranslate())
		{
			return text;
		}
		string description = item.m_shared?.m_description;
		if (!string.IsNullOrEmpty(description) && description[0] != '$' && StartsWithDescription(text, description))
		{
			ModDictionary dictionary = FindDictionary(item);
			if (dictionary is { Active: true } &&
				dictionary.GlobalExact.TryGetValue(description, out var translated) && !string.IsNullOrEmpty(translated))
			{
				text = LocEngine.SanitizeOutput(description, translated) + text.Substring(description.Length);
			}
		}

		// Recycle N Reclaim appends this line to the vanilla tooltip before it is drawn.
		if (text.IndexOf(RecycleTrashHint, StringComparison.Ordinal) >= 0 &&
			LocEngine.Get(RecycleReclaimGuid) is { Active: true } recycle &&
			recycle.GlobalExact.TryGetValue(RecycleTrashHint, out var hint) && !string.IsNullOrEmpty(hint))
		{
			string translatedHint = LocEngine.SanitizeOutput(RecycleTrashHint, hint);
			text = RecycleTrashLine.Replace(text, _ => translatedHint);
		}
		return text;
	}

	private static ModDictionary FindDictionary(ItemDrop.ItemData item)
	{
		string owner = OwnerLedger.GuidOfProducer(item);
		if (!string.IsNullOrEmpty(owner))
		{
			return LocEngine.Get(owner);
		}
		string name = item.m_shared.m_name;
		if (string.IsNullOrEmpty(name) || name[0] != '$')
		{
			return null;
		}
		string token = name.Substring(1);
		ModDictionary source = null;
		foreach (ModDictionary dictionary in LocEngine.AllDicts)
		{
			if (!dictionary.Active || !dictionary.DeclaredTokens.ContainsKey(token))
			{
				continue;
			}
			if (source != null)
			{
				return null;
			}
			source = dictionary;
		}
		return source;
	}

	private static bool StartsWithDescription(string tooltip, string description)
	{
		return tooltip.StartsWith(description, StringComparison.Ordinal) &&
			(tooltip.Length == description.Length || tooltip[description.Length] is '\r' or '\n');
	}
}
