using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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
	private const string RecycleReclaimGuid = "Azumatt.Recycle_N_Reclaim";
	private const string RecycleTrashHint = "Slot is Trashed and will be a part of the bulk delete";
	private const string ScrollSuffix = "卷轴";
	private const string EnhancementScroll = "Enhancement scroll. Read it to call upon a blessing of the old gods.";
	private const string WardScroll = "Ward scroll. Read it to call upon the protection of the old gods.";
	private static readonly Regex ScrollEffectLine = new(
		@"^<color=#[0-9a-fA-F]{6}(?:[0-9a-fA-F]{2})?>(?<effect>[A-Za-z]+(?: [A-Za-z]+)*)</color>\r?$",
		RegexOptions.Compiled | RegexOptions.Multiline);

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

	internal static string TryTranslateTraderScrollEffect(string text)
	{
		if (string.IsNullOrEmpty(text) || text[0] is not ('强' or '守' or 'E' or 'W') ||
			text.IndexOf('\n') < 0 || LocEngine.Get("p0kahontazz.immersivetrader") is not { Active: true, PrefabText: { } titles } trader)
			return null;

		// VNEI can redraw cached scrolls with an already localized description.
		bool ward = text[0] is 'W' or '守';
		string english = ward ? WardScroll : EnhancementScroll;
		string nativeChinese = ward ? "守护卷轴。阅读它可召唤古老诸神的庇护。" : "强化卷轴。阅读它可召唤古老诸神的祝福。";
		string description = trader.GlobalExact.TryGetValue(english, out var translated) ? translated : nativeChinese;
		bool rawDescription = StartsWithDescription(text, english);
		if ((!rawDescription && !StartsWithDescription(text, nativeChinese) && !StartsWithDescription(text, description)) ||
			!LocEngine.ShouldTranslate())
			return null;

		foreach (Match line in ScrollEffectLine.Matches(text))
		{
			var effect = line.Groups["effect"];
			if (!titles.TryGetValue(effect.Value + ScrollSuffix, out var title) || !title.EndsWith(ScrollSuffix, StringComparison.Ordinal))
				continue;
			string prefix = rawDescription ? description + text.Substring(english.Length, effect.Index - english.Length)
				: text.Substring(0, effect.Index);
			return prefix + title.Substring(0, title.Length - ScrollSuffix.Length) + text.Substring(effect.Index + effect.Length);
		}
		return null;
	}
}
