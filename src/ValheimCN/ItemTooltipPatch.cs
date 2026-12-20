using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.GetHoverName))]
internal static class ItemHoverNamePatch
{
	// The game returns the raw shared name here; callers need not pass it through Localization.Localize.
	private static void Postfix(ref string __result)
	{
		if (PrefabDisplayText.HasShipyardItem(__result) && LocEngine.ShouldTranslate())
			__result = PrefabDisplayText.TryTranslate(__result) ?? __result;
	}
}

[HarmonyPatch]
internal static class ItemTooltipPatch
{
	private static readonly ConditionalWeakTable<string, ItemDrop.ItemData> Sources = new();

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return typeof(ItemDrop.ItemData).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
			.Where(method => method.Name == "GetTooltip" && method.ReturnType == typeof(string) &&
				method.GetParameters().FirstOrDefault()?.ParameterType == typeof(ItemDrop.ItemData));
	}

	[HarmonyPostfix]
	[HarmonyAfter("randyknapp.mods.epicloot")]
	private static void ValheimCN_RememberSource(ItemDrop.ItemData __0, string __result)
	{
		if (__0 == null || string.IsNullOrEmpty(__result))
		{
			return;
		}
		string description = __0.m_shared?.m_description;
		if (__0.m_shared?.m_setName is "ChaosT3Set" or "ChaosT4Set" or "ChaosT5Set" ||
			!string.IsNullOrEmpty(description) && description[0] != '$' && StartsWithDescription(__result, description))
		{
			// VNEI caches this string, so leave it in its source language until it is drawn.
			Sources.GetValue(__result, _ => __0);
		}
	}

	internal static string TranslateDescription(string text)
	{
		if (string.IsNullOrEmpty(text) || !Sources.TryGetValue(text, out var item))
		{
			return text;
		}
		if (item.m_shared?.m_setName is "ChaosT3Set" or "ChaosT4Set" or "ChaosT5Set")
			text = ChaosArmorText.SetTitle(text, item.m_shared.m_setName, item.m_shared.m_setStatusEffect);
		if (!LocEngine.ShouldTranslate()) return text;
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

// ChaosArmor leaves m_name blank. Supply labels only on display copies. In particular,
// the set ID and StatusEffect.name are used for matching and must stay unchanged.
[HarmonyPatch(typeof(SE_Shield), nameof(SE_Shield.GetTooltipString))]
internal static class ChaosArmorText
{
	private static string Label(string id, string english)
	{
		if (ValheimCNPlugin.CfgEnabled?.Value != true ||
			LocEngine.Get("ReepusDeepusDelmeepus4902761.ChaosArmor") is not { Active: true, PrefabText: { } words } ||
			!words.TryGetValue(id, out var chinese)) return null;
		return LocEngine.CurrentLanguage() is "Chinese" or "Chinese_Trad" ? chinese : english;
	}

	internal static string SetTitle(string text, string set, StatusEffect effect)
	{
		if (!effect || !string.IsNullOrEmpty(effect.m_name)) return text;
		string title = effect.name switch
		{
			"ChaosT3SetEffect" => Label("ChaosT3SetEffect", "Dormant Plate"),
			"ChaosT4SetEffect" => Label("ChaosT4SetEffect", "Animated Plate"),
			_ => null
		};
		if (title == null) return text;
		// Epic Loot replaces the vanilla set line with its own list header.
		return text.Replace("$mod_epicloot_set: " + set + " (", "$mod_epicloot_set: " + title + " (")
			.Replace("$item_parts):<color=orange></color>", "$item_parts):<color=orange>" + title + "</color>");
	}

	[HarmonyPostfix]
	private static void ValheimCN_ShieldTooltip(SE_Shield __instance, ref string __result)
	{
		if (!string.IsNullOrEmpty(__instance.m_name)) return;
		string title = __instance.name switch
		{
			"TzeentchReactiveShield" => Label("TzeentchReactiveShield", "Arcane Reactive Shield"),
			"UndividedReactiveEmergencyShield" => Label("UndividedReactiveEmergencyShield", "Emergency Reactive Shield"),
			_ => null
		};
		if (title != null) __result = title + "\n" + (__result ?? "").TrimStart('\n');
	}
}
